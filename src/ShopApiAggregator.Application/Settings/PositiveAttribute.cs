using System.ComponentModel.DataAnnotations;

namespace ShopApiAggregator.Application.Settings;

/// <summary>Requires a number or a time to be above zero.</summary>
/// <remarks>
/// <see cref="RangeAttribute"/> needs a maximum, and for a time both limits must be written as text. A missing value is
/// accepted, as with the attributes of .NET. Use <see cref="RequiredAttribute"/> to reject it.
/// </remarks>
[AttributeUsage(AttributeTargets.Property)]
public sealed class PositiveAttribute() : ValidationAttribute("{0} must be above zero.")
{
    /// <inheritdoc/>
    public override bool IsValid(object? value) =>
        value is null
        || (value is IComparable number && number.CompareTo(Activator.CreateInstance(value.GetType())) > 0);
}
