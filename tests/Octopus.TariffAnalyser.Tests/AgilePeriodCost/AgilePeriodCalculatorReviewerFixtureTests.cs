using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

/// <summary>
/// SC-002 reviewer penny check: negative unit rate plus unmatched half-hour consumption.
/// </summary>
public sealed class AgilePeriodCalculatorReviewerFixtureTests
{
    private readonly AgilePeriodCalculator _calculator = new();

    [Fact]
    public void Calculate_Sc002ReviewerFixture_NegativeRateAndUnmatchedHalfHour_MatchesExpectedPennies()
    {
        var day = new DateOnly(2024, 6, 1);
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(day);
        var scheduled = UkHalfHourSchedule.EnumerateHalfHourStarts(period);
        var matchedNegative = scheduled[10];
        var unmatched = scheduled[11];
        var matchedPositive = scheduled[12];
        var dayStart = AgilePeriodCalculatorTestSupport.UkMidnight(day);
        var dayEnd = dayStart.AddDays(1);

        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, matchedNegative, 1.00m);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, unmatched, 1.50m);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, matchedPositive, 2.00m);

        var unitRates = new List<TariffChargeRecord>
        {
            new(-12.5m, dayStart, unmatched),
            new(25m, unmatched.AddMinutes(30), dayEnd),
        };

        var standing = new List<TariffChargeRecord>
        {
            AgilePeriodCalculatorTestSupport.StandingChargeForPeriod(period, 45.75m),
        };

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(day.AddMonths(-6)),
            readings,
            unitRates,
            standing);

        Assert.Equal(38, result.EnergyChargePence);
        Assert.Equal(46, result.StandingChargePence);
        Assert.Equal(84, result.PeriodTotalPence);
        Assert.Equal(3.00m, result.IncludedKwh);
        Assert.Equal(12.50m, result.EffectiveAverageRatePencePerKwh);
        Assert.Equal(1, result.NoPublishedRate.HalfHourCount);
        Assert.Equal(1.50m, result.NoPublishedRate.CombinedExcludedKwh);
        Assert.Equal(0, result.MissingReadings.HalfHourCount);
        Assert.True(result.IsIncomplete);
        Assert.False(result.IsCredit);
    }
}
