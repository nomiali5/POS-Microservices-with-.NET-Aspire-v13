using Microsoft.EntityFrameworkCore;
using POS.OrderService.Data;
using POS.Shared.DTOs;
using POS.Shared.Models;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations (if available)
builder.AddServiceDefaults();

// Add PostgreSQL database context
// Check if running in Docker (connection string provided) or via Aspire
var connectionString = builder.Configuration.GetConnectionString("orderdb");
if (!string.IsNullOrEmpty(connectionString))
{
    // Docker Compose mode - use standard EF Core
    builder.Services.AddDbContext<OrderDbContext>(options =>
        options.UseNpgsql(connectionString));
}
else
{
    // Aspire mode - use Aspire integration
    builder.AddNpgsqlDbContext<OrderDbContext>("orderdb");
}

// Add HTTP clients for inter-service communication
builder.Services.AddHttpClient("productservice", client =>
{
    client.BaseAddress = new Uri("https+http://productservice");
}).AddServiceDiscovery();

builder.Services.AddHttpClient("inventoryservice", client =>
{
    client.BaseAddress = new Uri("https+http://inventoryservice");
}).AddServiceDiscovery();

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "POS Order Service", Version = "v1" });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "POS Order Service v1"));
}

app.UseHttpsRedirection();

// Create database and tables on startup with retry for Docker
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    var retries = 10;
    while (retries > 0)
    {
        try
        {
            await db.Database.EnsureCreatedAsync();
            break;
        }
        catch (Exception)
        {
            retries--;
            if (retries == 0) throw;
            await Task.Delay(3000);
        }
    }
}

// Order endpoints
var orders = app.MapGroup("/api/orders");

orders.MapGet("/", async (OrderDbContext db) =>
{
    var orderList = await db.Orders.Include(o => o.Items).ToListAsync();
    return Results.Ok(orderList.Select(o => new OrderResponse(
        o.Id, o.OrderNumber, o.CustomerId, o.CustomerName,
        o.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Total)).ToList(),
        o.SubTotal, o.Tax, o.Total, o.Status, o.PaymentMethod, o.CreatedAt, o.UpdatedAt)));
});

orders.MapGet("/{id:guid}", async (Guid id, OrderDbContext db) =>
{
    var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
    if (order is null) return Results.NotFound();

    return Results.Ok(new OrderResponse(
        order.Id, order.OrderNumber, order.CustomerId, order.CustomerName,
        order.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Total)).ToList(),
        order.SubTotal, order.Tax, order.Total, order.Status, order.PaymentMethod, order.CreatedAt, order.UpdatedAt));
});

orders.MapGet("/number/{orderNumber}", async (string orderNumber, OrderDbContext db) =>
{
    var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
    if (order is null) return Results.NotFound();

    return Results.Ok(new OrderResponse(
        order.Id, order.OrderNumber, order.CustomerId, order.CustomerName,
        order.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Total)).ToList(),
        order.SubTotal, order.Tax, order.Total, order.Status, order.PaymentMethod, order.CreatedAt, order.UpdatedAt));
});

orders.MapPost("/", async (CreateOrderRequest request, OrderDbContext db) =>
{
    var order = new Order
    {
        Id = Guid.NewGuid(),
        OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}",
        CustomerId = request.CustomerId,
        CustomerName = request.CustomerName,
        PaymentMethod = request.PaymentMethod,
        Status = OrderStatus.Pending,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    foreach (var item in request.Items)
    {
        var orderItem = new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            ProductId = item.ProductId,
            ProductName = item.ProductName,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            Total = item.Quantity * item.UnitPrice
        };
        order.Items.Add(orderItem);
    }

    order.SubTotal = order.Items.Sum(i => i.Total);
    order.Tax = order.SubTotal * 0.08m; // 8% tax
    order.Total = order.SubTotal + order.Tax;

    db.Orders.Add(order);
    await db.SaveChangesAsync();

    return Results.Created($"/api/orders/{order.Id}",
        new OrderResponse(
            order.Id, order.OrderNumber, order.CustomerId, order.CustomerName,
            order.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Total)).ToList(),
            order.SubTotal, order.Tax, order.Total, order.Status, order.PaymentMethod, order.CreatedAt, order.UpdatedAt));
});

orders.MapPut("/{id:guid}/status", async (Guid id, UpdateOrderStatusRequest request, OrderDbContext db) =>
{
    var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
    if (order is null) return Results.NotFound();

    order.Status = request.Status;
    order.UpdatedAt = DateTime.UtcNow;

    await db.SaveChangesAsync();

    return Results.Ok(new OrderResponse(
        order.Id, order.OrderNumber, order.CustomerId, order.CustomerName,
        order.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Total)).ToList(),
        order.SubTotal, order.Tax, order.Total, order.Status, order.PaymentMethod, order.CreatedAt, order.UpdatedAt));
});

orders.MapGet("/customer/{customerId:guid}", async (Guid customerId, OrderDbContext db) =>
{
    var orderList = await db.Orders
        .Include(o => o.Items)
        .Where(o => o.CustomerId == customerId)
        .OrderByDescending(o => o.CreatedAt)
        .ToListAsync();

    return Results.Ok(orderList.Select(o => new OrderResponse(
        o.Id, o.OrderNumber, o.CustomerId, o.CustomerName,
        o.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Total)).ToList(),
        o.SubTotal, o.Tax, o.Total, o.Status, o.PaymentMethod, o.CreatedAt, o.UpdatedAt)));
});

// NEW: Endpoint that calls ProductService and InventoryService for distributed tracing demo
orders.MapPost("/create-validated", async (CreateOrderRequest request, OrderDbContext db, IHttpClientFactory httpClientFactory, ILogger<Program> logger) =>
{
    logger.LogInformation("Starting validated order creation for customer {CustomerId}", request.CustomerId);
    
    var productClient = httpClientFactory.CreateClient("productservice");
    var inventoryClient = httpClientFactory.CreateClient("inventoryservice");
    
    var orderItems = new List<OrderItem>();
    decimal subTotal = 0;
    
    // Validate each product and check inventory
    foreach (var item in request.Items)
    {
        // 1. Get product details from ProductService
        logger.LogInformation("Fetching product {ProductId} from ProductService", item.ProductId);
        var productResponse = await productClient.GetAsync($"/api/products/{item.ProductId}");
        
        if (!productResponse.IsSuccessStatusCode)
        {
            logger.LogWarning("Product {ProductId} not found", item.ProductId);
            return Results.BadRequest($"Product {item.ProductId} not found");
        }
        
        var productJson = await productResponse.Content.ReadAsStringAsync();
        var product = JsonSerializer.Deserialize<ProductResponse>(productJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        
        if (product == null)
        {
            return Results.BadRequest($"Failed to parse product {item.ProductId}");
        }
        
        // 2. Check inventory from InventoryService
        logger.LogInformation("Checking inventory for product {ProductId}", item.ProductId);
        var inventoryResponse = await inventoryClient.GetAsync($"/api/inventory/product/{item.ProductId}");
        
        if (!inventoryResponse.IsSuccessStatusCode)
        {
            logger.LogWarning("Inventory not found for product {ProductId}", item.ProductId);
            return Results.BadRequest($"Inventory not found for product {item.ProductId}");
        }
        
        var inventoryJson = await inventoryResponse.Content.ReadAsStringAsync();
        var inventory = JsonSerializer.Deserialize<InventoryResponse>(inventoryJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        
        if (inventory == null || inventory.QuantityOnHand < item.Quantity)
        {
            logger.LogWarning("Insufficient inventory for product {ProductId}. Available: {Available}, Requested: {Requested}", 
                item.ProductId, inventory?.QuantityOnHand ?? 0, item.Quantity);
            return Results.BadRequest($"Insufficient inventory for product {product.Name}. Available: {inventory?.QuantityOnHand ?? 0}");
        }
        
        // 3. Create order item with validated data
        var itemTotal = product.Price * item.Quantity;
        orderItems.Add(new OrderItem
        {
            Id = Guid.NewGuid(),
            ProductId = item.ProductId,
            ProductName = product.Name,
            Quantity = item.Quantity,
            UnitPrice = product.Price,
            Total = itemTotal
        });
        subTotal += itemTotal;
        
        // 4. Update inventory (reserve stock) using POST /api/inventory/adjust
        logger.LogInformation("Reserving {Quantity} units of product {ProductId}", item.Quantity, item.ProductId);
        var adjustRequest = new 
        { 
            ProductId = item.ProductId, 
            Quantity = item.Quantity, 
            Type = 1, // MovementType.Out = 1
            Reference = $"Order-{DateTime.UtcNow:yyyyMMddHHmmss}",
            Notes = "Reserved for order"
        };
        var adjustContent = new StringContent(JsonSerializer.Serialize(adjustRequest), System.Text.Encoding.UTF8, "application/json");
        var adjustResponse = await inventoryClient.PostAsync("/api/inventory/adjust", adjustContent);
        
        if (!adjustResponse.IsSuccessStatusCode)
        {
            var errorContent = await adjustResponse.Content.ReadAsStringAsync();
            logger.LogError("Failed to update inventory for product {ProductId}. Status: {Status}, Error: {Error}", 
                item.ProductId, adjustResponse.StatusCode, errorContent);
            return Results.Problem($"Failed to update inventory: {errorContent}");
        }
    }
    
    // 5. Create the order
    var tax = subTotal * 0.1m;
    var total = subTotal + tax;
    
    var order = new Order
    {
        Id = Guid.NewGuid(),
        OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}",
        CustomerId = request.CustomerId,
        CustomerName = request.CustomerName,
        Items = orderItems,
        SubTotal = subTotal,
        Tax = tax,
        Total = total,
        Status = OrderStatus.Processing,
        PaymentMethod = request.PaymentMethod,
        CreatedAt = DateTime.UtcNow
    };
    
    db.Orders.Add(order);
    await db.SaveChangesAsync();
    
    logger.LogInformation("Order {OrderNumber} created successfully with {ItemCount} items, total: {Total}", 
        order.OrderNumber, orderItems.Count, total);
    
    return Results.Created($"/api/orders/{order.Id}", new OrderResponse(
        order.Id, order.OrderNumber, order.CustomerId, order.CustomerName,
        order.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Total)).ToList(),
        order.SubTotal, order.Tax, order.Total, order.Status, order.PaymentMethod, order.CreatedAt, order.UpdatedAt));
})
.WithName("CreateValidatedOrder")
.WithDescription("Creates an order after validating products and checking inventory across services");

app.Run();
