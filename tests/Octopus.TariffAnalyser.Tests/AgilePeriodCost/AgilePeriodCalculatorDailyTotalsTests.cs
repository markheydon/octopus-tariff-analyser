using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgilePeriodCalculatorDailyTotalsTests
{
    private readonly AgilePeriodCalculator _calculator = new();

    [Fact]
    public void Calculate_DailyEnergyCostPence_SumsToDisplayedEnergyChargePence()
    {
        var start = new DateOnly(2024, 7, 1);
        var end = new DateOnly(2024, 7, 3);
        var period = new AnalysisPeriod(start, end);
        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);

        AgilePeriodCalculatorTestSupport.SetConsumption(
            readings,
            AgilePeriodCalculatorTestSupport.UkMidnight(start),
            1.00m);
        AgilePeriodCalculatorTestSupport.SetConsumption(
            readings,
            AgilePeriodCalculatorTestSupport.UkMidnight(start.AddDays(1)),
            2.00m);
        AgilePeriodCalculatorTestSupport.SetConsumption(
            readings,
            AgilePeriodCalculatorTestSupport.UkMidnight(end),
            0.50m);

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(start.AddMonths(-1)),
            readings,
            [AgilePeriodCalculatorTestSupport.UnitRateForPeriod(period, 10m)],
            []);

        Assert.NotNull(result.DailyEnergyCostPence);
        var dailySum = result.DailyEnergyCostPence.Values.Sum();
        Assert.Equal(result.EnergyChargePence, dailySum);
        Assert.Equal(3, result.DailyEnergyCostPence.Count);
        Assert.Equal(10, result.DailyEnergyCostPence[start]);
        Assert.Equal(20, result.DailyEnergyCostPence[start.AddDays(1)]);
        Assert.Equal(5, result.DailyEnergyCostPence[end]);
    }
}
