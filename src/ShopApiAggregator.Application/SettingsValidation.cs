using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Options;

namespace ShopApiAggregator.Application;

/// <summary>Checks that several groups of settings share.</summary>
public static class SettingsValidation
{
    /// <summary>Requires a setting to be above zero.</summary>
    /// <typeparam name="TSettings">The type of the settings.</typeparam>
    /// <typeparam name="TValue">The type of the setting, such as a number or a time.</typeparam>
    /// <param name="builder">The settings to check.</param>
    /// <param name="name">The full name of the setting, used in the error message.</param>
    /// <param name="read">Reads the setting.</param>
    /// <returns>The same builder.</returns>
    public static OptionsBuilder<TSettings> ValidatePositive<TSettings, TValue>(
        this OptionsBuilder<TSettings> builder, string name, Func<TSettings, TValue> read)
        where TSettings : class
        where TValue : struct, IComparable<TValue> =>
        builder.Validate(settings => read(settings).CompareTo(default) > 0, $"{name} must be above zero.");

    /// <summary>Checks whether an address can be called.</summary>
    /// <param name="address">The address.</param>
    /// <returns><see langword="true"/> if it is a complete HTTP or HTTPS address.</returns>
    public static bool IsWebAddress([NotNullWhen(true)] Uri? address) =>
        address is { IsAbsoluteUri: true }
        && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp);
}
