namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Period shortcut kinds (FR-003a).
/// </summary>
public enum PresetKind
{
    /// <summary>Seven inclusive UK days ending on the effective end date.</summary>
    Last7Days,

    /// <summary>Thirty inclusive UK days ending on the effective end date.</summary>
    Last30Days,

    /// <summary>Current UK Monday through Sunday, clipped to yesterday.</summary>
    ThisWeek,

    /// <summary>Previous UK Monday through Sunday.</summary>
    LastWeek,

    /// <summary>First day of the current UK month through the effective end date.</summary>
    ThisMonth,

    /// <summary>Full previous UK calendar month.</summary>
    LastMonth,
}
