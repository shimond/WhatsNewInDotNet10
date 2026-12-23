#nullable enable
namespace CSharp14;

// In a real project a source generator writes this file.
// It holds the implementing declarations.
public partial class PriceWatcher
{
    private readonly decimal _limit;
    private Action<Product>? _handlers;

    public partial PriceWatcher(decimal limit)
        => _limit = limit;

    public partial event Action<Product>? PriceDropped
    {
        add => _handlers += value;
        remove => _handlers -= value;
    }
}
