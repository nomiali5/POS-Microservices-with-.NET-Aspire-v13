using Microsoft.EntityFrameworkCore;
using POS.Shared.Models;

namespace POS.ProductService.Data;

public class ProductDbContext : DbContext
{
    public ProductDbContext(DbContextOptions<ProductDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.SKU).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Category).HasMaxLength(100);
            entity.Property(e => e.Price).HasPrecision(18, 2);
            entity.HasIndex(e => e.SKU).IsUnique();
        });
    }

    public async Task SeedDataAsync()
    {
        if (!await Products.AnyAsync())
        {
            Products.AddRange(
                new Product
                {
                    Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Name = "Coffee - Regular",
                    Description = "Fresh brewed regular coffee",
                    SKU = "BEV-001",
                    Price = 2.99m,
                    Category = "Beverages",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    Name = "Sandwich - Ham & Cheese",
                    Description = "Classic ham and cheese sandwich",
                    SKU = "FOOD-001",
                    Price = 6.99m,
                    Category = "Food",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product
                {
                    Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    Name = "Chips - Potato",
                    Description = "Crispy potato chips",
                    SKU = "SNACK-001",
                    Price = 1.99m,
                    Category = "Snacks",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            );
            await SaveChangesAsync();
        }
    }
}
