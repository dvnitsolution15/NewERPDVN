namespace DVN.EOS.SharedKernel.Application;

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string? Error { get; }
    public string? ErrorCode { get; }

    protected Result(bool isSuccess, string? error, string? errorCode)
    {
        IsSuccess = isSuccess;
        Error = error;
        ErrorCode = errorCode;
    }

    public static Result Success() => new(true, null, null);
    public static Result Failure(string error, string? errorCode = null) => new(false, error, errorCode);
    public static Result NotFound(string entity, object id) =>
        new(false, $"{entity} with id '{id}' was not found.", "NOT_FOUND");
    public static Result Forbidden(string? message = null) =>
        new(false, message ?? "You do not have permission to perform this action.", "FORBIDDEN");
    public static Result Conflict(string message) => new(false, message, "CONFLICT");
    public static Result BusinessRuleViolation(string message) => new(false, message, "BUSINESS_RULE");
}

public class Result<TValue> : Result
{
    private readonly TValue? _value;

    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access Value of a failed Result.");

    protected Result(bool isSuccess, TValue? value, string? error, string? errorCode)
        : base(isSuccess, error, errorCode)
    {
        _value = value;
    }

    public static Result<TValue> Success(TValue value) => new(true, value, null, null);
    public new static Result<TValue> Failure(string error, string? errorCode = null) =>
        new(false, default, error, errorCode);
    public new static Result<TValue> NotFound(string entity, object id) =>
        new(false, default, $"{entity} with id '{id}' was not found.", "NOT_FOUND");
    public new static Result<TValue> Forbidden(string? message = null) =>
        new(false, default, message ?? "You do not have permission to perform this action.", "FORBIDDEN");
    public new static Result<TValue> Conflict(string message) => new(false, default, message, "CONFLICT");
    public new static Result<TValue> BusinessRuleViolation(string message) =>
        new(false, default, message, "BUSINESS_RULE");

    public static implicit operator Result<TValue>(TValue value) => Success(value);
}
