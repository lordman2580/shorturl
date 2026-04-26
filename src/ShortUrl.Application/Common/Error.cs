namespace ShortUrl.Application.Common;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Forbidden,
    Unauthorized,
    RateLimited,
    Unexpected
}

public sealed record Error(string Code, string Message, ErrorType Type)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Unexpected);

    public static Error Validation(string code, string msg) => new(code, msg, ErrorType.Validation);
    public static Error NotFound(string code, string msg) => new(code, msg, ErrorType.NotFound);
    public static Error Conflict(string code, string msg) => new(code, msg, ErrorType.Conflict);
    public static Error Forbidden(string code, string msg) => new(code, msg, ErrorType.Forbidden);
    public static Error Unauthorized(string code, string msg) => new(code, msg, ErrorType.Unauthorized);
    public static Error RateLimited(string code, string msg) => new(code, msg, ErrorType.RateLimited);
    public static Error Unexpected(string code, string msg) => new(code, msg, ErrorType.Unexpected);
}
