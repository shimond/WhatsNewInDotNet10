using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace EfCore10Demo;

// Filter names in one place: no typos, one place to rename
public static class Filters { public const string SoftDelete = "SoftDelete", Tenant = "Tenant"; }

public interface ITenantContext { string Id { get; } }

// The tenant comes from the "tenant_id" claim of the JWT of the current request
public sealed class JwtTenantContext(IHttpContextAccessor http) : ITenantContext
{
    public string Id => http.HttpContext?.User.FindFirstValue("tenant_id")
        ?? throw new UnauthorizedAccessException("No tenant claim");
}

public class AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // EF Core 10: several named filters on one entity
        b.Entity<Product>()
            .HasQueryFilter(Filters.SoftDelete, p => !p.IsDeleted)
            .HasQueryFilter(Filters.Tenant, p => p.TenantId == tenant.Id);

        // EF Core 10: complex types mapped to JSON, optional complex type allowed
        b.Entity<Customer>(c =>
        {
            c.ComplexProperty(x => x.ShippingAddress, x => x.ToJson());
            c.ComplexProperty(x => x.BillingAddress, x => x.ToJson());
        });
    }

    public void Seed()
    {
        if (Products.IgnoreQueryFilters().Any()) return;

        Suppliers.AddRange(new Supplier { Id = 1, Name = "Lumen Ltd" }, new Supplier { Id = 2, Name = "SitWell" });
        Products.AddRange(
            new Product { TenantId = "acme", Name = "Desk Lamp", Quantity = 25, Price = 39.9, SupplierId = 1, UpdatedAt = DateTime.UtcNow },
            new Product { TenantId = "acme", Name = "Office Chair", Quantity = 8, Price = 499, SupplierId = 2, UpdatedAt = DateTime.UtcNow },
            new Product { TenantId = "acme", Name = "Cable Tray", Quantity = 40, Price = 19, SupplierId = null, UpdatedAt = DateTime.UtcNow },
            new Product { TenantId = "acme", Name = "Old Monitor", Quantity = 0, Price = 120, IsDeleted = true, UpdatedAt = DateTime.UtcNow },
            new Product { TenantId = "globex", Name = "Globex Secret Desk", Quantity = 3, Price = 900, SupplierId = 2, UpdatedAt = DateTime.UtcNow });
        Customers.Add(new Customer
        {
            Name = "Dana Levi",
            ShippingAddress = new Address { Street = "Herzl 10", City = "Tel Aviv", Zip = "6100000" }
        });
        SaveChanges();
    }
}
