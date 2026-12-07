using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// Selectable local dates for the request form after rates and agreement rules (FR-021).
/// </summary>
public sealed class ReportDateBounds
{
    private readonly HashSet<DateOnly> _selectableDays = [];

    /// <summary>
    /// Initializes bounds from per-day rate completeness inside Agile segments.
    /// </summary>
    public ReportDateBounds(
        ImportMeter meter,
        IReadOnlyList<AgileAgreementDateSegment> agileSegments,
        IReadOnlyDictionary<DateOnly, bool> ratesCompleteByDate,
        DateOnly londonToday)
    {
        ArgumentNullException.ThrowIfNull(meter);
        ArgumentNullException.ThrowIfNull(agileSegments);
        ArgumentNullException.ThrowIfNull(ratesCompleteByDate);

        Meter = meter;
        AgileSegments = agileSegments;
        LondonToday = londonToday;

        foreach (var (date, complete) in ratesCompleteByDate)
        {
            if (date > londonToday)
            {
                continue;
            }

            if (complete && AgileAgreementSegments.ContainsDate(date, agileSegments))
            {
                _selectableDays.Add(date);
            }
        }

        LatestSelectableEnd = _selectableDays.Count == 0 ? null : _selectableDays.Max();
    }

    /// <summary>
    /// Meter the bounds apply to.
    /// </summary>
    public ImportMeter Meter { get; }

    /// <summary>
    /// Agile import agreement segments on the meter.
    /// </summary>
    public IReadOnlyList<AgileAgreementDateSegment> AgileSegments { get; }

    /// <summary>
    /// Europe/London today when bounds were built.
    /// </summary>
    public DateOnly LondonToday { get; }

    /// <summary>
    /// Latest local date that is inside an Agile segment and fully published.
    /// </summary>
    public DateOnly? LatestSelectableEnd { get; }

    /// <summary>
    /// Returns whether the day may be chosen in the date control.
    /// </summary>
    public bool IsSelectable(DateOnly date) => _selectableDays.Contains(date);

    /// <summary>
    /// Returns whether every day in the inclusive range is selectable.
    /// </summary>
    public bool AllDaysSelectable(DateOnly start, DateOnly end)
    {
        if (end < start)
        {
            return false;
        }

        for (var date = start; date <= end; date = date.AddDays(1))
        {
            if (!IsSelectable(date))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Returns whether the inclusive range lies in a single Agile import agreement.
    /// </summary>
    public bool IsSingleAgreementRange(DateOnly start, DateOnly end) =>
        AgreementScopeValidator.TryResolveSingleAgileAgreement(
            Meter,
            start,
            end,
            out _,
            out _);

    /// <summary>
    /// Merges per-day completeness from unit rates for one agreement tariff across a span.
    /// </summary>
    public static IReadOnlyDictionary<DateOnly, bool> RatesCompleteByDate(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<TariffCharge> unitRates)
    {
        var days = AgreementDayBuilder.Build(startDate, endDate, unitRates, []);
        return days.ToDictionary(d => d.Date, d => d.RatesComplete);
    }
}