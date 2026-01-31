using POS.Shared.Models;

namespace POS.Shared.DTOs;

public record CreateOrderRequest(
    Guid CustomerId,
    string CustomerName,
    List<CreateOrderItemRequest> Items,
    PaymentMethod PaymentMethod);

public record CreateOrderItemRequest(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice);

public record UpdateOrderStatusRequest(
    OrderStatus Status);

public record OrderResponse(
    Guid Id,
    string OrderNumber,
    Guid CustomerId,
    string CustomerName,
    List<OrderItemResponse> Items,
    decimal SubTotal,
    decimal Tax,
    decimal Total,
    OrderStatus Status,
    PaymentMethod PaymentMethod,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record OrderItemResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Total);
