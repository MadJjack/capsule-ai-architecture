namespace CapsuleDemo.Shared.Kernel;

/// <summary>
/// Represents the outcome of an operation — either success with a value, or failure with errors.
/// Capsule handlers return Result&lt;T&gt; instead of throwing for expected business failures.
/// </summary>
public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public IReadOnlyList<string> Errors { get; }

    private Result(T value)
    {
        IsSuccess = true;
        Value = value;
        Errors = [];
    }

    private Result(IReadOnlyList<string> errors)
    {
        IsSuccess = false;
        Errors = errors;
    }

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(params string[] errors) => new(errors);
    public static Result<T> Failure(IReadOnlyList<string> errors) => new(errors);
}
