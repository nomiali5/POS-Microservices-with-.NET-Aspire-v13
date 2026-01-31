using Microsoft.EntityFrameworkCore;
using POS.InventoryService.Data;
using POS.Shared.DTOs;
using POS.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations (if available)
builder.AddServiceDefaults();

// Add PostgreSQL database context
// Check if running in Docker (connection string provided) or via Aspire
var connectionString = builder.Configuration.GetConnectionString("inventorydb");
if (!string.IsNullOrEmpty(connectionString))
{
    // Docker Compose mode - use standard EF Core
    builder.Services.AddDbContext<InventoryDbContext>(options =>
        options.UseNpgsql(connectionString));
}
else
{
    // Aspire mode - use Aspire integration
    builder.AddNpgsqlDbContext<InventoryDbContext>("inventorydb");
}

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "POS Inventory Service", Version = "v1" });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "POS Inventory Service v1"));
}

app.UseHttpsRedirection();

// Create database and tables on startup with retry for Docker
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    var retries = 10;
    while (retries > 0)
    {
        try
        {
            await db.Database.EnsureCreatedAsync();
            await db.SeedDataAsync();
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

// Inventory endpoints
var inventory = app.MapGroup("/api/inventory");

inventory.MapGet("/", async (InventoryDbContext db) =>
{
    var items = await db.InventoryItems.ToListAsync();
    return Results.Ok(items.Select(i => new InventoryResponse(
        i.Id, i.ProductId, i.ProductName, i.SKU, i.QuantityOnHand, 
        i.ReorderLevel, i.ReorderQuantity, i.Location, i.LastRestockedAt, i.CreatedAt, i.UpdatedAt)));
});

inventory.MapGet("/{id:guid}", async (Guid id, InventoryDbContext db) =>
{
    var item = await db.InventoryItems.FindAsync(id);
    if (item is null) return Results.NotFound();

    return Results.Ok(new InventoryResponse(
        item.Id, item.ProductId, item.ProductName, item.SKU, item.QuantityOnHand,
        item.ReorderLevel, item.ReorderQuantity, item.Location, item.LastRestockedAt, item.CreatedAt, item.UpdatedAt));
});

inventory.MapGet("/product/{productId:guid}", async (Guid productId, InventoryDbContext db) =>
{
    var item = await db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId);
    if (item is null) return Results.NotFound();

    return Results.Ok(new InventoryResponse(
        item.Id, item.ProductId, item.ProductName, item.SKU, item.QuantityOnHand,
        item.ReorderLevel, item.ReorderQuantity, item.Location, item.LastRestockedAt, item.CreatedAt, item.UpdatedAt));
});

inventory.MapGet("/low-stock", async (InventoryDbContext db) =>
{
    var items = await db.InventoryItems
        .Where(i => i.QuantityOnHand <= i.ReorderLevel)
        .ToListAsync();

    return Results.Ok(items.Select(i => new InventoryResponse(
        i.Id, i.ProductId, i.ProductName, i.SKU, i.QuantityOnHand,
        i.ReorderLevel, i.ReorderQuantity, i.Location, i.LastRestockedAt, i.CreatedAt, i.UpdatedAt)));
});

inventory.MapPost("/", async (CreateInventoryItemRequest request, InventoryDbContext db) =>
{
    var item = new InventoryItem
    {
        Id = Guid.NewGuid(),
        ProductId = request.ProductId,
        ProductName = request.ProductName,
        SKU = request.SKU,
        QuantityOnHand = request.QuantityOnHand,
        ReorderLevel = request.ReorderLevel,
        ReorderQuantity = request.ReorderQuantity,
        Location = request.Location,
        LastRestockedAt = DateTime.UtcNow,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    db.InventoryItems.Add(item);
    await db.SaveChangesAsync();

    return Results.Created($"/api/inventory/{item.Id}",
        new InventoryResponse(item.Id, item.ProductId, item.ProductName, item.SKU, item.QuantityOnHand,
            item.ReorderLevel, item.ReorderQuantity, item.Location, item.LastRestockedAt, item.CreatedAt, item.UpdatedAt));
});

inventory.MapPut("/{id:guid}", async (Guid id, UpdateInventoryRequest request, InventoryDbContext db) =>
{
    var item = await db.InventoryItems.FindAsync(id);
    if (item is null) return Results.NotFound();

    item.QuantityOnHand = request.QuantityOnHand;
    item.ReorderLevel = request.ReorderLevel;
    item.ReorderQuantity = request.ReorderQuantity;
    item.Location = request.Location;
    item.UpdatedAt = DateTime.UtcNow;

    await db.SaveChangesAsync();

    return Results.Ok(new InventoryResponse(
        item.Id, item.ProductId, item.ProductName, item.SKU, item.QuantityOnHand,
        item.ReorderLevel, item.ReorderQuantity, item.Location, item.LastRestockedAt, item.CreatedAt, item.UpdatedAt));
});

inventory.MapPost("/adjust", async (StockAdjustmentRequest request, InventoryDbContext db) =>
{
    var item = await db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == request.ProductId);
    if (item is null) return Results.NotFound();

    // Apply the adjustment
    switch (request.Type)
    {
        case MovementType.In:
            item.QuantityOnHand += request.Quantity;
            item.LastRestockedAt = DateTime.UtcNow;
            break;
        case MovementType.Out:
            item.QuantityOnHand -= request.Quantity;
            break;
        case MovementType.Adjustment:
            item.QuantityOnHand = request.Quantity;
            break;
        case MovementType.Transfer:
            item.QuantityOnHand -= request.Quantity;
            break;
    }

    item.UpdatedAt = DateTime.UtcNow;

    // Record the movement
    var movement = new StockMovement
    {
        Id = Guid.NewGuid(),
        ProductId = request.ProductId,
        Quantity = request.Quantity,
        Type = request.Type,
        Reference = request.Reference,
        Notes = request.Notes,
        CreatedAt = DateTime.UtcNow
    };

    db.StockMovements.Add(movement);
    await db.SaveChangesAsync();

    return Results.Ok(new StockMovementResponse(
        movement.Id, movement.ProductId, movement.Quantity, movement.Type,
        movement.Reference, movement.Notes, movement.CreatedAt));
});

inventory.MapGet("/movements/{productId:guid}", async (Guid productId, InventoryDbContext db) =>
{
    var movements = await db.StockMovements
        .Where(m => m.ProductId == productId)
        .OrderByDescending(m => m.CreatedAt)
        .ToListAsync();

    return Results.Ok(movements.Select(m => new StockMovementResponse(
        m.Id, m.ProductId, m.Quantity, m.Type, m.Reference, m.Notes, m.CreatedAt)));
});

app.Run();
