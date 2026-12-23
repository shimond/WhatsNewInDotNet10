using System.Security.Claims;
using System.Text;
using CSharp14;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
    builder.Configuration["Jwt:Key"] ?? "dev-only-key-change-me-0123456789abcdef"));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new()
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        IssuerSigningKey = key
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<PricingService>();

if (args.Contains("--verify"))
{
    // Runs every example from the lesson and writes the results + SQL to verify.log
    await Verify.RunAsync(builder, key);
    return;
}

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=products.db"));
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

app.UseAuthentication();
app.UseAuthorization();
app.MapProductEndpoints();
app.Run();

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        // Extension properties on ClaimsPrincipal
        app.MapGet("/me", (ClaimsPrincipal user) =>
            TypedResults.Ok(new { user.UserId, user.TenantId, user.IsAdmin }))
           .RequireAuthorization();

        // Extension members on IQueryable<Product>
        app.MapGet("/products", async (AppDbContext db, ClaimsPrincipal user) =>
            TypedResults.Ok(await db.Products
                .ForTenant(user.TenantId).InStock.ToListAsync()))
           .RequireAuthorization();

        // ?.= for the optional Promotion; an explicit if where null is an error (404)
        app.MapPost("/products/{id:int}/end-promotion",
            async Task<Results<Ok<Product>, NotFound>> (int id, AppDbContext db, ClaimsPrincipal user) =>
        {
            var product = await db.Products.Include(p => p.Promotion)
                .ForTenant(user.TenantId)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (product is null)
                return TypedResults.NotFound();

            product.Promotion?.EndsAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return TypedResults.Ok(product);
        }).RequireAuthorization();
    }
}
