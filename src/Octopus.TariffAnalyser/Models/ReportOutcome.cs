namespace Octopus.TariffAnalyser.Models;

/// <summary>
/// Terminal or interactive outcome for a single period cost run.
/// </summary>
public enum ReportOutcome
{
    /// <summary>The customer must choose an account from the linked list.</summary>
    ChooseAccount,

    /// <summary>The customer must choose an import meter from the list.</summary>
    ChooseMeter,

    /// <summary>The requested date range is invalid (for example end before start).</summary>
    RejectedRange,

    /// <summary>More than one agreement overlaps the period.</summary>
    MultipleAgreements,

    /// <summary>No single Agile import agreement covers the period.</summary>
    NotAgile,

    /// <summary>No accounts are linked to the API key.</summary>
    NoAccounts,

    /// <summary>No import electricity meters were found.</summary>
    NoImportMeter,

    /// <summary>No account or meter with an Agile import agreement can be selected.</summary>
    NoAgileImportAgreement,

    /// <summary>Rates are not fully published for every day in the range.</summary>
    UnpublishedRates,

    /// <summary>Every expected slot is unmatched; no period total is shown.</summary>
    NoPricedHalfHour,

    /// <summary>At least one slot is priced and at least one is unmatched.</summary>
    Incomplete,

    /// <summary>Every expected slot is priced.</summary>
    Complete,

    /// <summary>The Octopus API or SDK failed (for example 401 or network error).</summary>
    ApiFailure,
}

/// <summary>
/// Coverage of priced half-hour slots within the requested range.
/// </summary>
public enum PeriodCoverage
{
    /// <summary>Every expected slot in the range was priced.</summary>
    Complete,

    /// <summary>Some slots were priced and some were unmatched.</summary>
    Incomplete,
}
