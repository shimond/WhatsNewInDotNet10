using System.Runtime.CompilerServices;

namespace ServerSentEvents.Prices;

public record PriceUpdate(string Symbol, decimal Price);

// The basics: a plain IAsyncEnumerable<T> plus one eventType for the whole stream.
public static class PriceEndpoints
{
    public static IEndpointRouteBuilder MapPriceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/prices", (CancellationToken ct) =>
            TypedResults.ServerSentEvents(GetPrices(ct), eventType: "price"));

        return app;
    }

    private static async IAsyncEnumerable<PriceUpdate> GetPrices(
        [EnumeratorCancellation] CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            yield return new PriceUpdate("MSFT", Random.Shared.Next(400, 450));
            await Task.Delay(1000, ct);
        }
    }
}
