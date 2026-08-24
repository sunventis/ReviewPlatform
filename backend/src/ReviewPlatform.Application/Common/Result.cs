namespace ReviewPlatform.Application.Common;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Forbidden,
    Unauthorized,
    Failure
}

public sealed record Error(string Code, string Message, ErrorType Type,
    IReadOnlyDictionary<string, string[]>? ValidationErrors = null);

public readonly record struct Result<T>(T? Value, Error? Error)
{
    public bool IsSuccess => Error is null;

    public static Result<T> Success(T value) => new(value, null);
    public static Result<T> Failure(Error error) => new(default, error);
}
