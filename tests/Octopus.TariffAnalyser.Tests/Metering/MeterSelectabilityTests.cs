using Octopus.TariffAnalyser.Metering;
using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Tests.TestData;
using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Tests.Metering;

public sealed class MeterSelectabilityTests
{
    [Fact]
    public void IsSelectableImportElectricity_TrueWhenAgileHistory()
    {
        var meter = AgilePeriodFixtures.SampleImportMeter();
        Assert.True(MeterSelectability.IsSelectableImportElectricity(meter));
    }

    [Fact]
    public void IsSelectableImportElectricity_FalseForGasOrExport()
    {
        var agile = AgilePeriodFixtures.SampleImportMeter();
        var gas = new ImportMeter("mprn", "G1", [], Fuel: SupplyFuel.Gas);
        var export = agile with { IsExport = true };

        Assert.False(MeterSelectability.IsSelectableImportElectricity(gas));
        Assert.False(MeterSelectability.IsSelectableImportElectricity(export));
    }
}