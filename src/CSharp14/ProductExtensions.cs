using System.Globalization;

namespace CSharp14;

public delegate bool TryParse<T>(string text, out T result);

// Extension members: Product comes from a package we don't own,
// so we add members from the outside.
public static class ProductExtensions
{
    extension(Product p)
    {
        public bool IsInStock => p.Stock > 0;
        public decimal PriceWithVat =>
            p.Price * (1 + Vat.Rate);
        public void ApplyDiscount(int percent) =>
            p.Price -= p.Price * percent / 100;
    }

    // A block with only a type: static members, called as Product.FromCsvLine(...)
    extension(Product)
    {
        public static Product FromCsvLine(string csv)
        {
            // name,sku,price,stock,tenant
            var parts = csv.Split(',');

            // C# 14: out without writing the parameter types
            TryParse<decimal> parsePrice = (text, out price) =>
                decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out price);

            if (!parsePrice(parts[2], out var price))
                throw new FormatException($"Bad price: {parts[2]}");

            return new Product
            {
                Name = parts[0],
                Sku = parts[1],
                Price = price,
                Stock = int.Parse(parts[3], CultureInfo.InvariantCulture),
                TenantId = parts[4]
            };
        }
    }
}

// The C# 13 way, kept for comparison: classic this-methods still work
// and compile to the same kind of static methods.
public static class ProductExtensionsCSharp13
{
    public static bool IsInStockOld(this Product p) => p.Stock > 0;
}
