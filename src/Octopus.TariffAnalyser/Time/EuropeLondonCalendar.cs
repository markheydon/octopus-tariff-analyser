using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Time;

/// <summary>
/// Europe/London calendar dates for request forms and presets.
/// </summary>
public static class EuropeLondonCalendar
{
    private static readonly TimeZoneInfo London = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    /// <summary>
    /// Today's local calendar date in Europe/London.
    /// </summary>
    public static DateOnly Today =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, London).Date);

    /// <summary>
    /// Yesterday's local calendar date in Europe/London.
    /// </summary>
    public static DateOnly Yesterday => Today.AddDays(-1);

    /// <summary>
    /// Converts an agreement valid-from instant to an inclusive local start date.
    /// </summary>
    public static DateOnly AgreementLocalStart(DateTimeOffset validFrom) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(validFrom, London).Date);

    /// <summary>
    /// Converts an agreement valid-to instant to an inclusive local end date when <paramref name="validTo"/> is exclusive.
    /// </summary>
    public static DateOnly? AgreementLocalEndInclusive(DateTimeOffset? validTo) =>
        validTo is { } end
            ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(end, London).Date).AddDays(-1)
            : null;
}
