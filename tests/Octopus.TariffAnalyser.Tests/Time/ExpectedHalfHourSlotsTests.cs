using Octopus.TariffAnalyser.Time;

namespace Octopus.TariffAnalyser.Tests.Time;

public sealed class ExpectedHalfHourSlotsTests
{
    [Fact]
    public void EnumerateDay_NormalSummerDay_HasFortyEightSlots()
    {
        var slots = ExpectedHalfHourSlots.EnumerateDay(new DateOnly(2024, 6, 15)).ToList();

        Assert.Equal(48, slots.Count);
    }

    [Fact]
    public void EnumerateDay_SpringForwardDay_HasFortySixSlots()
    {
        var slots = ExpectedHalfHourSlots.EnumerateDay(new DateOnly(2024, 3, 31)).ToList();

        Assert.Equal(46, slots.Count);
    }

    [Fact]
    public void EnumerateDay_AutumnClockChangeDay_HasFiftySlots()
    {
        var slots = ExpectedHalfHourSlots.EnumerateDay(new DateOnly(2024, 10, 27)).ToList();

        Assert.Equal(50, slots.Count);
    }

    [Fact]
    public void Enumerate_InclusiveRange_CountsAllDays()
    {
        var slots = ExpectedHalfHourSlots.Enumerate(new DateOnly(2024, 6, 14), new DateOnly(2024, 6, 15)).ToList();

        Assert.Equal(96, slots.Count);
    }

    [Fact]
    public void Enumerate_EndBeforeStart_YieldsNothing()
    {
        var slots = ExpectedHalfHourSlots.Enumerate(new DateOnly(2024, 6, 16), new DateOnly(2024, 6, 15)).ToList();

        Assert.Empty(slots);
    }

    [Fact]
    public void EnumerateDay_SlotsAreThirtyMinutesApart()
    {
        var slots = ExpectedHalfHourSlots.EnumerateDay(new DateOnly(2024, 6, 15)).ToList();

        for (var i = 1; i < slots.Count; i++)
        {
            Assert.Equal(TimeSpan.FromMinutes(30), slots[i] - slots[i - 1]);
        }
    }
}
