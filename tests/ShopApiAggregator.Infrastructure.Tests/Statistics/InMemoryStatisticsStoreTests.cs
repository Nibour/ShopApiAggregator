using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests.Statistics;

public class InMemoryStatisticsStoreTests
{
    private readonly InMemoryStatisticsStore store = new();

    [Test]
    public async Task GetAllAsync_NothingSaved_ReturnsEmptyList()
    {
        await Assert.That(await store.GetAllAsync(CancellationToken.None)).IsEmpty();
    }

    [Test]
    public async Task UpdateAsync_TwoApis_KeepsThemApart()
    {
        await AddRequestAsync("First", failed: false);
        await AddRequestAsync("Second", failed: true);
        await AddRequestAsync("Second", failed: true);

        var statistics = await store.GetAllAsync(CancellationToken.None);

        await Assert.That(statistics.Select(api => (api.Name, api.TotalRequests, api.FailedRequests)))
            .IsEquivalentTo([("First", 1L, 0L), ("Second", 2L, 2L)]);
    }

    [Test]
    public async Task UpdateAsync_ManyThreads_LosesNothing()
    {
        const int Writers = 8;
        const int RequestsPerWriter = 10_000;

        await Task.WhenAll(Enumerable.Range(0, Writers).Select(_ => Task.Run(async () =>
        {
            for (var request = 0; request < RequestsPerWriter; request++)
            {
                await AddRequestAsync("Shop", failed: request % 2 == 0);
            }
        })));

        var shop = (await store.GetAllAsync(CancellationToken.None)).Single();
        await Assert.That(shop.TotalRequests).IsEqualTo(Writers * RequestsPerWriter);
        await Assert.That(shop.FailedRequests).IsEqualTo(Writers * RequestsPerWriter / 2);
    }

    private Task AddRequestAsync(string api, bool failed)
    {
        var request = new ApiRequest(DateTimeOffset.UnixEpoch, TimeSpan.FromMilliseconds(50), failed);

        return store.UpdateAsync(
            api,
            current => current.Add(request, new BucketLimits(100, 200), window: TimeSpan.FromMinutes(5)),
            CancellationToken.None);
    }
}
