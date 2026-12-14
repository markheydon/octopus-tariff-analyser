using System.Globalization;
using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AnalysisPeriodPresetsTests
{
    private readonly AnalysisPeriodPresets _presets = new();
    private readonly DateOnly _ukYesterday = new(2024, 6, 15);

    [Theory]
    [InlineData(PresetKind.Last7Days, "2024-06-09", "2024-06-15")]
    [InlineData(PresetKind.Last30Days, "2024-05-17", "2024-06-15")]
    public void Compute_RollingPresets_UseYesterdayAsEnd(PresetKind kind, string expectedStart, string expectedEnd)
    {
        var period = _presets.Compute(kind, customerEndDate: null, _ukYesterday);

        Assert.Equal(DateOnly.Parse(expectedStart, CultureInfo.InvariantCulture), period.StartDate);
        Assert.Equal(DateOnly.Parse(expectedEnd, CultureInfo.InvariantCulture), period.EndDate);
    }

    [Fact]
    public void Compute_ThisWeek_StartsMondayAndClipsToYesterday()
    {
        var period = _presets.Compute(PresetKind.ThisWeek, customerEndDate: null, _ukYesterday);

        Assert.Equal(new DateOnly(2024, 6, 10), period.StartDate);
        Assert.Equal(_ukYesterday, period.EndDate);
    }

    [Fact]
    public void Compute_LastWeek_IsFullMondayToSundayBeforeAnchorWeek()
    {
        var period = _presets.Compute(PresetKind.LastWeek, customerEndDate: null, _ukYesterday);

        Assert.Equal(new DateOnly(2024, 6, 3), period.StartDate);
        Assert.Equal(new DateOnly(2024, 6, 9), period.EndDate);
    }

    [Fact]
    public void Compute_ThisMonth_StartsFirstOfMonth()
    {
        var period = _presets.Compute(PresetKind.ThisMonth, customerEndDate: null, _ukYesterday);

        Assert.Equal(new DateOnly(2024, 6, 1), period.StartDate);
        Assert.Equal(_ukYesterday, period.EndDate);
    }

    [Fact]
    public void Compute_LastMonth_IsFullPreviousCalendarMonth()
    {
        var period = _presets.Compute(PresetKind.LastMonth, customerEndDate: null, _ukYesterday);

        Assert.Equal(new DateOnly(2024, 5, 1), period.StartDate);
        Assert.Equal(new DateOnly(2024, 5, 31), period.EndDate);
    }

    [Fact]
    public void Compute_CustomerEndBeforeYesterday_UsesCustomerEnd()
    {
        var customerEnd = new DateOnly(2024, 6, 10);
        var period = _presets.Compute(PresetKind.Last7Days, customerEnd, _ukYesterday);

        Assert.Equal(new DateOnly(2024, 6, 4), period.StartDate);
        Assert.Equal(customerEnd, period.EndDate);
    }

    [Theory]
    [InlineData("2024-06-01", "2024-06-15", true)]
    [InlineData("2024-06-16", "2024-06-15", false)]
    [InlineData("2024-06-20", "2024-06-15", false)]
    public void IsValidRange_EndAfterYesterday_ReturnsFalse(string start, string end, bool expected)
    {
        var valid = _presets.IsValidRange(
            DateOnly.Parse(start, CultureInfo.InvariantCulture),
            DateOnly.Parse(end, CultureInfo.InvariantCulture),
            _ukYesterday);

        Assert.Equal(expected, valid);
    }
}
