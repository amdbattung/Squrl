using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using Serilog;
using Serilog.Events;
using Squrl.App.Common;
using Squrl.App.Data;
using Squrl.App.Extensions;
using Squrl.App.Features.PurchaseOrders.DTOs;
using Squrl.App.Features.SalesOrders.DTOs;
using Squrl.App.Infrastructure.BackgroundTaskQueue;
using Squrl.App.Infrastructure.DecimalFormatter;
using Squrl.App.Infrastructure.ImageProcessor;
using Squrl.App.Infrastructure.ImageStorage;
using Squrl.App.Infrastructure.PlatformDialog;
using Squrl.App.Infrastructure.StartupRunner;
using Squrl.App.Infrastructure.TransactionManager;
using Squrl.App.Services.Alert;
using Squrl.App.Services.Import;
using Squrl.App.Services.Inventory;
using Squrl.App.Services.PurchaseOrder;
using Squrl.App.Services.Report;
using Squrl.App.Services.SalesOrder;
using Squrl.App.Services.Settings;
using Squrl.App.Services.Supplier;
using Squrl.App.Services.UnitOfMeasure;
using Squrl.App.UI;
using Squrl.App.UI.Shared;

const string mutexName = "Squrl_Server_SingleInstance";

Mutex? mutex = null;
bool mutexOwned = false;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    mutex = new Mutex(
        initiallyOwned: true,
        name: mutexName,
        out bool createdNew);

    mutexOwned = createdNew;

    if (!mutexOwned)
    {
        Log.Warning("Squrl is already running.");
        return;
    }
    
    Log.Information("Starting up Squrl");

    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    
    // Set up operating system specific files and configuration
    string settingsFilePath;
    
    if (builder.Environment.IsProduction())
    {
        string dataDirectory;

        if (OperatingSystem.IsWindows())
        {
            dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Squrl");
        }
        else if (OperatingSystem.IsMacOS())
        {
            dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Squrl");
        }
        else if (OperatingSystem.IsLinux())
        {
            dataDirectory = Environment.GetEnvironmentVariable("SQURL_DATA_DIR")
                            ?? Path.Combine("/var", "lib", "squrl");
        }
        else
        {
            throw new PlatformNotSupportedException("The current operating system is not supported.");
        }
        
        Directory.CreateDirectory(dataDirectory);
        Directory.CreateDirectory(Path.Combine(dataDirectory, "backups"));
        Directory.CreateDirectory(Path.Combine(dataDirectory, "logs"));
        Directory.CreateDirectory(Path.Combine(dataDirectory, "images"));
        
        settingsFilePath = Path.Combine(
            dataDirectory,
            "settings.json");

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ImageDirectory"] = Path.Combine(dataDirectory, "images")
        });
    }
    else
    {
        settingsFilePath = Path.Combine(
            builder.Environment.ContentRootPath,
            "settings.json");
        
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ImageDirectory"] = Path.Combine(
                builder.Environment.ContentRootPath,
                "uploads")
        });
    }
    
    if (!File.Exists(settingsFilePath))
    {
        UserSettings defaultSettings = new();

        string json = JsonSerializer.Serialize(
            defaultSettings,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        File.WriteAllText(settingsFilePath, json);
    }

    // Add services to the container.
    builder.Services.AddSerilog((services, lc) => lc
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services));
    
    builder.Services.AddHostedService<BackgroundTask>();
    builder.Services.AddSingleton<IBackgroundTaskQueue>(_ => 
    {
        if (!int.TryParse(builder.Configuration["QueueCapacity"], out int queueCapacity))
        {
            queueCapacity = 100;
        }

        return new BackgroundTaskQueue(queueCapacity);
    });
    
    builder.Services.AddSingleton<IStartupRunner>(_ =>
    {
        if (builder.Environment.IsProduction())
        {
            if (OperatingSystem.IsWindows())
            {
                return new WindowsStartupRunner(builder.Configuration);
            }
        }

        return new NullStartupRunner();
    });
    
    builder.Services.AddSingleton<IPlatformDialog>(_ =>
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsDialog();
        }

        return new NullPlatformDialog();
    });
    
    builder.Services.AddDataContext(builder.Configuration);
    
    builder.Services.AddScoped<ITransactionManager, EfTransactionManager>();

    builder.Services.AddSingleton<IClock>(SystemClock.Instance);
    builder.Services.AddSingleton<DataSaveChangesInterceptor>();

    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents()
        .AddHubOptions(options =>
        {
            options.MaximumReceiveMessageSize = 1 * 1024L * 1024L; // 1 MB
        });

    builder.Services
        .AddNodaTimePersistentState<GetSalesOrderDto>()
        .AddNodaTimePersistentState<GetPurchaseOrderDto>();
    
    builder.Services.AddSingleton<IImageStorage, FileSystemImageStorage>();
    builder.Services.AddScoped<IImageProcessor, ImageProcessor>();

    builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

    builder.Services.AddCsvExportersFromAssembly(typeof(Program).Assembly);
    builder.Services.AddExcelExportersFromAssembly(typeof(Program).Assembly);

    builder.Services.AddSingleton<IDecimalFormatter, DecimalFormatter>();

    // Custom services.
    builder.Services.AddScoped<IInventoryService, InventoryService>();
    builder.Services.Decorate<IInventoryService, InventoryPreprocessingDecorator>();
    builder.Services.Decorate<IInventoryService, InventoryAlertDecorator>();
    builder.Services.Decorate<IInventoryService, InventoryLoggingDecorator>();
    builder.Services.Decorate<IInventoryService, InventoryErrorHandlingDecorator>();
    
    builder.Services.AddScoped<ISalesOrderService, SalesOrderService>();
    builder.Services.Decorate<ISalesOrderService, SalesOrderPreprocessingDecorator>();
    builder.Services.Decorate<ISalesOrderService, SalesOrderLoggingDecorator>();
    builder.Services.Decorate<ISalesOrderService, SalesOrderErrorHandlingDecorator>();
    
    builder.Services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
    builder.Services.Decorate<IPurchaseOrderService, PurchaseOrderPreprocessingDecorator>();
    builder.Services.Decorate<IPurchaseOrderService, PurchaseOrderLoggingDecorator>();
    builder.Services.Decorate<IPurchaseOrderService, PurchaseOrderErrorHandlingDecorator>();
    
    builder.Services.AddScoped<IUomService, UomService>();
    builder.Services.Decorate<IUomService, UomPreprocessingDecorator>();
    builder.Services.Decorate<IUomService, UomLoggingDecorator>();
    builder.Services.Decorate<IUomService, UomErrorHandlingDecorator>();
    
    builder.Services.AddScoped<ISupplierService, SupplierService>();
    builder.Services.Decorate<ISupplierService, SupplierPreprocessingDecorator>();
    builder.Services.Decorate<ISupplierService, SupplierLoggingDecorator>();
    builder.Services.Decorate<ISupplierService, SupplierErrorHandlingDecorator>();
    
    builder.Services.AddScoped<IImportService, ImportService>();
    builder.Services.Decorate<IImportService, ImportPreprocessingDecorator>();
    builder.Services.Decorate<IImportService, ImportLoggingDecorator>();
    builder.Services.Decorate<IImportService, ImportErrorHandlingDecorator>();
    
    builder.Services.AddScoped<IReportService, ReportService>();
    builder.Services.Decorate<IReportService, ReportPreprocessingDecorator>();
    builder.Services.Decorate<IReportService, ReportLoggingDecorator>();
    builder.Services.Decorate<IReportService, ReportErrorHandlingDecorator>();
    
    builder.Services.AddSingleton<ISettingsService>(
        provider => new SettingsService(
            settingsFilePath,
            provider.GetRequiredService<IStartupRunner>()));
    builder.Services.Decorate<ISettingsService, SettingsLoggingDecorator>();
    builder.Services.Decorate<ISettingsService, SettingsErrorHandlingDecorator>();
    
    builder.Services.AddSingleton<IAlertService, AlertService>();
    
    builder.Services.AddScoped<UnsavedChanges>();

    WebApplication app = builder.Build();

    // Configure the HTTP request pipeline.
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
    app.UseHttpsRedirection();

    app.UseAntiforgery();

    app.MapStaticAssets();
    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();
    
    // API for Images
    app.MapGet("/api/images/{fileName}", (string fileName, IImageStorage imageService) =>
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return Results.NotFound();
        }

        string path = imageService.GetPhysicalPath(fileName);

        if (!File.Exists(path))
        {
            return Results.NotFound();
        }

        string contentType = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        return Results.File(path, contentType);
    });
    
    if (!app.Environment.IsEnvironment("Testing"))
    {
        // Run Migrations.
        using (IServiceScope scope = app.Services.CreateScope())
        {
            DataContext db = scope.ServiceProvider.GetRequiredService<DataContext>();
            await db.Database.MigrateAsync();
        }
        
        // Initialize Alert Service.
        await app.Services
            .GetRequiredService<IAlertService>()
            .InitializeAsync();
    }

    app.Run();
}
catch (Exception e)
{
    Log.Fatal(e, "Application terminated unexpectedly");
    
    if (OperatingSystem.IsWindows())
    {
        new WindowsDialog().ShowError(
            "Squrl Startup Error",
            e.Message);
    }
}
finally
{
    if (mutexOwned)
    {
        mutex?.ReleaseMutex();
    }

    mutex?.Dispose();

    Log.CloseAndFlush();
}