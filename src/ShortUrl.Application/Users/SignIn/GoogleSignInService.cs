using ShortUrl.Application.Common;

namespace ShortUrl.Application.Users.SignIn;

public sealed class GoogleSignInService : IGoogleSignInService
{
    public Task<Result<GoogleSignInResult>> HandleAsync(GoogleSignInCommand command, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
