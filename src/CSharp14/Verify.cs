using System.Linq.Expressions;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CSharp14;

// dotnet run -- --verify
// Runs every example from the C# 14 lesson against an in-memory SQLite database,
// calls the Minimal API endpoints with a real JWT, and writes results + SQL to verify.log.
public static class Verify
{
    public static async Task RunAsync(WebApplicationBuilder builder, SecurityKey key)
    {
        var log = new StringBuilder();
        var failures = 0;
        void Line(string s) { log.AppendLine(s); Console.WriteLine(s); }
        void Check(string what, bool ok, string detail = "")
        {
            if (!ok) failures++;
            Line($"  [{(ok ? "OK" : "FAIL")}] {what}{(detail.Length > 0 ? "  ->  " + detail : "")}");
        }
        void Title(string t) => Line($"\n==================== {t}");

        var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        var sql = new List<string>();
        builder.Services.AddDbContext<AppDbContext>(o => o
            .UseSqlite(conn)
            .LogTo(s => sql.Add(s), [RelationalEventId.CommandExecuted]));
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapProductEndpoints();

        // ---------------------------------------------------------------- field
        Title("field keyword (Product)");
        var lamp = new Product { Name = "  Desk Lamp  ", Sku = " lmp-0001 ", Price = 120m, Stock = 5, TenantId = "acme" };
        Check("Name is trimmed by the setter", lamp.Name == "Desk Lamp", $"'{lamp.Name}'");
        Check("Sku is trimmed and upper-cased", lamp.Sku == "LMP-0001", lamp.Sku);
        try { lamp.Name = "   "; Check("Blank name rejected", false); }
        catch (ArgumentException ex) { Check("Blank name rejected", true, ex.Message); }
        try { lamp.Price = -1; Check("Negative price rejected", false); }
        catch (ArgumentOutOfRangeException ex) { Check("Negative price rejected", true, ex.ParamName ?? ""); }
        lamp.Rename("  Desk Lamp Pro ");
        Check("Rename goes through the setter (Trim runs)", lamp.Name == "Desk Lamp Pro", $"'{lamp.Name}'");

        // ---------------------------------------------------------------- extension members on Product
        Title("Extension members on Product (extension block)");
        Check("IsInStock is a property", lamp.IsInStock);
        Check("PriceWithVat = Price * 1.18", lamp.PriceWithVat == 141.6m, lamp.PriceWithVat.ToString());
        Check("Classic this-method still works next to the block", lamp.IsInStockOld());
        var csvProduct = Product.FromCsvLine(" Office Chair ,chr-0002,349.90,0,acme");
        Check("Static extension Product.FromCsvLine", csvProduct.Name == "Office Chair" && csvProduct.Sku == "CHR-0002" && csvProduct.Price == 349.90m,
            $"{csvProduct.Name} / {csvProduct.Sku} / {csvProduct.Price}");
        try { Product.FromCsvLine("Desk,dsk-1,abc,1,acme"); Check("Bad price in CSV rejected", false); }
        catch (FormatException ex) { Check("Bad price in CSV rejected (TryParse lambda with out, no types)", true, ex.Message); }
        var discounted = new Product { Name = "Mouse", Sku = "mse-9", Price = 200m, TenantId = "acme" };
        discounted.ApplyDiscount(10);
        Check("ApplyDiscount(10) is an extension method", discounted.Price == 180m, discounted.Price.ToString());

        // ---------------------------------------------------------------- claims
        Title("Extension properties on ClaimsPrincipal");
        var user = Principal("alice", "acme", admin: true);
        Check("UserId / TenantId / IsAdmin", user.UserId == "alice" && user.TenantId == "acme" && user.IsAdmin,
            $"{user.UserId}, {user.TenantId}, admin={user.IsAdmin}");
        try { _ = new ClaimsPrincipal(new ClaimsIdentity()).TenantId; Check("Missing tenant claim throws", false); }
        catch (InvalidOperationException ex) { Check("Missing tenant claim throws", true, ex.Message); }

        // ---------------------------------------------------------------- EF Core queries
        Title("Extension members on IQueryable<Product> (EF Core + SQLite)");
        int lampId, chairId;
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
            db.Products.AddRange(
                new Product { Name = "Desk Lamp", Sku = "lmp-0001", Price = 120m, Stock = 5, TenantId = "acme",
                              Promotion = new Promotion { Percent = 10 } },
                new Product { Name = "Office Chair", Sku = "chr-0002", Price = 349.90m, Stock = 0, TenantId = "acme" },
                new Product { Name = "Standing Desk", Sku = "dsk-0003", Price = 1890m, Stock = 3, TenantId = "other" });
            await db.SaveChangesAsync();
            lampId = db.Products.Single(p => p.Sku == "LMP-0001").Id;
            chairId = db.Products.Single(p => p.Sku == "CHR-0002").Id;
            sql.Clear();

            var list = await db.Products.ForTenant("acme").InStock.ToListAsync();
            Check("ForTenant(\"acme\").InStock", list.Count == 1 && list[0].Name == "Desk Lamp",
                string.Join(", ", list.Select(p => p.Name)));
            Line("  SQL:");
            foreach (var s in sql) Line("    " + string.Join("\n    ", s.Split('\n').Skip(1).Select(l => l.Trim())));
        }
        Check("Static extension DateOnly.TodayUtc", DateOnly.TodayUtc == DateOnly.FromDateTime(DateTime.UtcNow), DateOnly.TodayUtc.ToString("yyyy-MM-dd"));

        // ---------------------------------------------------------------- ?.=
        Title("Null-conditional assignment");
        var pricing = new PricingService();
        var withPromo = new Product { Name = "Lamp", Sku = "lmp-1", Price = 100, TenantId = "acme", Promotion = new Promotion() };
        var noPromo = new Product { Name = "Chair", Sku = "chr-1", Price = 100, TenantId = "acme" };
        withPromo.Promotion?.EndsAt = DateTimeOffset.UtcNow;
        noPromo.Promotion?.EndsAt = DateTimeOffset.UtcNow;   // nothing happens, no exception
        Check("Assigned when Promotion exists", withPromo.Promotion!.EndsAt is not null);
        Check("Skipped when Promotion is null", noPromo.Promotion is null);
        withPromo.Promotion?.Percent = pricing.GetBestPercent(withPromo.Sku);
        noPromo.Promotion?.Percent = pricing.GetBestPercent(noPromo.Sku);
        Check("Right side runs only when the target isn't null", pricing.Calls == 1, $"GetBestPercent calls: {pricing.Calls}");
        Cart? cart = new();
        Cart? noCart = null;
        cart?.Total += withPromo.Price;
        noCart?.Total += withPromo.Price;
        Check("Compound assignment ?.+=", cart?.Total == 100m, $"cart total {cart?.Total}");
        // withPromo.Promotion?.Uses++;   // does not compile: ++ and -- are not allowed

        // ---------------------------------------------------------------- smaller features
        Title("Lambda modifiers and nameof");
        TryParse<int> parse = (text, out result) => int.TryParse(text, out result);
        Check("(text, out result) lambda without types", parse("42", out var n) && n == 42, $"parsed {n}");
        Check("nameof(Repository<>) == \"Repository\"", nameof(Repository<>) == "Repository" && Repository<Product>.Describe() == "Repository", nameof(Repository<>));
        Check("nameof(Dictionary<,>) == \"Dictionary\"", nameof(Dictionary<,>) == "Dictionary");

        Title("Partial constructor and partial event");
        var watcher = new PriceWatcher(150m);
        var dropped = new List<string>();
        watcher.PriceDropped += p => dropped.Add(p.Name);
        watcher.Check(lamp);                 // 120 < 150 -> raised
        watcher.Check(csvProduct);           // 349.90 -> not raised
        Check("Partial ctor + partial event work", dropped.SequenceEqual(["Desk Lamp Pro"]), string.Join(", ", dropped));

        // ---------------------------------------------------------------- Minimal API with a real JWT
        Title("Minimal API endpoints (JWT bearer)");
        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        using var http = new HttpClient { BaseAddress = new Uri(address) };

        var anon = await http.GetAsync("/me");
        Check("GET /me without a token -> 401", (int)anon.StatusCode == 401, ((int)anon.StatusCode).ToString());

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(key, "alice", "acme", admin: true));
        var me = await http.GetStringAsync("/me");
        Check("GET /me", me.Contains("\"tenantId\":\"acme\"") && me.Contains("\"isAdmin\":true"), me);

        // A client-sent tenant header is ignored: the tenant comes from the signed token
        var req = new HttpRequestMessage(HttpMethod.Get, "/products");
        req.Headers.Add("X-Tenant", "other");
        var products = await (await http.SendAsync(req)).Content.ReadAsStringAsync();
        Check("GET /products -> only acme, only in stock (X-Tenant header ignored)",
            products.Contains("Desk Lamp") && !products.Contains("Standing Desk") && !products.Contains("Office Chair"), products);

        var missing = await http.PostAsync("/products/999/end-promotion", null);
        Check("POST /products/999/end-promotion -> 404 (explicit if)", (int)missing.StatusCode == 404, ((int)missing.StatusCode).ToString());
        var ended = await http.PostAsync($"/products/{lampId}/end-promotion", null);
        var endedBody = await ended.Content.ReadAsStringAsync();
        Check("POST end-promotion on the lamp -> 200, EndsAt set (?.=)", ended.IsSuccessStatusCode && endedBody.Contains("\"endsAt\":\"20"), endedBody);
        var noPromoProduct = await http.PostAsync($"/products/{chairId}/end-promotion", null);
        Check("POST end-promotion on the chair (no promotion) -> 200, nothing assigned", noPromoProduct.IsSuccessStatusCode,
            await noPromoProduct.Content.ReadAsStringAsync());
        await app.StopAsync();

        Title(failures == 0 ? "ALL CHECKS PASSED" : $"{failures} CHECK(S) FAILED");
        var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "verify.log");
        if (!Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(path)))) path = "verify.log";
        await File.WriteAllTextAsync(Path.GetFullPath(path), log.ToString());
        Environment.ExitCode = failures == 0 ? 0 : 1;
    }

    static ClaimsPrincipal Principal(string id, string tenant, bool admin) =>
        new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, id),
            new Claim(AppClaims.Tenant, tenant),
            .. admin ? [new Claim(ClaimTypes.Role, Roles.Admin)] : Array.Empty<Claim>()
        ], authenticationType: "test"));

    static string Token(SecurityKey key, string id, string tenant, bool admin)
    {
        var claims = new Dictionary<string, object>
        {
            [ClaimTypes.NameIdentifier] = id,
            [AppClaims.Tenant] = tenant
        };
        if (admin) claims[ClaimTypes.Role] = Roles.Admin;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Claims = claims,
            Expires = DateTime.UtcNow.AddMinutes(10),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
    }
}
