namespace Octopus.TariffAnalyser.AgilePeriodCost.Errors;

/// <summary>
/// Preparation step for FR-022 step-scoped <c>Try again</c>.
/// </summary>
public enum PreparationRetryStep
{
    /// <summary>Account list load.</summary>
    AccountList,

    /// <summary>Meter list load for the selected account.</summary>
    MeterList,

    /// <summary>Period cost for the current account, meter, and dates.</summary>
    PeriodCost,
}
