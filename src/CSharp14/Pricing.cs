namespace CSharp14;

public class PricingService
{
    public int Calls { get; private set; }

    public int GetBestPercent(string sku)
    {
        Calls++;
        return sku.StartsWith("LMP") ? 15 : 10;
    }
}

// Used to show nameof on an unbound generic type.
public class Repository<T> where T : class
{
    public static string Describe() => nameof(Repository<>);   // "Repository"
}
