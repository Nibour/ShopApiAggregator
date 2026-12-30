using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace ShopApiAggregator.Application.Settings;

/// <summary>Requires a <see cref="Uri"/> to be a complete HTTP or HTTPS address.</summary>
/// <remarks>
/// <see cref="UrlAttribute"/> only works for text and also allows FTP. A missing value is accepted, as with the
/// attributes of .NET. Use <see cref="RequiredAttribute"/> to reject it.
/// </remarks>
[AttributeUsage(AttributeTargets.Property)]
public sealed class WebAddressAttribute() : ValidationAttribute("{0} must be a complete web address.")
{
    /// <summary>Checks whether an address can be called.</summary>
    /// <param name="address">The address.</param>
    /// <returns><see langword="true"/> if it is a complete HTTP or HTTPS address.</returns>
    /// <remarks>For addresses that are not read through the options pattern, where the attribute has no effect.</remarks>
    public static bool IsWebAddress([NotNullWhen(true)] Uri? address) =>
        address is { IsAbsoluteUri: true }
        && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp);

    /// <inheritdoc/>
    public override bool IsValid(object? value) => value is null || IsWebAddress(value as Uri);
}
