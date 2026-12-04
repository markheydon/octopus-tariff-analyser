using Octopus.TariffAnalyser.Matching;
using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Money;

namespace Octopus.TariffAnalyser.Presentation;

/// <summary>
/// Chart-ready series derived from a priced period report (not a second official total).
/// </summary>
public static class ReportChartSeries
{
    /// <summary>
    /// Unrounded daily energy cost bars in pounds for priced slots only.
    /// </summary>
    public static IReadOnlyList<DailyEnergyBarPoint> BuildDailyEnergyBars(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<HalfHourSlot> pricedSlots)
    {
        var byDate = pricedSlots
            .GroupBy(s => DateOnly.FromDateTime(s.LocalStart.Date))
            .ToDictionary(g => g.Key, g => g.Sum(slot =>
                PeriodMoneyCalculator.PenceToPounds(
                    PeriodMoneyCalculator.UnroundedSlotChargePence(
                        slot.RoundedConsumptionKwh ?? 0m,
                        slot.UnitRateIncVatPence ?? 0m))));

        var points = new List<DailyEnergyBarPoint>();
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            byDate.TryGetValue(date, out var pounds);
            points.Add(new DailyEnergyBarPoint(date, pounds));
        }

        return points;
    }

    /// <summary>
    /// Step line points for one local day; null rate values are gaps (not zero).
    /// </summary>
    public static DayRateSeries BuildDayRateSeries(DateOnly day, IReadOnlyList<HalfHourSlot> allSlots)
    {
        var daySlots = allSlots
            .Where(s => DateOnly.FromDateTime(s.LocalStart.Date) == day)
            .OrderBy(s => s.LocalStart)
            .ToList();

        var points = daySlots
            .Select(s => new DayRatePoint(
                s.LocalStart,
                HalfHourSlotClassifier.IsPriced(s.Classification) ? s.UnitRateIncVatPence : null))
            .ToList();

        var pricedKwh = daySlots
            .Where(s => HalfHourSlotClassifier.IsPriced(s.Classification))
            .Sum(s => s.RoundedConsumptionKwh ?? 0m);

        return new DayRateSeries(points, pricedKwh);
    }
}

/// <summary>
/// One daily energy bar value.
/// </summary>
public sealed record DailyEnergyBarPoint(DateOnly Date, decimal UnroundedEnergyCostPounds);

/// <summary>
/// Step line for one day with priced kWh caption data.
/// </summary>
public sealed record DayRateSeries(IReadOnlyList<DayRatePoint> Points, decimal PricedKwhForDay);

/// <summary>
/// One half-hour rate point; null means a break in the line.
/// </summary>
public sealed record DayRatePoint(DateTimeOffset LocalStart, decimal? UnitRateIncVatPence);
