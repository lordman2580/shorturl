namespace ShortUrl.Application.Users.SignIn;

public sealed record GoogleSignInResult(string AccessToken, DateTimeOffset ExpiresAt, string Role);
