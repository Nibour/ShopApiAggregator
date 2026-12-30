using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Application.Tests.Settings;

public class PositiveAttributeTests
{
    [Test]
    [Arguments(1, true)]
    [Arguments(0, false)]
    [Arguments(-1, false)]
    [Arguments(1L, true)]
    [Arguments(0L, false)]
    [Arguments(0.5, true)]
    [Arguments(0.0, false)]
    [Arguments(double.NaN, false)]
    public async Task IsValid_Number_IsTrueOnlyAboveZero(object number, bool expected)
    {
        await Assert.That(new PositiveAttribute().IsValid(number)).IsEqualTo(expected);
    }

    [Test]
    [Arguments(1, true)]
    [Arguments(0, false)]
    [Arguments(-1, false)]
    public async Task IsValid_Time_IsTrueOnlyAboveZero(int ticks, bool expected)
    {
        await Assert.That(new PositiveAttribute().IsValid(TimeSpan.FromTicks(ticks))).IsEqualTo(expected);
    }

    /// <summary>Like the attributes of .NET, a missing value is left to <c>[Required]</c>.</summary>
    [Test]
    public async Task IsValid_Null_ReturnsTrue()
    {
        await Assert.That(new PositiveAttribute().IsValid(null)).IsTrue();
    }
}
