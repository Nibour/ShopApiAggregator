namespace ShopApiAggregator.Application.Settings;

/// <summary>Settings that know which section they are read from.</summary>
public interface ISettings
{
    /// <summary>Gets the section these settings are read from.</summary>
    static abstract string SectionName { get; }
}
