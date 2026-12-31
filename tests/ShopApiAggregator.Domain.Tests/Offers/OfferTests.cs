using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Domain.Tests.Offers;

public class OfferTests
{
    [Test]
    public async Task Constructor_SmallPrice_KeepsIt()
    {
        var offer = CreateOffer(0.01m);

        await Assert.That(offer.Price).IsEqualTo(0.01m);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task Constructor_NoPrice_Throws(int price)
    {
        await Assert.That(() => CreateOffer(price))
            .Throws<ArgumentOutOfRangeException>().WithMessageContaining("'Fan' has no price.");
    }

    private static Offer CreateOffer(decimal price) =>
        new("Shop", "Fan", "Cooling", price, "EUR", InStock: true, new Uri("https://shop.test/fan"));
}
