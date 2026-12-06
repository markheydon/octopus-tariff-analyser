using Octopus.TariffAnalyser.Matching;
using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Money;
using Octopus.TariffAnalyser.Time;

namespace Octopus.TariffAnalyser.Presentation;

/// <summary>
/// Chart-ready series derived from a priced period report (not a second official total).
/// </summary>
public static class ReportChartSeries
{
    /// <summary>
    /// Builds the period unit-rate view when the report has a period total.
    /// </summary>
    public static PeriodUnitRateViewModel? BuildPeriodUnitRateView(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<HalfHourSlot> allSlots,
        decimal? periodTotalPounds)
    {
        if (periodTotalPounds is null || allSlots.Count == 0)
        {
            return null;
        }

        var slotsByStart = allSlots.ToDictionary(s => s.LocalStart);
        var rows = new List<PeriodDayRateRowData>();
        var hasLongDay = false;

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            var dayStarts = ExpectedHalfHourSlots.EnumerateDay(date).ToList();
            if (dayStarts.Count > 48)
            {
                hasLongDay = true;
            }

            var midnight = AnalysisPeriod.RangeStartInstant(date);
            decimal unroundedPounds = 0m;
            var points = new List<PeriodRatePoint>(dayStarts.Count);

            foreach (var slotStart in dayStarts)
            {
                if (!slotsByStart.TryGetValue(slotStart, out var slot))
                {
                    continue;
                }

                var elapsedMinutes = (int)(slotStart - midnight).TotalMinutes;
                decimal? rate = HalfHourSlotClassifier.IsPriced(slot.Classification)
                    ? slot.UnitRateIncVatPence
                    : null;
                points.Add(new PeriodRatePoint(elapsedMinutes, rate));

                if (HalfHourSlotClassifier.IsPriced(slot.Classification))
                {
                    unroundedPounds += PeriodMoneyCalculator.PenceToPounds(
                        PeriodMoneyCalculator.UnroundedSlotChargePence(
                            slot.RoundedConsumptionKwh ?? 0m,
                            slot.UnitRateIncVatPence ?? 0m));
                }
            }

            rows.Add(new PeriodDayRateRowData(date, unroundedPounds, points));
        }

        var pricedRates = allSlots
            .Where(s => HalfHourSlotClassifier.IsPriced(s.Classification) && s.UnitRateIncVatPence is not null)
            .Select(s => s.UnitRateIncVatPence!.Value)
            .ToList();

        var minRate = pricedRates.Count == 0 ? 0m : Math.Min(0m, pricedRates.Min());
        var maxRate = pricedRates.Count == 0 ? 0m : Math.Max(0m, pricedRates.Max());
        var maxEnergy = rows.Count == 0 ? 0m : rows.Max(r => Math.Abs(r.UnroundedEnergyCostPounds));

        return new PeriodUnitRateViewModel(
            rows,
            maxEnergy,
            minRate,
            maxRate,
            hasLongDay ? 1500 : 1440);
    }
}

/// <summary>
/// Shared scales and rows for the period unit-rate view.
/// </summary>
public sealed record PeriodUnitRateViewModel(
    IReadOnlyList<PeriodDayRateRowData> Rows,
    decimal SharedEnergyBarMaximumPounds,
    decimal SharedRateMinimumPence,
    decimal SharedRateMaximumPence,
    int SharedRateAxisMaximumMinutes);

/// <summary>
/// One date row in the period unit-rate view.
/// </summary>
public sealed record PeriodDayRateRowData(
    DateOnly Date,
    decimal UnroundedEnergyCostPounds,
    IReadOnlyList<PeriodRatePoint> RatePoints);

/// <summary>
/// One half-hour rate point; elapsed minutes from local midnight, null rate is a gap.
/// </summary>
public sealed record PeriodRatePoint(int ElapsedMinutesFromMidnight, decimal? UnitRateIncVatPence);
