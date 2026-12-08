namespace Octopus.TariffAnalyser.AgilePeriodCost.Errors;

/// <summary>
/// User-safe failure detail for <see cref="Result{T}"/> (no secrets, FR-022).
/// </summary>
public sealed class AgilePeriodCostError
{
    /// <summary>
    /// Creates an error for callers.
    /// </summary>
    /// <param name="kind">Failure classification.</param>
    /// <param name="message">Plain-language message for the household UI.</param>
    /// <param name="canRetry">When true, the UI may offer retry.</param>
    public AgilePeriodCostError(AgilePeriodCostErrorKind kind, string message, bool canRetry)
    {
        Kind = kind;
        Message = message;
        CanRetry = canRetry;
    }

    /// <summary>Gets the failure classification.</summary>
    public AgilePeriodCostErrorKind Kind { get; }

    /// <summary>Gets the user-visible message.</summary>
    public string Message { get; }

    /// <summary>Gets whether the customer can try again.</summary>
    public bool CanRetry { get; }
}
