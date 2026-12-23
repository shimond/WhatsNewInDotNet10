using Microsoft.EntityFrameworkCore;

namespace CSharp14;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // SQLite has no native decimal; store as double for ordering/filtering in the demo.
        b.Entity<Product>().Property(p => p.Price).HasConversion<double>();
    }
}
