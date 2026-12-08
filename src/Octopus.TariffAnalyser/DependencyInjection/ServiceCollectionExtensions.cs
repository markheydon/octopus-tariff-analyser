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
    /// Adds Agile period cost application services. Call after <see cref="OctopusEnergy.Client.IOctopusEnergyClient"/> is registered in the web host
    /// (see <c>Program.cs</c>; manual registration while octopus-energy-dotnet#122 blocks <c>AddOctopusEnergyClient</c> for GraphQL viewer auth).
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
