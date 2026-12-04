namespace Octopus.TariffAnalyser.Models;

/// <summary>
/// Calculator output including slot detail for presentation series.
/// </summary>
public sealed record PeriodCostCalculationResult(
    PeriodCostReport Report,
    IReadOnlyList<HalfHourSlot> Slots);
