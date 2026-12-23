using Microsoft.EntityFrameworkCore;

namespace JsonPatchDemo;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 7, Name = "Desk Lamp", Quantity = 12, Price = 39.90m },
            new Product { Id = 8, Name = "Office Chair", Quantity = 8, Price = 499m });
}
