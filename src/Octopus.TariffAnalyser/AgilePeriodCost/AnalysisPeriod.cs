namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Inclusive UK calendar analysis window (FR-002).
/// </summary>
/// <param name="StartDate">First UK calendar day included.</param>
/// <param name="EndDate">Last UK calendar day included; must not be after UK yesterday.</param>
public sealed record AnalysisPeriod(DateOnly StartDate, DateOnly EndDate);
