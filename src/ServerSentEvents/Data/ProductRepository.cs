using System.Collections.Concurrent;

namespace ServerSentEvents.Data;

public record Product(int Id, string Name, int Quantity);

public interface IProductRepository
{
    IReadOnlyList<Product> GetAll();
    Task<Product?> UpdateStockAsync(int id, int quantity);
    Task<Product?> DeleteAsync(int id);
}

// In-memory stand-in for the EF Core repository from module 9.
public sealed class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<int, Product> _products = new()
    {
        [1] = new(1, "Desk Lamp", 25),
        [2] = new(2, "Office Chair", 8),
        [3] = new(3, "Monitor Arm", 12)
    };

    public IReadOnlyList<Product> GetAll() => _products.Values.OrderBy(p => p.Id).ToList();

    public Task<Product?> UpdateStockAsync(int id, int quantity)
    {
        if (!_products.TryGetValue(id, out var existing))
            return Task.FromResult<Product?>(null);

        var updated = existing with { Quantity = quantity };
        _products[id] = updated;
        return Task.FromResult<Product?>(updated);
    }

    public Task<Product?> DeleteAsync(int id) =>
        Task.FromResult<Product?>(_products.TryRemove(id, out var removed) ? removed : null);
}
