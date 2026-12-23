using System.ComponentModel.DataAnnotations;

namespace BuiltInValidation.Validation;

// A custom attribute: reusable on any DateTimeOffset property or parameter.
public sealed class FutureDateAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        value is DateTimeOffset date && date <= DateTimeOffset.UtcNow
            ? new ValidationResult(ErrorMessage ?? $"{validationContext.DisplayName} must be in the future")
            : ValidationResult.Success;
}
