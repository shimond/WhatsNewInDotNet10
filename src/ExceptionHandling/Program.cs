using System.Collections.Concurrent;
using System.Diagnostics;
using ExceptionHandlingDemo;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Instance = $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
        ctx.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;
    });
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var stock = new ConcurrentDictionary<int, int> { [1] = 25, [2] = 3 };

var app = builder.Build();

app.UseExceptionHandler();
// To log every exception again, as in .NET 9:
// app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = _ => false });
app.UseStatusCodePages();

app.MapGet("/products/{id:int}/stock", (int id) =>
    stock.TryGetValue(id, out var qty)
        ? TypedResults.Ok(new { ProductId = id, Quantity = qty })
        : throw new ProductNotFoundException(id));

app.MapPost("/orders", (CreateOrder order) =>
{
    if (!stock.TryGetValue(order.ProductId, out var available))
        throw new ProductNotFoundException(order.ProductId);
    if (available < order.Quantity)
        throw new OutOfStockException(order.ProductId, order.Quantity, available);

    stock[order.ProductId] = available - order.Quantity;
    return TypedResults.Created($"/orders/{Guid.NewGuid()}", order);
});

// Not a domain exception: the default handler turns it into a ProblemDetails 500
app.MapGet("/boom", () => { throw new InvalidOperationException("Something unexpected"); });

app.Run();

public record CreateOrder(int ProductId, int Quantity);
