using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Limits how many requests we send to each source in a minute.</summary>
/// <param name="settings">Contains the limit.</param>
/// <param name="time">The clock.</param>
/// <remarks>The minute always ends now, so a burst can't be repeated right after a full clock minute.</remarks>
public sealed class RequestLimiter(IOptions<HttpSettings> settings, TimeProvider time)
{
    /// <summary>The period the limit applies to.</summary>
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(1);

    /// <summary>When the requests of the last minute were sent, oldest first, for each source.</summary>
    private readonly ConcurrentDictionary<string, Queue<long>> _sentBySource = new();

    /// <summary>Asks to send one request, and counts it if that is allowed.</summary>
    /// <param name="source">The name of the source.</param>
    /// <returns><see langword="true"/> if the request may be sent.</returns>
    public bool TryTake(string source)
    {
        var sent = _sentBySource.GetOrAdd(source, _ => new Queue<long>());

        lock (sent)
        {
            RemoveOld(sent);

            if (sent.Count >= settings.Value.RequestsPerMinute)
            {
                return false;
            }

            sent.Enqueue(time.GetTimestamp());

            return true;
        }
    }

    /// <summary>Removes the requests that no longer count.</summary>
    /// <param name="sent">When the requests were sent, oldest first.</param>
    private void RemoveOld(Queue<long> sent)
    {
        while (sent.TryPeek(out var oldest) && time.GetElapsedTime(oldest) >= Period)
        {
            sent.Dequeue();
        }
    }
}
