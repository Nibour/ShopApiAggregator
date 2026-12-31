using NSubstitute;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Application.Tests.Statistics;

public class StatisticsReportTests
{
    [Test]
    public async Task GetAsync_SomeApisNeverCalled_ListsThemAllInOrder()
    {
        var recorded = new ApiStatistics("Second") { FailedRequests = 1 };
        var store = Substitute.For<IStatisticsStore>();
        store.GetAllAsync(Arg.Any<CancellationToken>()).Returns([recorded]);
        var rates = Substitute.For<IExchangeRateSource>();
        rates.Name.Returns("Rates");
        var report = new StatisticsReport(store, [CreateConnector("First"), CreateConnector("Second")], rates);

        var apis = await report.GetAsync(CancellationToken.None);

        await Assert.That(apis.Select(api => api.Name).SequenceEqual(["First", "Second", "Rates"])).IsTrue();
        await Assert.That(apis[0].TotalRequests).IsEqualTo(0);
        await Assert.That(apis[1]).IsSameReferenceAs(recorded);
    }

    private static IShopConnector CreateConnector(string shop)
    {
        var connector = Substitute.For<IShopConnector>();
        connector.Shop.Returns(new Shop(shop, new Uri("https://shop.test/")));

        return connector;
    }
}
