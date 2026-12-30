using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ShopApiAggregator.Application.Settings;

/// <summary>Registers settings.</summary>
public static class SettingsRegistration
{
    /// <summary>Reads settings from their section, and stops the application at startup if they are wrong.</summary>
    /// <typeparam name="TSettings">The settings.</typeparam>
    /// <param name="services">The services to add to.</param>
    /// <returns>A builder to add rules that attributes can't express, such as one that compares two settings.</returns>
    public static OptionsBuilder<TSettings> AddSettings<TSettings>(this IServiceCollection services)
        where TSettings : class, ISettings =>
        services.AddOptionsWithValidateOnStart<TSettings>()
            .BindConfiguration(TSettings.SectionName)
            .ValidateDataAnnotations();
}
