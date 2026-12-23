namespace CSharp14;

// Partial constructor and partial event (C# 14).
// This file is the part you write: the defining declarations.
public partial class PriceWatcher
{
    public partial PriceWatcher(decimal limit);
    public partial event Action<Product>? PriceDropped;

    public void Check(Product p)
    {
        if (p.Price < _limit) _handlers?.Invoke(p);
    }
}
