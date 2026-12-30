using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Application.Tests.Settings;

public class WebAddressAttributeTests
{
    [Test]
    [Arguments("https://shop.test/", true)]
    [Arguments("http://shop.test/", true)]
    [Arguments("ftp://shop.test/", false)]
    [Arguments("shop.test", false)]
    [Arguments("/offers", false)]
    public async Task IsValid_Address_IsTrueOnlyForCompleteWebAddresses(string address, bool expected)
    {
        var uri = new Uri(address, UriKind.RelativeOrAbsolute);

        await Assert.That(new WebAddressAttribute().IsValid(uri)).IsEqualTo(expected);
        await Assert.That(WebAddressAttribute.IsWebAddress(uri)).IsEqualTo(expected);
    }

    [Test]
    public async Task IsValid_NotAnAddress_ReturnsFalse()
    {
        await Assert.That(new WebAddressAttribute().IsValid("https://shop.test/")).IsFalse();
    }

    /// <summary>Like the attributes of .NET, a missing value is left to <c>[Required]</c>.</summary>
    [Test]
    public async Task IsValid_Null_ReturnsTrue()
    {
        await Assert.That(new WebAddressAttribute().IsValid(null)).IsTrue();
    }

    [Test]
    public async Task IsWebAddress_Null_ReturnsFalse()
    {
        await Assert.That(WebAddressAttribute.IsWebAddress(null)).IsFalse();
    }
}
