using System.Runtime.ExceptionServices;
using Squrl.App.Common;
using Squrl.App.Enums;
using Squrl.App.Features.Suppliers.DTOs;

namespace Squrl.App.Services.Supplier;

public sealed class SupplierLoggingDecorator : ISupplierService
{
    private readonly ISupplierService _supplierService;
    private readonly ILogger<SupplierLoggingDecorator> _logger;

    public SupplierLoggingDecorator(ISupplierService supplierService,
        ILogger<SupplierLoggingDecorator> logger)
    {
        _supplierService = supplierService;
        _logger = logger;
    }
    
    public async Task<Result<GetManySuppliersDto>> GetManySuppliersAsync(
        string? search = null,
        int pageNumber = 1,
        int pageSize = 10,
        SortDirection orderDirection = SortDirection.Ascending,
        CancellationToken cancellationToken = default)
    {
        Result<GetManySuppliersDto> result;
        
        try
        {
            result = await _supplierService.GetManySuppliersAsync(
                search,
                pageNumber,
                pageSize,
                orderDirection,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Get Many Suppliers Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Get Many Suppliers Request: {Count} suppliers successfully fetched.",
                result.Value?.Suppliers?.Count);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Get Many Suppliers Request: {Message}",
                    result.Message ?? "Failed to retrieve suppliers.");
                break;

            case FailureType.Exception:
            
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Get Many Suppliers Request: Unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to retrieve suppliers, something went wrong."))
                    .Throw();

                break;

            default:
                _logger.LogError(result.Exception,
                    "Get Many Suppliers Request: Unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to retrieve suppliers, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetSupplierDto>> CreateSupplierAsync(CreateSupplierDto supplier, CancellationToken cancellationToken = default)
    {
        Result<GetSupplierDto> result;

        try
        {
            result = await _supplierService.CreateSupplierAsync(supplier, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Create Supplier Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Create Supplier Request: supplier {Name} successfully created.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
                
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Create Supplier Request: {Message}",
                    result.Message ?? "Failed to create supplier.");
                break;

            case FailureType.Exception:

            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Create Supplier Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to create supplier, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Create Supplier Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to create supplier, something went wrong."))
                    .Throw();

                break;
        }
    
        return result;
    }

    public async Task<Result<GetSupplierDto>> GetSupplierByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Result<GetSupplierDto> result;

        try
        {
            result = await _supplierService.GetSupplierByIdAsync(id, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Get Supplier By ID Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Get Supplier By ID Request: supplier {Name} successfully fetched.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Get Supplier By ID Request: {Message}",
                    result.Message ?? "Failed to retrieve supplier.");
                break;
            
            case FailureType.Exception:
                
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Get Supplier By ID Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to retrieve supplier, something went wrong."))
                    .Throw();

                break;
            
            default:
                _logger.LogError(result.Exception,
                    "Get Supplier By ID Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to retrieve supplier, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetSupplierDto>> UpdateSupplierAsync(Guid id, UpdateSupplierDto supplier, CancellationToken cancellationToken = default)
    {
        Result<GetSupplierDto> result;

        try
        { 
            result = await _supplierService.UpdateSupplierAsync(id, supplier, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Update Supplier Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Update Supplier Request: supplier {Name} successfully updated.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Update Supplier Request: {Message}",
                    result.Message ?? "Failed to update supplier.");
                break;
            
            case FailureType.Exception:
                _logger.LogError(result.Exception,
                    "Update Supplier Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to update supplier, something went wrong."))
                    .Throw();

                break;
            
            default:
                _logger.LogError(result.Exception,
                    "Update Supplier Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to updage supplier, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetSupplierDto>> DeleteSupplierAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Result<GetSupplierDto> result;

        try
        {
            result = await _supplierService.DeleteSupplierAsync(id, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Delete Supplier Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Delete Supplier Request: supplier {Name} successfully deleted.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Delete Supplier Request: {Message}",
                    result.Message ?? "Failed to delete supplier.");
                break;
            
            case FailureType.Exception:
            
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Delete Supplier Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to delete supplier, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Delete Supplier Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to delete supplier, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result> ExportSuppliersAsCsvAsync(Stream destination,
        CancellationToken cancellationToken = default)
    {
        Result result;

        try
        {
            result = await _supplierService.ExportSuppliersAsCsvAsync(destination, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Export Suppliers As CSV Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Export Suppliers As CSV Request: suppliers successfully exported.");
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Export Suppliers As CSV Request: {Message}",
                    result.Message ?? "Failed to export suppliers.");
                break;
            
            case FailureType.Exception:
            
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Export Suppliers As CSV Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to export suppliers, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Export Suppliers As CSV Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to export suppliers, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result> ExportSuppliersAsExcelAsync(Stream destination, CancellationToken cancellationToken = default)
    {
        Result result;

        try
        {
            result = await _supplierService.ExportSuppliersAsExcelAsync(destination, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Export Suppliers As Excel Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Export Suppliers As Excel Request: suppliers successfully exported.");
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Export Suppliers As Excel Request: {Message}",
                    result.Message ?? "Failed to export suppliers.");
                break;
            
            case FailureType.Exception:
            
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Export Suppliers As Excel Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to export suppliers, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Export Suppliers As CSV Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to export suppliers, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }
}