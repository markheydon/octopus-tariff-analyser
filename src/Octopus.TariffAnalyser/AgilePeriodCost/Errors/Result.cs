using System.Diagnostics.CodeAnalysis;

namespace Octopus.TariffAnalyser.AgilePeriodCost.Errors;

/// <summary>
/// Discriminated success or failure for application operations (constitution VII).
/// </summary>
/// <typeparam name="T">Success payload type.</typeparam>
public readonly struct Result<T>
{
    private Result(T value)
    {
        IsSuccess = true;
        Value = value;
        Error = null;
    }

    private Result(AgilePeriodCostError error)
    {
        IsSuccess = false;
        Value = default;
        Error = error;
    }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>Gets the success value when <see cref="IsSuccess"/> is true.</summary>
    public T? Value { get; }

    /// <summary>Gets the failure when <see cref="IsSuccess"/> is false.</summary>
    public AgilePeriodCostError? Error { get; }

    /// <summary>Creates a success result.</summary>
    [SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Application contract factory methods.")]
    public static Result<T> Success(T value) => new(value);

    /// <summary>Creates a failure result.</summary>
    [SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Application contract factory methods.")]
    public static Result<T> Failure(AgilePeriodCostError error) => new(error);
}
