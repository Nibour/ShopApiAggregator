using Microsoft.Extensions.DependencyInjection;

namespace ShopApiAggregator.Application.Settings;

/// <summary>Registers settings.</summary>
public static class SettingsRegistration
{
    /// <summary>Reads settings from their section, and stops the start if they violate one of their annotations.</summary>
    /// <typeparam name="TSettings">The settings.</typeparam>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddSettings<TSettings>(this IServiceCollection services)
        where TSettings : class, ISettings
    {
        services.AddOptionsWithValidateOnStart<TSettings>()
            .BindConfiguration(TSettings.SectionName)
            .ValidateDataAnnotations();

        return services;
    }
}
