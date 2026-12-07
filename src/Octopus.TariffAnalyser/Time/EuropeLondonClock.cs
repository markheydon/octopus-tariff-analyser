namespace Octopus.TariffAnalyser.Time;

/// <summary>
/// Europe/London calendar dates for request-form rules (FR-021).
/// </summary>
public static class EuropeLondonClock
{
    private static readonly TimeZoneInfo London =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    /// <summary>
    /// Today's date in Europe/London.
    /// </summary>
    public static DateOnly Today =>
        ToLondonDate(DateTimeOffset.UtcNow);

    /// <summary>
    /// Converts an instant to a Europe/London <see cref="DateOnly"/>.
    /// </summary>
    public static DateOnly ToLondonDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, London).Date);
}