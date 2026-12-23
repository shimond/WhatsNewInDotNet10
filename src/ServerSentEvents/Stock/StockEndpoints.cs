using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using ServerSentEvents.Data;

namespace ServerSentEvents.Stock;

public record UpdateStock([Range(0, 100_000)] int Quantity);

public static class StockEndpoints
{
    public static IEndpointRouteBuilder MapStockEndpoints(this IEndpointRouteBuilder app)
    {
        var products = app.MapGroup("/products");

        products.MapGet("/", (IProductRepository repo) => TypedResults.Ok(repo.GetAll()));

        // Admin updates stock -> every signed-in client gets "stockChanged".
        products.MapPut("/{id:int}/stock", async Task<Results<NoContent, NotFound>> (
                int id, UpdateStock body, IProductRepository repo, ProductFeed feed) =>
            {
                var product = await repo.UpdateStockAsync(id, body.Quantity);
                if (product is null) return TypedResults.NotFound();

                feed.Publish(new StockEvent(product.Id, product.Name, product.Quantity), "stockChanged");
                return TypedResults.NoContent();
            })
            .RequireAuthorization("admin");

        // Same stream, another event type.
        products.MapDelete("/{id:int}", async Task<Results<NoContent, NotFound>> (
                int id, IProductRepository repo, ProductFeed feed) =>
            {
                var product = await repo.DeleteAsync(id);
                if (product is null) return TypedResults.NotFound();

                feed.Publish(new StockEvent(product.Id, product.Name, 0), "productDeleted");
                return TypedResults.NoContent();
            })
            .RequireAuthorization("admin");

        // The stream itself: one line, signed-in users only.
        // Each SseItem carries its own event type (stockChanged / productDeleted).
        products.MapGet("/stream", (ProductFeed feed, CancellationToken ct) =>
                TypedResults.ServerSentEvents(feed.Subscribe(ct)))
            .RequireAuthorization();

        return app;
    }
}
