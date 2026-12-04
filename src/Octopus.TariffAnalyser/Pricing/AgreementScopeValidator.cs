using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Tariffs;
using Octopus.TariffAnalyser.Time;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// Resolves a single Agile import agreement for a local date range on one meter.
/// </summary>
public static class AgreementScopeValidator
{
    /// <summary>
    /// Validates agreement count and Agile import rules before pricing.
    /// </summary>
    /// <param name="meter">Import meter including agreements.</param>
    /// <param name="startDate">Inclusive range start.</param>
    /// <param name="endDate">Inclusive range end.</param>
    /// <param name="agreement">The sole overlapping Agile agreement when validation succeeds.</param>
    /// <param name="report">Refusal report when validation fails.</param>
    /// <returns><see langword="true"/> when exactly one Agile agreement covers the range.</returns>
    public static bool TryResolveSingleAgileAgreement(
        ImportMeter meter,
        DateOnly startDate,
        DateOnly endDate,
        out MeterAgreement? agreement,
        out PeriodCostReport report)
    {
        ArgumentNullException.ThrowIfNull(meter);

        var rangeStart = AnalysisPeriod.RangeStartInstant(startDate);
        var rangeEndExclusive = AnalysisPeriod.RangeEndExclusiveInstant(endDate);

        var overlapping = meter.Agreements
            .Where(a => OverlapsRange(a, rangeStart, rangeEndExclusive))
            .ToList();

        if (overlapping.Count > 1)
        {
            agreement = null;
            report = new PeriodCostReport
            {
                Outcome = ReportOutcome.MultipleAgreements,
                Message = "More than one agreement applies in this period. The total is not blended.",
                OverlappingAgreements = overlapping
                    .Select(a => ToOverlapDetail(a, startDate, endDate))
                    .ToList(),
            };
            return false;
        }

        if (overlapping.Count == 0)
        {
            agreement = null;
            report = new PeriodCostReport
            {
                Outcome = ReportOutcome.NotAgile,
                Message = "This slice only prices an Agile import agreement that was in force for the whole range.",
            };
            return false;
        }

        var single = overlapping[0];
        if (single.ParsedTariffCode is not { } parsed || !AgileTariffRules.IsAgileImport(parsed))
        {
            agreement = null;
            report = new PeriodCostReport
            {
                Outcome = ReportOutcome.NotAgile,
                Message = "This slice only prices an Agile import agreement the customer was on.",
            };
            return false;
        }

        agreement = single;
        report = default!;
        return true;
    }

    private static bool OverlapsRange(MeterAgreement agreement, DateTimeOffset rangeStart, DateTimeOffset rangeEndExclusive) =>
        agreement.ValidFrom < rangeEndExclusive
        && (agreement.ValidTo is null || agreement.ValidTo > rangeStart);

    private static AgreementOverlapDetail ToOverlapDetail(MeterAgreement agreement, DateOnly rangeStart, DateOnly rangeEnd)
    {
        var agreementStart = DateOnly.FromDateTime(agreement.ValidFrom.Date);
        var agreementEnd = agreement.ValidTo is { } validTo
            ? DateOnly.FromDateTime(validTo.Date).AddDays(-1)
            : rangeEnd;

        var overlapStart = agreementStart > rangeStart ? agreementStart : rangeStart;
        var overlapEnd = agreementEnd < rangeEnd ? agreementEnd : rangeEnd;
        return new AgreementOverlapDetail(agreement.TariffCode, overlapStart, overlapEnd);
    }
}
