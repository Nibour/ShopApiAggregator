using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using NSubstitute;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests.Statistics;

public class AnomalyServiceTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    private readonly TestClock clock = new();
    private readonly FakeLogger<AnomalyService> logger = new();
    private readonly SemaphoreSlim checks = new(0);

    [Test]
    public async Task ExecuteAsync_CheckFails_KeepsRunning()
    {
        var failure = new InvalidOperationException("Broken");
        var store = Substitute.For<IStatisticsStore>();
        store.GetAllAsync(Arg.Any<CancellationToken>()).Returns(_ => EndCheck(failure), _ => EndCheck());
        using var service = CreateService(store);

        await service.StartAsync(CancellationToken.None);
        var firstWait = await clock.WaitForTimerAsync();
        clock.Advance(Interval);
        await WaitForCheckAsync();
        clock.Advance(Interval);
        await WaitForCheckAsync();
        await service.StopAsync(CancellationToken.None);

        await Assert.That(firstWait).IsEqualTo(Interval);
        var log = logger.Collector.GetSnapshot().Single();
        await Assert.That(log.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(log.Exception).IsSameReferenceAs(failure);
    }

    [Test]
    public async Task StopAsync_BetweenChecks_EndsQuietly()
    {
        using var service = CreateService(Substitute.For<IStatisticsStore>());
        await service.StartAsync(CancellationToken.None);
        await clock.WaitForTimerAsync();

        await service.StopAsync(CancellationToken.None).WaitAsync(TestGuard.Limit);

        await Assert.That(service.ExecuteTask?.IsCompleted).IsTrue();
        await Assert.That(logger.Collector.Count).IsEqualTo(0);
    }

    private AnomalyService CreateService(IStatisticsStore store)
    {
        var settings = Options.Create(new AnomalySettings { Interval = Interval });
        var monitor = new AnomalyMonitor(store, settings, clock, new FakeLogger<AnomalyMonitor>());

        return new AnomalyService(monitor, settings, clock, logger);
    }

    private IReadOnlyList<ApiStatistics> EndCheck(Exception? failure = null)
    {
        checks.Release();

        return failure is null ? [] : throw failure;
    }

    private async Task WaitForCheckAsync() =>
        await Assert.That(await checks.WaitAsync(TestGuard.Limit)).IsTrue();
}
