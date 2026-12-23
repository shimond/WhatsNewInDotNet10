using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EfCore10Demo;

// dotnet run -- --verify
// Runs every scenario from the lesson against an in-memory SQLite database
// and writes the results and the SQL that EF Core sent to verify.log.
public static class Verify
{
    public static async Task RunAsync(WebApplicationBuilder builder)
    {
        var log = new StringBuilder();
        var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        builder.Services.AddDbContext<AppDbContext>(o => o
            .UseSqlite(conn)
            .EnableSensitiveDataLogging()
            .LogTo(s => log.AppendLine(s), [RelationalEventId.CommandExecuted]));
        var app = builder.Build();
        var accessor = app.Services.GetRequiredService<IHttpContextAccessor>();

        void As(string? tenant) => accessor.HttpContext = tenant is null ? null :
            new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("tenant_id", tenant)], "test"))
            };

        async Task Run(string title, string? tenant, Func<AppDbContext, Task<object?>> body)
        {
            log.AppendLine($"\n==================== {title}  (tenant: {tenant ?? "none, like a background service"})");
            As(tenant);
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            try
            {
                var result = await body(db);
                log.AppendLine("RESULT: " + JsonSerializer.Serialize(result));
            }
            catch (Exception ex)
            {
                log.AppendLine($"EXCEPTION: {ex.GetType().Name}: {ex.Message}");
            }
        }

        await Run("0. Create the database and seed", "acme", async db =>
        {
            log.AppendLine(db.Database.GenerateCreateScript());
            db.Database.EnsureCreated();
            db.Seed();
            db.Customers.Add(new Customer
            {
                Name = "Yossi Cohen",
                ShippingAddress = new Address { Street = "Jaffa 5", City = "Jerusalem", Zip = "9100000" },
                BillingAddress = new Address { Street = "PO Box 7", City = "Jerusalem", Zip = "9100001" }
            });
            await db.SaveChangesAsync();
            return "seeded";
        });

        await Run("1. LeftJoin (EF Core 10)", "acme", async db => await db.Products
            .LeftJoin(db.Suppliers, p => p.SupplierId, s => (int?)s.Id,
                (p, s) => new { p.Name, Supplier = s == null ? "[none]" : s.Name })
            .ToListAsync());

        await Run("2. Before EF Core 10: GroupJoin + SelectMany + DefaultIfEmpty", "acme", async db => await db.Products
            .GroupJoin(db.Suppliers, p => p.SupplierId, s => (int?)s.Id, (p, suppliers) => new { p, suppliers })
            .SelectMany(x => x.suppliers.DefaultIfEmpty(),
                (x, s) => new { x.p.Name, Supplier = s == null ? "[none]" : s.Name })
            .ToListAsync());

        await Run("3. RightJoin", "acme", async db => await db.Products
            .RightJoin(db.Suppliers, p => p.SupplierId, s => (int?)s.Id,
                (p, s) => new { Product = p.Name ?? "[none]", Supplier = s.Name })
            .ToListAsync());

        await Run("4. Same process, second tenant: is tenant.Id read per DbContext?", "globex", async db => await db.Products
            .Select(p => new { p.Name, p.TenantId }).ToListAsync());

        await Run("5. Recycle bin: IgnoreQueryFilters([Filters.SoftDelete])", "acme", async db => await db.Products
            .IgnoreQueryFilters([Filters.SoftDelete])
            .Where(p => p.IsDeleted)
            .Select(p => new { p.Name, p.TenantId }).ToListAsync());

        await Run("6. The trap: IgnoreQueryFilters() with no names", "acme", async db => await db.Products
            .IgnoreQueryFilters()
            .Where(p => p.IsDeleted || p.TenantId != "acme")
            .Select(p => new { p.Name, p.TenantId }).ToListAsync());

        await Run("7. ExecuteUpdate with a normal lambda (do the filters go into the UPDATE?)", "acme", async db =>
        {
            var resetStock = true;
            return await db.Products
                .Where(p => p.SupplierId == 2)
                .ExecuteUpdateAsync(s =>
                {
                    s.SetProperty(p => p.Price, p => p.Price * 1.05);
                    if (resetStock)
                        s.SetProperty(p => p.Quantity, 0);
                });
        });

        await Run("8. Raw SQL: no query filters (rows affected includes other tenants)", "acme", async db =>
            await db.Database.ExecuteSqlAsync($"UPDATE Products SET Price = Price WHERE SupplierId = {2}"));

        await Run("9. Background service: no HttpContext, normal query", null, async db =>
            await db.Products.CountAsync());

        await Run("10. Background service: IgnoreQueryFilters([Filters.Tenant])", null, async db =>
            await db.Products.IgnoreQueryFilters([Filters.Tenant]).CountAsync());

        await Run("11. Parameterized collection: ids.Contains", "acme", async db =>
        {
            int[] ids = [1, 2, 3];
            return await db.Products.Where(p => ids.Contains(p.Id)).Select(p => p.Name).ToListAsync();
        });

        await Run("12. JSON complex type: query inside the JSON, optional BillingAddress", "acme", async db => await db.Customers
            .Where(c => c.ShippingAddress.City == "Tel Aviv" || c.BillingAddress != null)
            .ToListAsync());

        await Run("13. ExecuteUpdate on a property inside the JSON column", "acme", async db =>
            await db.Customers
                .Where(c => c.Name == "Dana Levi")
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.ShippingAddress.City, "Haifa")));

        await Run("14. Read back after the JSON update", "acme", async db => await db.Customers.ToListAsync());

        var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "verify.log");
        await File.WriteAllTextAsync(path, log.ToString());
        Console.WriteLine(log.ToString());
        Console.WriteLine($"Written to {Path.GetFullPath(path)}");
    }
}
