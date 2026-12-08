using NSubstitute;
using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;
using Octopus.TariffAnalyser.Octopus;
using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgilePeriodCostServiceDefaultPeriodTests
{
    [Fact]
    public async Task GetDefaultPeriodAsync_PastOnlyAgileAgreement_EndsOnAgreementLastDayNotToday()
    {
        var ukYesterday = AgilePeriodCalculatorTestSupport.UkYesterday();
        var agreementStart = ukYesterday.AddMonths(-18);
        var agreementEnd = ukYesterday.AddDays(-45);
        var pastAgreement = new TariffAgreement(
            AgilePeriodCalculatorTestSupport.AgileTariffCode,
            AgilePeriodCalculatorTestSupport.UkMidnight(agreementStart),
            AgilePeriodCalculatorTestSupport.UkMidnight(agreementEnd),
            IsAgileImport: true);

        var integration = Substitute.For<IOctopusEnergyIntegration>();
        integration.GetElectricityMeterAsync("A-1", "MPAN-1", Arg.Any<CancellationToken>())
            .Returns(Result<MeterAgreementsSnapshot>.Success(
                new MeterAgreementsSnapshot("SERIAL", IsExport: false, [pastAgreement])));

        var service = new AgilePeriodCostService(integration, new AgilePeriodCalculator(), new AnalysisPeriodPresets());

        var result = await service.GetDefaultPeriodAsync("A-1", "MPAN-1", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(agreementEnd, result.Value!.EndDate);
        Assert.True(result.Value.StartDate <= result.Value.EndDate);
        Assert.True(result.Value.EndDate <= ukYesterday);

        var presets = new AnalysisPeriodPresets();
        var twelveMonthFloor = presets.MinStartDateForEnd(result.Value.EndDate);
        var expectedStart = agreementStart > twelveMonthFloor ? agreementStart : twelveMonthFloor;
        Assert.Equal(expectedStart, result.Value.StartDate);
    }

    [Fact]
    public async Task GetDefaultPeriodAsync_OpenAgileAgreement_EndsYesterdayWhenAgreementStillOpen()
    {
        var ukYesterday = AgilePeriodCalculatorTestSupport.UkYesterday();
        var openAgreement = new TariffAgreement(
            AgilePeriodCalculatorTestSupport.AgileTariffCode,
            AgilePeriodCalculatorTestSupport.UkMidnight(ukYesterday.AddYears(-1)),
            null,
            IsAgileImport: true);

        var integration = Substitute.For<IOctopusEnergyIntegration>();
        integration.GetElectricityMeterAsync("A-1", "MPAN-1", Arg.Any<CancellationToken>())
            .Returns(Result<MeterAgreementsSnapshot>.Success(
                new MeterAgreementsSnapshot("SERIAL", IsExport: false, [openAgreement])));

        var service = new AgilePeriodCostService(integration, new AgilePeriodCalculator(), new AnalysisPeriodPresets());
        var result = await service.GetDefaultPeriodAsync("A-1", "MPAN-1", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ukYesterday, result.Value!.EndDate);
    }
}
