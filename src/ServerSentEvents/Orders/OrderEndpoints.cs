using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ServerSentEvents.Orders;

public record UpdateOrderStatus([Required] string UserId, [Required] string Status);

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        // Each user sees only their own orders: the user id comes from the JWT, never from the URL.
        app.MapGet("/orders/stream", (ClaimsPrincipal user, OrderFeed feed, CancellationToken ct) =>
            {
                var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? user.FindFirstValue("sub")
                             ?? throw new InvalidOperationException("The token has no user id claim.");

                return TypedResults.ServerSentEvents(feed.Subscribe(userId, ct));
            })
            .RequireAuthorization();

        // Back office changes an order's status (in a real app: after the DB update).
        app.MapPut("/orders/{id:int}/status", (int id, UpdateOrderStatus body, OrderFeed feed) =>
            {
                feed.Publish(body.UserId, new OrderStatusChanged(id, body.Status, DateTimeOffset.UtcNow));
                return TypedResults.NoContent();
            })
            .RequireAuthorization("admin");

        return app;
    }
}
