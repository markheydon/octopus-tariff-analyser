namespace Octopus.TariffAnalyser.Models;

/// <summary>
/// Outcome and figures from one period cost calculation run.
/// </summary>
public sealed class PeriodCostReport
{
    /// <summary>
    /// Primary outcome for routing UI and copy.
    /// </summary>
    public required ReportOutcome Outcome { get; init; }

    /// <summary>
    /// Historical Agile cost label when priced totals are present.
    /// </summary>
    public string? Label { get; init; }

    /// <summary>
    /// VAT basis text (for example including VAT).
    /// </summary>
    public string? VatBasis { get; init; }

    /// <summary>
    /// Priced versus unmatched coverage when at least one slot priced.
    /// </summary>
    public PeriodCoverage? Coverage { get; init; }

    /// <summary>
    /// Agreement used for pricing when applicable.
    /// </summary>
    public AgreementInfo? Agreement { get; init; }

    /// <summary>
    /// Sum of rounded kWh on priced slots.
    /// </summary>
    public decimal PricedConsumptionKwh { get; init; }

    /// <summary>
    /// Sum of known consumption on unmatched slots (null readings contribute nothing).
    /// </summary>
    public decimal UnpricedConsumptionKwh { get; init; }

    /// <summary>
    /// Count of expected half-hours that could not be priced after FR-019 has passed.
    /// </summary>
    public int UnmatchedHalfHourCount { get; init; }

    /// <summary>
    /// Energy cost in pounds after one half-to-even rounding to the penny.
    /// </summary>
    public decimal? EnergyCostPounds { get; init; }

    /// <summary>
    /// Standing charge in pounds after one half-to-even rounding to the penny.
    /// </summary>
    public decimal? StandingChargePounds { get; init; }

    /// <summary>
    /// Number of calendar days in the range used for standing charge.
    /// </summary>
    public int StandingChargeDayCount { get; init; }

    /// <summary>
    /// Period total in pounds (rounded energy plus rounded standing, no further rounding).
    /// </summary>
    public decimal? PeriodTotalPounds { get; init; }

    /// <summary>
    /// Effective average unit rate in pence per kWh when priced consumption is positive.
    /// </summary>
    public decimal? EffectiveAverageUnitRatePencePerKwh { get; init; }

    /// <summary>
    /// Unmatched intervals for display when FR-019 has passed.
    /// </summary>
    public IReadOnlyList<UnmatchedSlotDetail> UnmatchedSlots { get; init; } = [];

    /// <summary>
    /// Account numbers when the customer must choose an account.
    /// </summary>
    public IReadOnlyList<string> AccountNumbers { get; init; } = [];

    /// <summary>
    /// Import meters when the customer must choose a meter.
    /// </summary>
    public IReadOnlyList<ImportMeter> ImportMeters { get; init; } = [];

    /// <summary>
    /// Overlapping agreements when more than one applies in the range.
    /// </summary>
    public IReadOnlyList<AgreementOverlapDetail> OverlappingAgreements { get; init; } = [];

    /// <summary>
    /// Latest fully published end date message for <see cref="ReportOutcome.UnpublishedRates"/>.
    /// </summary>
    public UnpublishedRatesDetail? UnpublishedRates { get; init; }

    /// <summary>
    /// Short explanation for <see cref="ReportOutcome.ApiFailure"/> or validation refusals.
    /// </summary>
    public string? Message { get; init; }
}

/// <summary>
/// One unmatched slot row for the gap table.
/// </summary>
public sealed record UnmatchedSlotDetail(DateTimeOffset LocalStart, decimal? ConsumptionKwh);

/// <summary>
/// One agreement overlapping the requested range.
/// </summary>
public sealed record AgreementOverlapDetail(string TariffCode, DateOnly RangeStart, DateOnly RangeEnd);

/// <summary>
/// Context for unpublished standard unit rates in the range.
/// </summary>
public sealed record UnpublishedRatesDetail(DateOnly? LatestFullyPublishedEndDate, bool StartDateNotFullyPublished);
