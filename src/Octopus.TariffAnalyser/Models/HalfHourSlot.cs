namespace Octopus.TariffAnalyser.Models;

/// <summary>
/// One expected Europe/London half-hour interval in the analysis range.
/// </summary>
public sealed class HalfHourSlot
{
    /// <summary>
    /// Instant when this half-hour interval starts in Europe/London.
    /// </summary>
    public required DateTimeOffset LocalStart { get; init; }

    /// <summary>
    /// Raw interval consumption in kWh when exactly one reading matches; otherwise null.
    /// </summary>
    public decimal? ConsumptionKwh { get; set; }

    /// <summary>
    /// Consumption rounded to 0.01 kWh (half-to-even) when a reading exists.
    /// </summary>
    public decimal? RoundedConsumptionKwh { get; set; }

    /// <summary>
    /// Including-VAT unit rate in pence per kWh when exactly one rate covers the slot.
    /// </summary>
    public decimal? UnitRateIncVatPence { get; set; }

    /// <summary>
    /// Whether the slot is priced or unmatched after reading and rate matching.
    /// </summary>
    public SlotClassification Classification { get; set; } = SlotClassification.Unmatched;
}

/// <summary>
/// Result of matching consumption and unit rates to an expected slot.
/// </summary>
public enum SlotClassification
{
    /// <summary>Exactly one reading and one covering rate; slot contributes to energy cost.</summary>
    Priced,

    /// <summary>No reading and no covering rate.</summary>
    Unmatched,

    /// <summary>Reading without a covering rate; consumption may still be shown.</summary>
    UnmatchedWithConsumption,

    /// <summary>Covering rate without a reading; consumption is not invented.</summary>
    UnmatchedWithRate,

    /// <summary>More than one reading or more than one covering rate.</summary>
    UnmatchedAmbiguous,
}
