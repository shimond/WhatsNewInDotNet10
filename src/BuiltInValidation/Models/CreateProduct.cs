using System.ComponentModel.DataAnnotations;

namespace BuiltInValidation.Models;

// Option 1: rules as DataAnnotations attributes on the record.
public record CreateProduct(
    [Required, StringLength(100)] string Name,
    [Range(0, 100_000)] int Quantity,
    [Range(typeof(decimal), "0.01", "100000")] decimal Price,
    [RegularExpression("^[A-Z]{3}-[0-9]{4}$", ErrorMessage = "SKU must look like ABC-1234")] string Sku,
    [EmailAddress] string? SupplierEmail);
