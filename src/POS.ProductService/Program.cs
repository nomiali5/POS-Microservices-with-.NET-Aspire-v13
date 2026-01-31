using Microsoft.EntityFrameworkCore;
using POS.ProductService.Data;
using POS.Shared.DTOs;
using POS.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations (if available)
builder.AddServiceDefaults();

// Add PostgreSQL database context
// Check if running in Docker (connection string provided) or via Aspire
var connectionString = builder.Configuration.GetConnectionString("productdb");
if (!string.IsNullOrEmpty(connectionString))
{
    // Docker Compose mode - use standard EF Core
    builder.Services.AddDbContext<ProductDbContext>(options =>
        options.UseNpgsql(connectionString));
}
else
{
    // Aspire mode - use Aspire integration
    builder.AddNpgsqlDbContext<ProductDbContext>("productdb");
}

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "POS Product Service", Version = "v1" });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "POS Product Service v1"));
}

app.UseHttpsRedirection();

// Create database and tables on startup with retry for Docker
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();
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

// Product endpoints
var products = app.MapGroup("/api/products");

products.MapGet("/", async (ProductDbContext db) =>
{
    var productList = await db.Products.Where(p => p.IsActive).ToListAsync();
    return Results.Ok(productList.Select(p => new ProductResponse(
        p.Id, p.Name, p.Description, p.SKU, p.Price, p.Category, p.IsActive, p.CreatedAt, p.UpdatedAt)));
});

products.MapGet("/{id:guid}", async (Guid id, ProductDbContext db) =>
{
    var product = await db.Products.FindAsync(id);
    if (product is null) return Results.NotFound();
    
    return Results.Ok(new ProductResponse(
        product.Id, product.Name, product.Description, product.SKU, 
        product.Price, product.Category, product.IsActive, product.CreatedAt, product.UpdatedAt));
});

products.MapGet("/sku/{sku}", async (string sku, ProductDbContext db) =>
{
    var product = await db.Products.FirstOrDefaultAsync(p => p.SKU == sku);
    if (product is null) return Results.NotFound();
    
    return Results.Ok(new ProductResponse(
        product.Id, product.Name, product.Description, product.SKU, 
        product.Price, product.Category, product.IsActive, product.CreatedAt, product.UpdatedAt));
});

products.MapPost("/", async (CreateProductRequest request, ProductDbContext db) =>
{
    var product = new Product
    {
        Id = Guid.NewGuid(),
        Name = request.Name,
        Description = request.Description,
        SKU = request.SKU,
        Price = request.Price,
        Category = request.Category,
        IsActive = true,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    db.Products.Add(product);
    await db.SaveChangesAsync();

    return Results.Created($"/api/products/{product.Id}", 
        new ProductResponse(product.Id, product.Name, product.Description, product.SKU, 
            product.Price, product.Category, product.IsActive, product.CreatedAt, product.UpdatedAt));
});

products.MapPut("/{id:guid}", async (Guid id, UpdateProductRequest request, ProductDbContext db) =>
{
    var product = await db.Products.FindAsync(id);
    if (product is null) return Results.NotFound();

    product.Name = request.Name;
    product.Description = request.Description;
    product.Price = request.Price;
    product.Category = request.Category;
    product.IsActive = request.IsActive;
    product.UpdatedAt = DateTime.UtcNow;

    await db.SaveChangesAsync();

    return Results.Ok(new ProductResponse(
        product.Id, product.Name, product.Description, product.SKU, 
        product.Price, product.Category, product.IsActive, product.CreatedAt, product.UpdatedAt));
});

products.MapDelete("/{id:guid}", async (Guid id, ProductDbContext db) =>
{
    var product = await db.Products.FindAsync(id);
    if (product is null) return Results.NotFound();

    product.IsActive = false;
    product.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();

    return Results.NoContent();
});

app.Run();
