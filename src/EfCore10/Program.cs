using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using EfCore10Demo;

var builder = WebApplication.CreateBuilder(args);

// JWT: create a token with  dotnet user-jwts create --claim tenant_id=acme --role Admin
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", p => p.RequireRole("Admin"));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, JwtTenantContext>();

if (args.Contains("--verify"))
{
    // Checks every claim made in the lesson and writes results + SQL to verify.log
    await Verify.RunAsync(builder);
    return;
}

if (args.Contains("--in-memory"))
{
    // A throw-away database, e.g. for the File-based Apps lesson scripts (scripts/run-verify.cmd)
    var memory = new SqliteConnection("Data Source=:memory:");
    memory.Open();
    builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(memory));
}
else
{
    builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=products.db"));
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    db.Seed();
}

var api = app.MapGroup("").RequireAuthorization();

// LeftJoin: products with an optional supplier. Both filters (SoftDelete, Tenant) apply.
api.MapGet("/products", async (AppDbContext db) => await db.Products
    .LeftJoin(db.Suppliers,
        p => p.SupplierId,
        s => (int?)s.Id,
        (p, s) => new { p.Id, p.Name, p.Quantity, Supplier = s == null ? "[none]" : s.Name })
    .ToListAsync());

// Add a product (used by scripts/seed.cs). The tenant comes from the token, never from the body.
api.MapPost("/products", async (CreateProduct input, AppDbContext db, ITenantContext tenant) =>
{
    var product = new Product
    {
        TenantId = tenant.Id,
        Name = input.Name,
        Quantity = input.Quantity,
        Price = input.Price,
        UpdatedAt = DateTime.UtcNow
    };
    db.Products.Add(product);
    await db.SaveChangesAsync();
    return TypedResults.Created($"/products/{product.Id}", new { product.Id, product.Name, product.Quantity });
});

// Soft delete
api.MapDelete("/products/{id:int}", async (int id, AppDbContext db) =>
{
    var rows = await db.Products.Where(p => p.Id == id)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsDeleted, true));
    return rows == 0 ? Results.NotFound() : Results.NoContent();
});

// Admin recycle bin: ignore ONLY the soft-delete filter. The tenant filter still applies.
app.MapGet("/admin/products/deleted", async (AppDbContext db) => await db.Products
        .IgnoreQueryFilters([Filters.SoftDelete])
        .Where(p => p.IsDeleted)
        .Select(p => new { p.Id, p.Name, p.TenantId })
        .ToListAsync())
   .RequireAuthorization("Admin");

// Bonus: restore a deleted product (still only within the current tenant)
app.MapPost("/admin/products/{id:int}/restore", async (int id, AppDbContext db) =>
{
    var rows = await db.Products
        .IgnoreQueryFilters([Filters.SoftDelete])
        .Where(p => p.Id == id && p.IsDeleted)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsDeleted, false));
    return rows == 0 ? Results.NotFound() : Results.NoContent();
}).RequireAuthorization("Admin");

// The old way, for comparison: IgnoreQueryFilters() drops the tenant filter too (data leak!)
app.MapGet("/admin/products/deleted-unsafe", async (AppDbContext db) => await db.Products
        .IgnoreQueryFilters()
        .Where(p => p.IsDeleted)
        .Select(p => new { p.Id, p.Name, p.TenantId })
        .ToListAsync())
   .RequireAuthorization("Admin");

// ExecuteUpdateAsync with a normal lambda: conditional setters, still one UPDATE
app.MapPost("/suppliers/{supplierId:int}/price-increase", async (
        int supplierId, bool resetStock, AppDbContext db) =>
{
    var rows = await db.Products
        .Where(p => p.SupplierId == supplierId)
        .ExecuteUpdateAsync(s =>
        {
            s.SetProperty(p => p.Price, p => p.Price * 1.05);
            if (resetStock)
                s.SetProperty(p => p.Quantity, 0);
        });
    return Results.Ok(new { Updated = rows });
}).RequireAuthorization("Admin");

// Complex types stored as JSON
api.MapGet("/customers", async (AppDbContext db) => await db.Customers.ToListAsync());

app.Run();
