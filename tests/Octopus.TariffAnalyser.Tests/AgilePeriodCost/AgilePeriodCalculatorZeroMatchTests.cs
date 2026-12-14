using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgilePeriodCalculatorZeroMatchTests
{
    private readonly AgilePeriodCalculator _calculator = new();

    [Fact]
    public void Calculate_NoMatchedHalfHours_OmitsDailySeriesAndSetsCountZero()
    {
        var start = new DateOnly(2024, 7, 1);
        var end = new DateOnly(2024, 7, 2);
        var period = new AnalysisPeriod(start, end);
        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(start.AddMonths(-1)),
            readings,
            [],
            [AgilePeriodCalculatorTestSupport.StandingChargeForPeriod(period, 30m)]);

        Assert.Equal(0, result.MatchedHalfHourCount);
        Assert.Null(result.DailyEnergyCostPence);
        Assert.Null(result.DailyIncludedKwh);
    }
}
