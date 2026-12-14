using System.Globalization;
using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AnalysisPeriodPresetsTwelveMonthTests
{
    private readonly AnalysisPeriodPresets _presets = new();

    [Fact]
    public void MinStartDateForEnd_LeapDay_ClampsMonthEnd()
    {
        var end = new DateOnly(2024, 2, 29);
        var min = _presets.MinStartDateForEnd(end);
        Assert.Equal(new DateOnly(2023, 2, 28), min);
    }

    [Fact]
    public void IsValidRange_StartOnEarliestAllowed_ReturnsTrue()
    {
        var end = new DateOnly(2024, 3, 31);
        var start = _presets.MinStartDateForEnd(end);
        var ukYesterday = new DateOnly(2024, 6, 1);
        Assert.True(_presets.IsValidRange(start, end, ukYesterday));
    }

    [Fact]
    public void IsValidRange_StartBeforeTwelveMonthCap_ReturnsFalse()
    {
        var end = new DateOnly(2024, 6, 15);
        var tooEarly = _presets.MinStartDateForEnd(end).AddDays(-1);
        Assert.False(_presets.IsValidRange(tooEarly, end, end));
    }

    [Theory]
    [InlineData("2023-06-10", "2024-06-15", "2023-06-16", false)]
    [InlineData("2023-06-16", "2024-06-15", "2024-06-15", true)]
    public void IsValidRange_ExactlyTwelveMonths(string start, string end, string yesterday, bool expected)
    {
        var startDate = DateOnly.Parse(start, CultureInfo.InvariantCulture);
        var endDate = DateOnly.Parse(end, CultureInfo.InvariantCulture);
        var ukYesterday = DateOnly.Parse(yesterday, CultureInfo.InvariantCulture);
        Assert.Equal(expected, _presets.IsValidRange(startDate, endDate, ukYesterday));
    }
}
