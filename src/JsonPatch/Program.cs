using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.EntityFrameworkCore;
using JsonPatchDemo;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDb>(o => o.UseSqlite("Data Source=jsonpatch.db"));
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("admin", policy => policy.RequireRole("admin"));
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDb>().Database.EnsureCreated();

app.UseAuthentication();
app.UseAuthorization();

var products = app.MapGroup("/products");

products.MapGet("/{id:int}", async Task<Results<Ok<Product>, NotFound>> (int id, AppDb db) =>
    await db.Products.FindAsync(id) is { } p ? TypedResults.Ok(p) : TypedResults.NotFound());

products.MapPatch("/{id:int}", async Task<Results<Ok<Product>, NotFound, ValidationProblem>> (
        int id, JsonPatchDocument<ProductPatch> patch, AppDb db) =>
{
    // Exercise: limit the size of a patch and refuse copy/move (memory amplification)
    if (patch.Operations.Count > 10)
        return Problem("A patch may contain at most 10 operations.");
    if (patch.Operations.Any(o => o.op is "copy" or "move"))
        return Problem("copy and move are not allowed.");

    if (await db.Products.FindAsync(id) is not { } product) return TypedResults.NotFound();
    var model = ProductPatch.From(product);

    var errors = new List<string>();
    patch.ApplyTo(model, error => errors.Add(error.ErrorMessage));   // e.g. a failed "test"
    if (errors.Count > 0) return Problem([.. errors]);

    var invalid = model.Validate();
    if (invalid.Count > 0) return TypedResults.ValidationProblem(invalid);

    model.CopyTo(product);
    await db.SaveChangesAsync();
    return TypedResults.Ok(product);
})
.Accepts<JsonPatchDocument<ProductPatch>>("application/json-patch+json")
.RequireAuthorization("admin");

app.Run();

static ValidationProblem Problem(params string[] messages) =>
    TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["patch"] = messages });
