using System.ComponentModel.DataAnnotations;
using BuiltInValidation.Data;
using BuiltInValidation.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Every validation error (400) goes through IProblemDetailsService.
// Customize it once and all error responses share the same shape.
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
        ctx.ProblemDetails.Extensions["docs"] = "https://api.example.com/errors";
    });

// NEW in .NET 10: built-in validation for Minimal APIs.
builder.Services.AddValidation();

builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

var products = app.MapGroup("/products");

// 1) Query string + header validation with attributes.
products.MapGet("/", (
        [Range(1, 100)] int pageSize,
        [Range(1, int.MaxValue)] int page,
        [FromHeader(Name = "X-Tenant-Id"), Required] string tenantId,
        IProductRepository repo) =>
    TypedResults.Ok(repo.GetPage(tenantId, page, pageSize)));

// 2) Body validation with attributes on a record (CreateProduct).
products.MapPost("/", (
        CreateProduct product,
        [FromHeader(Name = "X-Tenant-Id"), Required] string tenantId,
        IProductRepository repo) =>
{
    var created = repo.Add(tenantId, product);
    return TypedResults.Created($"/products/{created.Id}", created);
});

// 3) Alternative: no attributes at all. UpdateProduct implements IValidatableObject.
products.MapPut("/{id:int}", Results<NoContent, NotFound> (
        int id,
        UpdateProduct product,
        IProductRepository repo) =>
    repo.Update(id, product) ? TypedResults.NoContent() : TypedResults.NotFound());

// 4) Custom ValidationAttribute ([FutureDate]) on a promotion.
app.MapPost("/promotions", (CreatePromotion promotion) =>
    TypedResults.Created($"/promotions/{Guid.NewGuid()}", promotion));

// 5) Cross-field rule (To must follow From) with IValidatableObject.
app.MapPost("/reports/sales", (DateRange range, IProductRepository repo) =>
    TypedResults.Ok(new { range.From, range.To, Total = repo.SalesTotal(range.From, range.To) }));

// 6) Opt out: a supplier webhook must accept whatever the supplier sends
//    and decide itself what to do with it.
app.MapPost("/webhooks/supplier", (SupplierStockUpdate payload, ILogger<Program> log) =>
    {
        log.LogInformation("Supplier update for SKU {Sku}: {Quantity}", payload.Sku, payload.Quantity);
        return TypedResults.Accepted((string?)null);
    })
   .DisableValidation();

app.Run();
