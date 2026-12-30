using ShopApiAggregator.Application.Offers;

namespace ShopApiAggregator.Application.Tests.Offers;

public class SearchTextTests
{
    [Test]
    [Arguments("rtx 5070")]
    [Arguments(" RTX   5070 ")]
    [Arguments("Rtx\t5070")]
    public async Task Normalise_ExtraSpacesAndCase_ReturnsSameText(string search)
    {
        await Assert.That(SearchText.Normalise(search)).IsEqualTo("rtx 5070");
    }
}
