namespace Octopus.TariffAnalyser.AgilePeriodCost.Errors;

/// <summary>
/// Classifies application failures returned to the Blazor host (FR-022, constitution VII).
/// </summary>
public enum AgilePeriodCostErrorKind
{
    /// <summary>Authentication or authorisation failed; the customer may retry.</summary>
    AccessDenied,

    /// <summary>The Octopus APIs are temporarily unavailable; the customer may retry.</summary>
    SupplierUnavailable,

    /// <summary>The meter is not eligible for Agile import costing (FR-014).</summary>
    NotAgileImport,

    /// <summary>Gas or export meter selected (FR-020).</summary>
    WrongMeterKind,

    /// <summary>More than one electricity agreement overlaps the period (FR-013).</summary>
    AgreementOverlap,

    /// <summary>Analysis period dates are invalid (FR-002).</summary>
    InvalidPeriod,

    /// <summary>Unexpected failure; safe generic message only (FR-022).</summary>
    Unexpected,
}
