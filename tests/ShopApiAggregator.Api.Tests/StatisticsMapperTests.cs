using ShopApiAggregator.Api.Statistics;
using ShopApiAggregator.Api.Statistics.Dto;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Api.Tests;

public class StatisticsMapperTests
{
    [Test]
    public async Task ToResponse_LongFractions_RoundsToOneDecimal()
    {
        IReadOnlyList<ApiStatistics> statistics =
        [
            new("Shop")
            {
                Buckets =
                [
                    new BucketStatistics(PerformanceBucket.Fast, 2, TimeSpan.FromMilliseconds(20.42)),
                    new BucketStatistics(PerformanceBucket.Slow, 1, TimeSpan.FromMilliseconds(100.26))
                ]
            }
        ];

        var response = statistics.ToResponse().Single();

        await Assert.That(response.AverageResponseTimeMs).IsEqualTo(40.2);
        await Assert.That(response.Buckets).IsEquivalentTo(
        [
            new BucketResponse(PerformanceBucket.Fast, 2, 10.2),
            new BucketResponse(PerformanceBucket.Slow, 1, 100.3)
        ]);
    }
}
