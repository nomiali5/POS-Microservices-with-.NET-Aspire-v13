using Microsoft.EntityFrameworkCore;
using POS.Shared.Models;

namespace POS.InventoryService.Data;

public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options)
    {
    }

    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProductName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.SKU).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Location).HasMaxLength(100);
            entity.HasIndex(e => e.ProductId).IsUnique();
            entity.HasIndex(e => e.SKU).IsUnique();
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Reference).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.HasIndex(e => e.ProductId);
        });
    }

    public async Task SeedDataAsync()
    {
        if (!await InventoryItems.AnyAsync())
        {
            InventoryItems.AddRange(
                new InventoryItem
                {
                    Id = Guid.Parse("aaaa1111-1111-1111-1111-111111111111"),
                    ProductId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    ProductName = "Coffee - Regular",
                    SKU = "BEV-001",
                    QuantityOnHand = 100,
                    ReorderLevel = 20,
                    ReorderQuantity = 50,
                    Location = "Shelf A1",
                    LastRestockedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new InventoryItem
                {
                    Id = Guid.Parse("bbbb2222-2222-2222-2222-222222222222"),
                    ProductId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    ProductName = "Sandwich - Ham & Cheese",
                    SKU = "FOOD-001",
                    QuantityOnHand = 25,
                    ReorderLevel = 10,
                    ReorderQuantity = 20,
                    Location = "Refrigerator B2",
                    LastRestockedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new InventoryItem
                {
                    Id = Guid.Parse("cccc3333-3333-3333-3333-333333333333"),
                    ProductId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    ProductName = "Chips - Potato",
                    SKU = "SNACK-001",
                    QuantityOnHand = 50,
                    ReorderLevel = 15,
                    ReorderQuantity = 30,
                    Location = "Shelf C3",
                    LastRestockedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            );
            await SaveChangesAsync();
        }
    }
}
