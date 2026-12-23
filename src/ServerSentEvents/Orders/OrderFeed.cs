using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace ServerSentEvents.Orders;

public record OrderStatusChanged(int OrderId, string Status, DateTimeOffset ChangedAt);

// Exercise solution: like ProductFeed, but each user only gets their own events.
public sealed class OrderFeed
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Channel<SseItem<OrderStatusChanged>>>> _byUser = new();

    public void Publish(string userId, OrderStatusChanged e)
    {
        if (!_byUser.TryGetValue(userId, out var subs))
            return;   // the user has no open stream right now

        foreach (var ch in subs.Values)
            ch.Writer.TryWrite(new SseItem<OrderStatusChanged>(e, "orderStatusChanged"));
    }

    public async IAsyncEnumerable<SseItem<OrderStatusChanged>> Subscribe(
        string userId, [EnumeratorCancellation] CancellationToken ct)
    {
        var subs = _byUser.GetOrAdd(userId, _ => new());
        var id = Guid.NewGuid();
        var ch = Channel.CreateBounded<SseItem<OrderStatusChanged>>(new BoundedChannelOptions(50)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });

        subs[id] = ch;
        try
        {
            await foreach (var e in ch.Reader.ReadAllAsync(ct))
                yield return e;
        }
        finally
        {
            subs.TryRemove(id, out _);
        }
    }
}
