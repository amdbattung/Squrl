using System.Runtime.ExceptionServices;
using Squrl.App.Common;
using Squrl.App.Enums;
using Squrl.App.Features.Items.DTOs;

namespace Squrl.App.Services.Inventory;

public sealed class InventoryLoggingDecorator : IInventoryService
{
    private readonly IInventoryService _inventoryService;
    private readonly ILogger<InventoryLoggingDecorator> _logger;

    public InventoryLoggingDecorator(IInventoryService inventoryService,
        ILogger<InventoryLoggingDecorator> logger)
    {
        _inventoryService = inventoryService;
        _logger = logger;
    }

    public async Task<Result<GetManyItemsDto>> GetManyItemsAsync(
        string? search = null,
        int pageNumber = 1,
        int pageSize = 10,
        SortDirection orderDirection = SortDirection.Ascending,
        CancellationToken cancellationToken = default)
    {
        Result<GetManyItemsDto> result;

        try
        {
            result = await _inventoryService.GetManyItemsAsync(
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
            _logger.LogError(e, "Get Many Items Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Get Many Items Request: {Count} items successfully fetched.",
                result.Value?.Items?.Count);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Get Many Items Request: {Message}",
                    result.Message ?? "Failed to retrieve items.");
                break;

            case FailureType.Exception:
            
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Get Many Items Request: Unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to retrieve items, something went wrong."))
                    .Throw();

                break;

            default:
                _logger.LogError(result.Exception,
                    "Get Many Items Request: Unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to retrieve items, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetItemDto>> CreateItemAsync(
        CreateItemDto item,
        Stream? photo = null,
        CancellationToken cancellationToken = default)
    {
        Result<GetItemDto> result;

        try
        {
            result = await _inventoryService.CreateItemAsync(item, photo, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Create Item Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Create Item Request: item {Name} successfully created.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Create Item Request: {Message}",
                    result.Message ?? "Failed to create item.");
                break;
            
            case FailureType.Exception:

            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Create Item Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to create item, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Create Item Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to create item, something went wrong."))
                    .Throw();

                break;
        }
    
        return result;
    }

    public async Task<Result<GetItemDto>> GetItemByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Result<GetItemDto> result;

        try
        {
            result = await _inventoryService.GetItemByIdAsync(id, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Get Item By ID Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Get Item By ID Request: item {Name} successfully fetched.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Get Item By ID Request: {Message}",
                    result.Message ?? "Failed to retrieve item.");
                break;
            
            case FailureType.Exception:

            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Get Item By ID Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to retrieve item, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Get Item By ID Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to retrieve item, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetItemDto>> UpdateItemAsync(
        Guid id,
        UpdateItemDto item,
        Stream? photo = null,
        CancellationToken cancellationToken = default)
    {
        Result<GetItemDto> result;

        try
        {
            result = await _inventoryService.UpdateItemAsync(id, item, photo, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Update Item Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Update Item Request: item {Name} successfully updated.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Update Item Request: {Message}",
                    result.Message ?? "Failed to update item.");
                break;
            
            case FailureType.Exception:

            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Update Item Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to update item, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Update Item Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to update item, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetItemDto>> DeleteItemAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Result<GetItemDto> result;

        try
        {
            result = await _inventoryService.DeleteItemAsync(id, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Delete Item Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Delete Item Request: item {Name} successfully deleted.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Delete Item Request: {Message}",
                    result.Message ?? "Failed to delete item.");
                break;
            
            case FailureType.Exception:

            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Delete Item Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to delete item, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Delete Item Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to delete item, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetItemDto>> AddStocksAsync(Guid itemId, decimal quantity, CancellationToken cancellationToken = default)
    {
        Result<GetItemDto> result;

        try
        {
            result = await _inventoryService.AddStocksAsync(itemId, quantity, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Add Stocks Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Add Stocks Request: {Quantity} stocks added to item {Name}.",
                result.Value?.Name,
                quantity);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Add Stocks Request: {Message}",
                    result.Message ?? "Failed to add stocks.");
                break;
            
            case FailureType.Exception:

            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Add Stocks Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to add stocks, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Add Stocks Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to add stocks, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetItemDto>> RemoveStocksAsync(Guid itemId, decimal quantity, CancellationToken cancellationToken = default)
    {
        Result<GetItemDto> result;

        try
        {
            result = await _inventoryService.RemoveStocksAsync(itemId, quantity, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Remove Stocks Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Remove Stocks Request: {Quantity} stocks removed from item {Name}.",
                result.Value?.Name,
                quantity);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Remove Stocks Request: {Message}",
                    result.Message ?? "Failed to remove stocks.");
                break;
            
            case FailureType.Exception:

            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Remove Stocks Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to remove stocks, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Remove Stocks Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to remove stocks, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result<GetItemDto>> DynamicStockUpdateAsync(Guid itemId, string quantity, CancellationToken cancellationToken = default)
    {
        Result<GetItemDto> result;

        try
        {
            result = await _inventoryService.DynamicStockUpdateAsync(itemId, quantity, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Update Stocks Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Update Stocks Request: stocks updated from item {Name}.",
                result.Value?.Name);
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Update Stocks Request: {Message}",
                    result.Message ?? "Failed to update stocks.");
                break;
            
            case FailureType.Exception:
            
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Update Stocks Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to update stocks, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Update Stocks Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to update stocks, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result> ExportItemsAsCsvAsync(Stream destination, CancellationToken cancellationToken = default)
    {
        Result result;

        try
        {
            result = await _inventoryService.ExportItemsAsCsvAsync(destination, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Export Items As CSV Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Export Items As CSV Request: items successfully exported.");
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Export Items As CSV Request: {Message}",
                    result.Message ?? "Failed to export items.");
                break;
            
            case FailureType.Exception:
            
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Export Items As CSV Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to export items, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Export Items As CSV Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to export items, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }

    public async Task<Result> ExportItemsAsExcelAsync(Stream destination, CancellationToken cancellationToken = default)
    {
        Result result;

        try
        {
            result = await _inventoryService.ExportItemsAsExcelAsync(destination, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Export Items As Excel Request: unhandled exception.");
            throw;
        }

        if (result.IsSuccess)
        {
            _logger.LogInformation("Export Items As Excel Request: items successfully exported.");
        }
        else switch (result.FailureType)
        {
            case FailureType.Validation:
            
            case FailureType.NotFound:
            
            case FailureType.BusinessLogic:
                _logger.LogInformation(result.Exception,
                    "Export Items As Excel Request: {Message}",
                    result.Message ?? "Failed to export items.");
                break;
            
            case FailureType.Exception:
            
            case FailureType.Unexpected:
                _logger.LogError(result.Exception,
                    "Export Items As Excel Request: unhandled exception.");
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to export items, something went wrong."))
                    .Throw();

                break;
                
            default:
                _logger.LogError(result.Exception,
                    "Export Items As Excel Request: unhandled failure type {FailureType}.",
                    Enum.GetName(result.FailureType ?? FailureType.Exception));
                
                if (result.Exception is not null)
                {
                    ExceptionDispatchInfo.Capture(result.Exception).Throw();
                }

                ExceptionDispatchInfo.Capture(new Exception(
                        result.Message ?? "Failed to export items, something went wrong."))
                    .Throw();

                break;
        }
        
        return result;
    }
}