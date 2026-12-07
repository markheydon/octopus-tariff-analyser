using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Tariffs;
using Octopus.TariffAnalyser.Time;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// Local calendar spans for Agile import agreements on one meter.
/// </summary>
public sealed record AgileAgreementDateSegment(DateOnly Start, DateOnly End);

/// <summary>
/// Builds local date segments for Agile import agreements.
/// </summary>
public static class AgileAgreementSegments
{
    /// <summary>
    /// Returns ordered inclusive local date spans for Agile import agreements on the meter.
    /// </summary>
    public static IReadOnlyList<AgileAgreementDateSegment> Build(ImportMeter meter)
    {
        var segments = new List<AgileAgreementDateSegment>();
        foreach (var agreement in meter.Agreements)
        {
            if (!IsAgileImport(agreement))
            {
                continue;
            }

            var start = EuropeLondonClock.ToLondonDate(agreement.ValidFrom);
            var end = agreement.ValidTo is { } validTo
                ? EuropeLondonClock.ToLondonDate(validTo).AddDays(-1)
                : DateOnly.MaxValue;
            segments.Add(new AgileAgreementDateSegment(start, end));
        }

        return segments.OrderBy(s => s.Start).ToList();
    }

    /// <summary>
    /// Returns whether <paramref name="date"/> lies in any Agile segment.
    /// </summary>
    public static bool ContainsDate(DateOnly date, IReadOnlyList<AgileAgreementDateSegment> segments) =>
        segments.Any(s => date >= s.Start && date <= s.End);

    /// <summary>
    /// Returns the Agile segment containing <paramref name="date"/>, if any.
    /// </summary>
    public static AgileAgreementDateSegment? SegmentContaining(
        DateOnly date,
        IReadOnlyList<AgileAgreementDateSegment> segments) =>
        segments.FirstOrDefault(s => date >= s.Start && date <= s.End);

    private static bool IsAgileImport(MeterAgreement agreement)
    {
        if (agreement.ParsedTariffCode is { } parsed)
        {
            return AgileTariffRules.IsAgileImport(parsed);
        }

        return AgileTariffRules.TryIsAgileImport(agreement.TariffCode, out _);
    }
}