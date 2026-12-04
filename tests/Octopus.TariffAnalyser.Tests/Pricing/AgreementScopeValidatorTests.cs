using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Pricing;
using Octopus.TariffAnalyser.Tests.TestData;
using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Tests.Pricing;

public sealed class AgreementScopeValidatorTests
{
    private const string Economy7TariffCodeWire = "E-2R-VAR-22-11-25-C";

    [Fact]
    public void TryResolve_TwoOverlappingAgreements_ReturnsMultipleAgreements()
    {
        var start = new DateOnly(2024, 6, 1);
        var end = new DateOnly(2024, 6, 30);
        var meter = new ImportMeter(
            "1234567890123",
            "SAMPLE123",
            [
                new MeterAgreement(
                    AgilePeriodFixtures.AgileTariffCodeWire,
                    AgilePeriodFixtures.AgileTariffCode,
                    new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2024, 7, 1, 0, 0, 0, TimeSpan.Zero)),
                new MeterAgreement(
                    AgilePeriodFixtures.AgileTariffCodeWire,
                    AgilePeriodFixtures.AgileTariffCode,
                    new DateTimeOffset(2024, 6, 15, 0, 0, 0, TimeSpan.Zero),
                    null),
            ]);

        var ok = AgreementScopeValidator.TryResolveSingleAgileAgreement(
            meter,
            start,
            end,
            out var agreement,
            out var report);

        Assert.False(ok);
        Assert.Null(agreement);
        Assert.Equal(ReportOutcome.MultipleAgreements, report.Outcome);
        Assert.Equal(2, report.OverlappingAgreements.Count);
        Assert.Contains(report.OverlappingAgreements, d => d.TariffCode == AgilePeriodFixtures.AgileTariffCodeWire);
    }

    [Fact]
    public void TryResolve_Economy7Agreement_ReturnsNotAgile()
    {
        Assert.True(TariffCode.TryParse(Economy7TariffCodeWire, out var parsed));
        Assert.Equal(TariffRegisterKind.DualRegister, parsed.RegisterKind);

        var start = new DateOnly(2024, 6, 1);
        var end = new DateOnly(2024, 6, 30);
        var meter = new ImportMeter(
            "1234567890123",
            "SAMPLE123",
            [
                new MeterAgreement(
                    Economy7TariffCodeWire,
                    parsed,
                    new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
                    null),
            ]);

        var ok = AgreementScopeValidator.TryResolveSingleAgileAgreement(
            meter,
            start,
            end,
            out var agreement,
            out var report);

        Assert.False(ok);
        Assert.Null(agreement);
        Assert.Equal(ReportOutcome.NotAgile, report.Outcome);
    }

    [Fact]
    public void Calculate_InvalidDateRange_ReturnsRejectedRange()
    {
        var request = new AnalysisRequest(
            "A-TEST",
            "1234567890123",
            "SAMPLE123",
            new DateOnly(2024, 6, 20),
            new DateOnly(2024, 6, 10));
        var meter = AgilePeriodFixtures.SampleImportMeter();

        var report = PeriodCostCalculator.Calculate(
            request,
            meter,
            [],
            [],
            []);

        Assert.Equal(ReportOutcome.RejectedRange, report.Outcome);
        Assert.Equal("End date must be on or after the start date.", report.Message);
    }
}
