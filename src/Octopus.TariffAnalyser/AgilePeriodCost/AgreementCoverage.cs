using Octopus.TariffAnalyser.AgilePeriodCost.Errors;
using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Validates that exactly one electricity agreement covers an analysis period (FR-013).
/// </summary>
public static class AgreementCoverage
{
    /// <summary>
    /// Finds electricity agreements whose validity overlaps the inclusive UK period.
    /// </summary>
    public static IReadOnlyList<TariffAgreement> GetOverlappingAgreements(
        IReadOnlyList<TariffAgreement> agreements,
        AnalysisPeriod period)
    {
        var periodStart = period.StartDate.ToDateTime(TimeOnly.MinValue);
        var periodEndExclusive = period.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        return agreements
            .Where(a => OverlapsUkDates(a, periodStart, periodEndExclusive))
            .ToList();
    }

    /// <summary>
    /// Resolves the single agreement that fully covers the period, or returns a failure (FR-013).
    /// </summary>
    public static Result<TariffAgreement> ResolveSingleCoveringAgreement(
        IReadOnlyList<TariffAgreement> agreements,
        AnalysisPeriod period)
    {
        var overlapping = GetOverlappingAgreements(agreements, period);
        if (overlapping.Count > 1)
        {
            return Result<TariffAgreement>.Failure(
                new AgilePeriodCostError(
                    AgilePeriodCostErrorKind.AgreementOverlap,
                    "More than one electricity agreement overlaps these dates. Shorten the period so it falls within a single agreement.",
                    canRetry: false));
        }

        if (overlapping.Count == 0)
        {
            return Result<TariffAgreement>.Failure(
                new AgilePeriodCostError(
                    AgilePeriodCostErrorKind.NotAgileImport,
                    "No electricity agreement covers the whole of this period on the selected meter.",
                    canRetry: false));
        }

        var agreement = overlapping[0];
        if (!CoversEntirePeriod(agreement, period))
        {
            return Result<TariffAgreement>.Failure(
                new AgilePeriodCostError(
                    AgilePeriodCostErrorKind.AgreementOverlap,
                    "These dates span more than one electricity agreement. Shorten the period so it falls within a single agreement.",
                    canRetry: false));
        }

        if (!agreement.IsAgileImport)
        {
            return Result<TariffAgreement>.Failure(
                new AgilePeriodCostError(
                    AgilePeriodCostErrorKind.NotAgileImport,
                    "This question only covers historical Octopus Agile import electricity.",
                    canRetry: false));
        }

        return Result<TariffAgreement>.Success(agreement);
    }

    private static bool OverlapsUkDates(TariffAgreement agreement, DateTime periodStart, DateTime periodEndExclusive)
    {
        var agreementStart = agreement.ValidFrom;
        var agreementEnd = agreement.ValidTo ?? DateTimeOffset.MaxValue;
        var windowStart = OctopusEnergyTime.AssumeEuropeLondon(
            DateTime.SpecifyKind(periodStart, DateTimeKind.Unspecified));
        var windowEnd = OctopusEnergyTime.AssumeEuropeLondon(
            DateTime.SpecifyKind(periodEndExclusive, DateTimeKind.Unspecified));
        return agreementStart < windowEnd && agreementEnd > windowStart;
    }

    private static bool CoversEntirePeriod(TariffAgreement agreement, AnalysisPeriod period)
    {
        var periodStart = period.StartDate.ToDateTime(TimeOnly.MinValue);
        var periodEndExclusive = period.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var agreementStartDate = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(agreement.ValidFrom, OctopusEnergyTime.EuropeLondon).DateTime);
        var agreementEndDate = agreement.ValidTo is { } validTo
            ? DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTime(validTo, OctopusEnergyTime.EuropeLondon).DateTime)
            : DateOnly.MaxValue;

        return agreementStartDate <= period.StartDate && agreementEndDate >= period.EndDate;
    }
}
