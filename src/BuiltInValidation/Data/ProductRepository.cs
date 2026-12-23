using System.Collections.Concurrent;
using BuiltInValidation.Models;

namespace BuiltInValidation.Data;

public record Product(int Id, string TenantId, string Name, int Quantity, decimal Price, string Sku);

public interface IProductRepository
{
    IReadOnlyList<Product> GetPage(string tenantId, int page, int pageSize);
    Product Add(string tenantId, CreateProduct product);
    bool Update(int id, UpdateProduct product);
    decimal SalesTotal(DateOnly from, DateOnly to);
}

public sealed class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<int, Product> _products = new();
    private int _nextId;

    public InMemoryProductRepository()
    {
        Add("acme", new CreateProduct("Desk Lamp", 25, 39.90m, "LMP-0001", null));
        Add("acme", new CreateProduct("Office Chair", 8, 499m, "CHR-0002", null));
    }

    public IReadOnlyList<Product> GetPage(string tenantId, int page, int pageSize) =>
        _products.Values
            .Where(p => p.TenantId == tenantId)
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

    public Product Add(string tenantId, CreateProduct product)
    {
        var id = Interlocked.Increment(ref _nextId);
        var created = new Product(id, tenantId, product.Name, product.Quantity, product.Price, product.Sku);
        _products[id] = created;
        return created;
    }

    public bool Update(int id, UpdateProduct product)
    {
        if (!_products.TryGetValue(id, out var existing))
            return false;

        _products[id] = existing with { Name = product.Name, Quantity = product.Quantity, Price = product.Price };
        return true;
    }

    // Demo only: a fake total so the report endpoint returns something.
    public decimal SalesTotal(DateOnly from, DateOnly to) => (to.DayNumber - from.DayNumber + 1) * 1_250m;
}
