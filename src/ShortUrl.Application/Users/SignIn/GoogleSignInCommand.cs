namespace ShortUrl.Application.Users.SignIn;

public sealed record GoogleSignInCommand(string Subject, string? Email);
