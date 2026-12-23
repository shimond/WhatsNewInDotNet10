namespace CSharp14;

// Product, as it comes from the shared Contracts package.
// field keyword: guards live in the setter, no hand-written backing field.
public class Product
{
    public int Id { get; set; }

    public required string Name
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Name is required")
            : value.Trim();
    }

    public required string Sku
    {
        get; set => field = value.Trim().ToUpperInvariant();
    }

    public decimal Price
    {
        get;
        set => field = value >= 0 ? value
            : throw new ArgumentOutOfRangeException(nameof(Price));
    }

    public int Stock { get; set; }   // no logic needed

    public required string TenantId { get; set; }

    public Promotion? Promotion { get; set; }

    // Goes through the Name setter, so the Trim always runs.
    public void Rename(string n) => Name = n;
}

public class Promotion
{
    public int Id { get; set; }
    public int Percent { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public int Uses { get; set; }
}

public static class Vat
{
    public const decimal Rate = 0.18m;   // Israel, 2025 onwards
}
