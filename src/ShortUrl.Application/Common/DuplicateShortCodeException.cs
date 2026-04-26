namespace ShortUrl.Application.Common;

/// <summary>
/// Thrown by repository implementations when a short_code uniqueness constraint
/// is violated. Service layer catches and converts to a Result.Conflict.
/// </summary>
#pragma warning disable CA1032 // standard exception ctors not needed; Code is required
public sealed class DuplicateShortCodeException : Exception
#pragma warning restore CA1032
{
    public string Code { get; }

    public DuplicateShortCodeException(string code)
        : base($"Short code already exists: {code}")
    {
        Code = code;
    }

    public DuplicateShortCodeException(string code, Exception inner)
        : base($"Short code already exists: {code}", inner)
    {
        Code = code;
    }
}
