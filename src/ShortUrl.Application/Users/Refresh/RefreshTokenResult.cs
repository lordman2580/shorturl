namespace ShortUrl.Application.Users.Refresh;

public sealed record RefreshTokenResult(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string Role,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
