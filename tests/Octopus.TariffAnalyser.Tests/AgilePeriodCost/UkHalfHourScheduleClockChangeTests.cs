using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class UkHalfHourScheduleClockChangeTests
{
    [Fact]
    public void EnumerateHalfHourStarts_NormalWinterDay_HasFortyEightStarts()
    {
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(new DateOnly(2024, 1, 15));
        var starts = UkHalfHourSchedule.EnumerateHalfHourStarts(period);

        Assert.Equal(48, starts.Count);
    }

    [Fact]
    public void EnumerateHalfHourStarts_SpringForwardDay_HasFortySixStarts()
    {
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(new DateOnly(2024, 3, 31));
        var starts = UkHalfHourSchedule.EnumerateHalfHourStarts(period);

        Assert.Equal(46, starts.Count);
    }

    [Fact]
    public void EnumerateHalfHourStarts_AutumnFallBackDay_HasFiftyStarts()
    {
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(new DateOnly(2024, 10, 27));
        var starts = UkHalfHourSchedule.EnumerateHalfHourStarts(period);

        Assert.Equal(50, starts.Count);
    }

    [Fact]
    public void GetUkCalendarDate_AmbiguousHalfHour_UsesHalfHourStartUkDate()
    {
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(new DateOnly(2024, 10, 27));
        var starts = UkHalfHourSchedule.EnumerateHalfHourStarts(period);
        var ambiguous = starts.First(s => s.Hour == 1 && s.Minute == 0);

        Assert.Equal(new DateOnly(2024, 10, 27), UkHalfHourSchedule.GetUkCalendarDate(ambiguous));
    }
}
