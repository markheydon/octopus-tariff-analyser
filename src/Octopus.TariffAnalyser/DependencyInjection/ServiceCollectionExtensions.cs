using Microsoft.Extensions.DependencyInjection;
using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.Octopus;

namespace Octopus.TariffAnalyser.DependencyInjection;

/// <summary>
/// Registers core Agile period cost services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Agile period cost application services. Call after <c>AddOctopusEnergyClient</c> in the web host (see <c>Program.cs</c>).
    /// </summary>
    public static IServiceCollection AddAgilePeriodCostCore(this IServiceCollection services)
    {
        services.AddSingleton<IAnalysisPeriodPresets, AnalysisPeriodPresets>();
        services.AddSingleton<IAgilePeriodCalculator, AgilePeriodCalculator>();
        services.AddScoped<IOctopusEnergyIntegration, OctopusEnergyIntegration>();
        services.AddScoped<IAgilePeriodCostService, AgilePeriodCostService>();
        return services;
    }
}
