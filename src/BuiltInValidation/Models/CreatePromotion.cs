using System.ComponentModel.DataAnnotations;
using BuiltInValidation.Validation;

namespace BuiltInValidation.Models;

public record CreatePromotion(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 90)] int DiscountPercent,
    [FutureDate] DateTimeOffset StartsAt);
