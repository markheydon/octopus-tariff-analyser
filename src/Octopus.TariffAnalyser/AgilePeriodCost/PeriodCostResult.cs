namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// VAT-inclusive historical Agile period cost (maps to data-model PeriodCost).
/// </summary>
public sealed record PeriodCostResult
{
    /// <summary>
    /// Fixed VAT and historical-fact copy for the result screen (FR-015).
    /// </summary>
    public const string VatDisclaimer =
        "These figures include VAT. They show what your recorded electricity consumption cost on Octopus Agile at the time. " +
        "They are a personal historical summary, not a bill or an amount you owe Octopus.";

    /// <summary>Creates a full period cost result.</summary>
    public PeriodCostResult(
        GapSummary noPublishedRate,
        GapSummary missingReadings,
        int matchedHalfHourCount,
        int energyChargePence,
        int standingChargePence,
        int periodTotalPence,
        decimal includedKwh,
        decimal? effectiveAverageRatePencePerKwh,
        bool isIncomplete,
        bool isCredit,
        IReadOnlyDictionary<DateOnly, int>? dailyEnergyCostPence,
        IReadOnlyDictionary<DateOnly, decimal>? dailyIncludedKwh,
        bool showEndDateUpdatingNote)
    {
        NoPublishedRate = noPublishedRate;
        MissingReadings = missingReadings;
        MatchedHalfHourCount = matchedHalfHourCount;
        EnergyChargePence = energyChargePence;
        StandingChargePence = standingChargePence;
        PeriodTotalPence = periodTotalPence;
        IncludedKwh = includedKwh;
        EffectiveAverageRatePencePerKwh = effectiveAverageRatePencePerKwh;
        IsIncomplete = isIncomplete;
        IsCredit = isCredit;
        DailyEnergyCostPence = dailyEnergyCostPence;
        DailyIncludedKwh = dailyIncludedKwh;
        ShowEndDateUpdatingNote = showEndDateUpdatingNote;
    }

    /// <summary>Gets the no published rate gap summary.</summary>
    public GapSummary NoPublishedRate { get; }

    /// <summary>Gets the missing readings gap summary.</summary>
    public GapSummary MissingReadings { get; }

    /// <summary>Gets included matched half-hours; zero omits the FR-017 chart.</summary>
    public int MatchedHalfHourCount { get; }

    /// <summary>Gets the displayed energy charge in pence (FR-007).</summary>
    public int EnergyChargePence { get; }

    /// <summary>Gets the displayed standing charge in pence (FR-008).</summary>
    public int StandingChargePence { get; }

    /// <summary>Gets the period total in pence (FR-009).</summary>
    public int PeriodTotalPence { get; }

    /// <summary>Gets included kWh (sum of FR-005 rounded half-hours).</summary>
    public decimal IncludedKwh { get; }

    /// <summary>Gets the effective average unit rate when included kWh is positive (FR-010).</summary>
    public decimal? EffectiveAverageRatePencePerKwh { get; }

    /// <summary>Gets whether the period total is incomplete (FR-012).</summary>
    public bool IsIncomplete { get; }

    /// <summary>Gets whether the period total is a credit (FR-009).</summary>
    public bool IsCredit { get; }

    /// <summary>Gets daily energy-only cost in pence when chart data exists (FR-017).</summary>
    public IReadOnlyDictionary<DateOnly, int>? DailyEnergyCostPence { get; }

    /// <summary>Gets daily included kWh when chart data exists (FR-017).</summary>
    public IReadOnlyDictionary<DateOnly, decimal>? DailyIncludedKwh { get; }

    /// <summary>Gets whether to show the end-date updating note (FR-012).</summary>
    public bool ShowEndDateUpdatingNote { get; }
}
