using ShortUrl.Application.Common;

namespace ShortUrl.Application.Users.SignIn;

public interface IGoogleSignInService
{
    Task<Result<GoogleSignInResult>> HandleAsync(GoogleSignInCommand command, CancellationToken ct);
}
