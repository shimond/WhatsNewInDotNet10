namespace EfCore10Demo;

public class Supplier
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

public class Product
{
    public int Id { get; set; }
    public required string TenantId { get; set; }
    public required string Name { get; set; }
    public int Quantity { get; set; }
    public double Price { get; set; }          // SQLite has no decimal: use decimal on SQL Server / PostgreSQL
    public int? SupplierId { get; set; }       // optional supplier -> LeftJoin
    public bool IsDeleted { get; set; }        // soft delete -> named query filter
    public DateTime UpdatedAt { get; set; }
}

// Body of POST /products. No TenantId here: the API takes it from the JWT.
public record CreateProduct(string Name, int Quantity, double Price);

public class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required Address ShippingAddress { get; set; }   // complex type -> JSON column
    public Address? BillingAddress { get; set; }            // optional complex type (EF Core 10)
}

public record Address
{
    public required string Street { get; init; }
    public required string City { get; init; }
    public required string Zip { get; init; }
}
