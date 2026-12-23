using System.ComponentModel.DataAnnotations;

namespace BuiltInValidation.Models;

// Cross-field rule: attributes validate one field at a time,
// IValidatableObject sees the whole object.
public record DateRange(DateOnly From, DateOnly To) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (To < From)
            yield return new("To must follow From", [nameof(To)]);

        if (To.DayNumber - From.DayNumber > 366)
            yield return new("A report can cover one year at most", [nameof(From), nameof(To)]);
    }
}
