using System.ComponentModel.DataAnnotations;

namespace BuiltInValidation.Models;

// Option 2 (alternative): no attributes. All rules are plain C# in Validate().
// AddValidation() still runs this automatically and returns the same 400.
// Trade-offs: rules live inside the DTO, no async, no injected services.
public record UpdateProduct(string Name, int Quantity, decimal Price) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new("Name is required", [nameof(Name)]);
        else if (Name.Length > 100)
            yield return new("Name must be 100 characters or fewer", [nameof(Name)]);

        if (Quantity is < 0 or > 100_000)
            yield return new("Quantity must be between 0 and 100,000", [nameof(Quantity)]);

        if (Price <= 0)
            yield return new("Price must be greater than 0", [nameof(Price)]);
    }
}
