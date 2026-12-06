using Microsoft.EntityFrameworkCore;
using NodaTime;
using Squrl.App.Common;
using Squrl.App.Data;
using Squrl.App.Enums;
using Squrl.App.Infrastructure.DecimalFormatter;
using Squrl.App.Models;
using Squrl.App.Services.Settings;
using AlertObject = Squrl.App.Common.Alert;

namespace Squrl.App.Services.Alert;

public sealed class AlertService : IAlertService, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ISettingsService _settingsService;
    private readonly IDecimalFormatter _decimalFormatter;

    private readonly Dictionary<Guid, AlertObject> _activeAlerts = new();
    private readonly Lock _alertsLock = new();
    
    private readonly SemaphoreSlim _initializationLock = new(1, 1);

    private int _decimalPrecision;
    
    public event Func<Task>? AlertsChanged;

    public AlertService(IServiceScopeFactory scopeFactory,
        ISettingsService settingsService,
        IDecimalFormatter decimalFormatter)
    {
        _scopeFactory = scopeFactory;
        _settingsService = settingsService;
        _decimalFormatter = decimalFormatter;

        _decimalPrecision = _settingsService.Current.ItemQuantityPrecision;

        _settingsService.SettingsChanged += OnSettingsChanged;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _initializationLock.WaitAsync(cancellationToken);

        try
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            DataContext dataContext = scope.ServiceProvider.GetRequiredService<DataContext>();
        
            IReadOnlyList<Item> items = await dataContext.Items
                .AsNoTracking()
                .Where(i => i.Quantity <= i.LowQuantityAlertThreshold)
                .OrderBy(i => EF.Property<Instant>(i, "DateCreated"))
                .ThenBy(i => i.Name)
                .ToListAsync(cancellationToken);

            Dictionary<Guid, AlertObject> alerts = items.ToDictionary(
                i => i.Id,
                i => new AlertObject
                {
                    ItemId = i.Id,
                    Message = $"Low stock warning for item {i.Name}. " +
                              $"Current stock of {_decimalFormatter.FormatQuantity(i.Quantity)} " +
                              $"is on or below the threshold of {_decimalFormatter
                                  .RemoveTrailingZeros(i.LowQuantityAlertThreshold)}."
                });
        
            lock (_alertsLock)
            {
                _activeAlerts.Clear();

                foreach ((Guid id, AlertObject alert) in alerts)
                {
                    _activeAlerts[id] = alert;
                }
            }

            await NotifyAlertsChangedAsync();
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async Task<Result<AlertObject>> SetAlertAsync(
        Guid itemId, string message = "",
        CancellationToken cancellationToken = default)
    {
        AlertObject alert = new()
        {
            ItemId = itemId,
            Message = message
        };

        lock (_alertsLock)
        {
            _activeAlerts[itemId] = alert;
        }

        await NotifyAlertsChangedAsync();

        return Result<AlertObject>.Ok(alert);
    }

    public async Task<Result<AlertObject>> ClearAlertAsync(Guid alertId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        
        AlertObject? alert;

        lock (_alertsLock)
        {
            if (!_activeAlerts.Remove(alertId, out alert))
            {
                return Result<AlertObject>.Fail()
                    .WithFailureType(FailureType.NotFound);
            }
        }

        await NotifyAlertsChangedAsync();

        return Result<AlertObject>.Ok(alert);
    }

    public Task<Result<IReadOnlyCollection<AlertObject>>> GetAlertsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        
        IReadOnlyCollection<AlertObject> alerts;

        lock (_alertsLock)
        {
            alerts = _activeAlerts.Values
                .ToList()
                .AsReadOnly();
        }
        
        return Task.FromResult<Result<IReadOnlyCollection<AlertObject>>>(
            Result<IReadOnlyCollection<AlertObject>>.Ok(alerts));
    }
    
    private async Task NotifyAlertsChangedAsync()
    {
        Func<Task>? handlers = AlertsChanged;

        if (handlers is null)
            return;

        foreach (Delegate @delegate in handlers.GetInvocationList())
        {
            Func<Task> handler = (Func<Task>)@delegate;
            await handler();
        }
    }
    
    private async void OnSettingsChanged(object? sender, UserSettings settings)
    {
        if (_settingsService.Current.ItemQuantityPrecision == _decimalPrecision)
        {
            return;
        }
        
        _decimalPrecision = _settingsService.Current.ItemQuantityPrecision;
            
        try
        {
            await InitializeAsync();
        }
        catch (Exception)
        {
            // Ignore.
        }
    }
    
    public void Dispose()
    {
        _settingsService.SettingsChanged -= OnSettingsChanged;
    }
}