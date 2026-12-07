using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// Refuses pricing when any day in the range lacks fully published standard unit rates.
/// </summary>
public static class UnpublishedRatesGate
{
    /// <summary>
    /// Returns a refusal when any expected slot lacks at least one published unit rate.
    /// </summary>
    public static bool TryGetRefusal(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<AgreementDay> agreementDays,
        out PeriodCostReport report)
    {
        ArgumentNullException.ThrowIfNull(agreementDays);

        if (agreementDays.All(d => d.RatesComplete))
        {
            report = default!;
            return false;
        }

        if (!agreementDays[0].RatesComplete)
        {
            report = new PeriodCostReport
            {
                Outcome = ReportOutcome.UnpublishedRates,
                Message = "Standard unit rates are not fully published from the start date. Choose a range that ends on or before a fully published date.",
                UnpublishedRates = new UnpublishedRatesDetail(LatestFullyPublishedEndDate: null, StartDateNotFullyPublished: true),
            };
            return true;
        }

        var latest = LatestFullyPublishedEndDate(startDate, agreementDays);
        report = new PeriodCostReport
        {
            Outcome = ReportOutcome.UnpublishedRates,
            Message = latest is { } end
                ? $"Rates are only fully published through {end:dd MMMM yyyy}. Request a range ending on or before that date."
                : "Standard unit rates are not fully published for the requested range.",
            UnpublishedRates = new UnpublishedRatesDetail(latest, StartDateNotFullyPublished: false),
        };
        return true;
    }

    private static DateOnly? LatestFullyPublishedEndDate(DateOnly startDate, IReadOnlyList<AgreementDay> days)
    {
        DateOnly? latest = null;
        foreach (var day in days)
        {
            if (!day.RatesComplete)
            {
                break;
            }

            latest = day.Date;
        }

        return latest;
    }
}
