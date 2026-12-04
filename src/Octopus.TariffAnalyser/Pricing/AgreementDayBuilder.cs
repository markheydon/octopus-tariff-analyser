using Octopus.TariffAnalyser.Matching;
using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// Builds per-calendar-day rate completeness and standing charge rows.
/// </summary>
public static class AgreementDayBuilder
{
    /// <summary>
    /// Builds one <see cref="AgreementDay"/> for each local date in the inclusive range.
    /// </summary>
    public static IReadOnlyList<AgreementDay> Build(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<TariffCharge> unitRates,
        IReadOnlyList<TariffCharge> standingCharges)
    {
        var days = new List<AgreementDay>();
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            var ratesComplete = true;
            foreach (var slotStart in ExpectedHalfHourSlots.EnumerateDay(date))
            {
                if (UnitRateCoverage.CountCoveringRates(slotStart, unitRates) < 1)
                {
                    ratesComplete = false;
                    break;
                }
            }

            var dayStart = AnalysisPeriod.RangeStartInstant(date);
            var standing = UnitRateCoverage.TryGetSingleCoveringCharge(dayStart, standingCharges);
            days.Add(new AgreementDay(date, standing?.ValueIncVat ?? 0m, ratesComplete));
        }

        return days;
    }
}
