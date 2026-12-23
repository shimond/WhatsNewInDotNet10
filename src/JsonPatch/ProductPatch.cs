using System.ComponentModel.DataAnnotations;

namespace JsonPatchDemo;

// Only the fields clients may change. Patch this, never the entity.
public sealed class ProductPatch
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Range(0, 100_000)] public int Quantity { get; set; }
    [Range(0.01, 100_000)] public decimal Price { get; set; }

    public static ProductPatch From(Product p) =>
        new() { Name = p.Name, Quantity = p.Quantity, Price = p.Price };

    public void CopyTo(Product p) =>
        (p.Name, p.Quantity, p.Price) = (Name, Quantity, Price);

    // Built-in validation checks the request (a list of operations);
    // the patched result is validated here.
    public Dictionary<string, string[]> Validate()
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(this, new(this), results, validateAllProperties: true);
        return results.GroupBy(r => r.MemberNames.FirstOrDefault() ?? "")
            .ToDictionary(g => g.Key, g => g.Select(r => r.ErrorMessage!).ToArray());
    }
}
