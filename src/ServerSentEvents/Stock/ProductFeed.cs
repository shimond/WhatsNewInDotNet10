using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace ServerSentEvents.Stock;

// Fans every published event out to all open streams: one Channel per connected client.
// Registered as a singleton. Works for ONE server instance; with several instances
// use Redis pub/sub (or SignalR with a backplane) so every server sees every event.
public sealed class ProductFeed
{
    private readonly ConcurrentDictionary<Guid, Channel<SseItem<StockEvent>>> _subs = new();

    public int SubscriberCount => _subs.Count;

    public void Publish(StockEvent e, string type)
    {
        foreach (var ch in _subs.Values)
            ch.Writer.TryWrite(new SseItem<StockEvent>(e, type));
    }

    public async IAsyncEnumerable<SseItem<StockEvent>> Subscribe(
        [EnumeratorCancellation] CancellationToken ct)
    {
        var id = Guid.NewGuid();

        // Bounded + DropOldest: a slow client can't make the server's memory grow.
        var ch = Channel.CreateBounded<SseItem<StockEvent>>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });

        _subs[id] = ch;
        try
        {
            await foreach (var e in ch.Reader.ReadAllAsync(ct))
                yield return e;
        }
        finally
        {
            _subs.TryRemove(id, out _);   // client disconnected
        }
    }
}
