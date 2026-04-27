namespace ShortUrl.Application.Users.SignIn;

public sealed record GoogleSignInResult(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string Role,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
