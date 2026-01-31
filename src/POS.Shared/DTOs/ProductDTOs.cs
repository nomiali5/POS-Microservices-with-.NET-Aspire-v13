namespace POS.Shared.DTOs;

public record CreateProductRequest(
    string Name,
    string Description,
    string SKU,
    decimal Price,
    string Category);

public record UpdateProductRequest(
    string Name,
    string Description,
    decimal Price,
    string Category,
    bool IsActive);

public record ProductResponse(
    Guid Id,
    string Name,
    string Description,
    string SKU,
    decimal Price,
    string Category,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);
