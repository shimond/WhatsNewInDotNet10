namespace CSharp14;

public static class ProductQueries
{
    // Extension members on IQueryable<Product>: EF Core still translates them,
    // because they only compose Where calls.
    extension(IQueryable<Product> products)
    {
        public IQueryable<Product> InStock =>
            products.Where(p => p.Stock > 0);
        public IQueryable<Product> ForTenant(string tenantId) =>
            products.Where(p => p.TenantId == tenantId);
    }

    // A block with only a type adds static members to that type.
    extension(DateOnly)
    {
        public static DateOnly TodayUtc =>
            DateOnly.FromDateTime(DateTime.UtcNow);
    }
}
