using System.ComponentModel.DataAnnotations;
using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Infrastructure.Currencies;

/// <summary>Where the exchange rates come from.</summary>
public sealed record ExchangeRateSettings : ISettings
{
    /// <inheritdoc/>
    public static string SectionName => "ExchangeRates";

    /// <summary>Gets the address of the Frankfurter API.</summary>
    [Required]
    [Url]
    public Uri Address { get; init; } = new("https://api.frankfurter.dev/");
}
