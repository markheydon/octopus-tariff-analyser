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
    /// <param name="retryStep">Step to re-run when <paramref name="canRetry"/> is true.</param>
    /// <param name="useNeutralAccessWording">When true, use neutral access copy without API or key labels (FR-022).</param>
    public AgilePeriodCostError(
        AgilePeriodCostErrorKind kind,
        string message,
        bool canRetry,
        PreparationRetryStep? retryStep = null,
        bool useNeutralAccessWording = false)
    {
        Kind = kind;
        Message = message;
        CanRetry = canRetry;
        RetryStep = retryStep;
        UseNeutralAccessWording = useNeutralAccessWording;
    }

    /// <summary>Gets the failure classification.</summary>
    public AgilePeriodCostErrorKind Kind { get; }

    /// <summary>Gets the user-visible message.</summary>
    public string Message { get; }

    /// <summary>Gets whether the customer can try again.</summary>
    public bool CanRetry { get; }

    /// <summary>Gets which preparation step to retry when <see cref="CanRetry"/> is true.</summary>
    public PreparationRetryStep? RetryStep { get; }

    /// <summary>Gets whether copy must avoid API or key labels (FR-022).</summary>
    public bool UseNeutralAccessWording { get; }

    /// <summary>Returns a copy with the retry step set.</summary>
    public AgilePeriodCostError WithRetryStep(PreparationRetryStep step) =>
        new(Kind, Message, CanRetry, step, UseNeutralAccessWording);
}
