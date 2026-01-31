using POS.Shared.Models;

namespace POS.Shared.DTOs;

public record CreateInventoryItemRequest(
    Guid ProductId,
    string ProductName,
    string SKU,
    int QuantityOnHand,
    int ReorderLevel,
    int ReorderQuantity,
    string Location);

public record UpdateInventoryRequest(
    int QuantityOnHand,
    int ReorderLevel,
    int ReorderQuantity,
    string Location);

public record StockAdjustmentRequest(
    Guid ProductId,
    int Quantity,
    MovementType Type,
    string Reference,
    string Notes);

public record InventoryResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string SKU,
    int QuantityOnHand,
    int ReorderLevel,
    int ReorderQuantity,
    string Location,
    DateTime LastRestockedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record StockMovementResponse(
    Guid Id,
    Guid ProductId,
    int Quantity,
    MovementType Type,
    string Reference,
    string Notes,
    DateTime CreatedAt);
