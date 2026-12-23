using System.ComponentModel.DataAnnotations;

namespace BuiltInValidation.Models;

// The attributes are still here, but the webhook endpoint calls .DisableValidation().
public record SupplierStockUpdate([Required] string Sku, [Range(0, 100_000)] int Quantity);
