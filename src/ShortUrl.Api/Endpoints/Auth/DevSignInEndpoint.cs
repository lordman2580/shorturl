using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Enums;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Api.Endpoints.Auth;

/// <summary>
/// POST /auth/dev/sign-in — issues a fresh access + refresh JWT pair for a
/// caller-supplied demo user. <b>Development environment by default</b>: in any
/// other ASPNETCORE_ENVIRONMENT the endpoint refuses with 404 so the route
/// doesn't even leak its existence — unless <see cref="AuthOptions.AllowDevSignIn"/>
/// is enabled (Production opts in for the seeded `subject="demo"` user button).
///
/// Use case: the frontend "demo user" sign-in tab and end-to-end testing
/// without having to round-trip through real Google OAuth. Each call mints
/// a brand-new token (the user-row gets upserted, refresh token is fresh).
///
/// Body: <c>{ "userId": "jl", "displayName": "Jamie Lin", "email": "jamie@sh.rt", "role": "free_user" }</c>.
/// </summary>
public sealed class DevSignInEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/dev/sign-in", Handle)
           .WithName("DevSignIn")
           .AllowAnonymous();
    }

    public sealed record DevSignInCommand(
        string UserId,
        string? DisplayName,
        string? Email,
        string? Role);

    public sealed record DevSignInResult(
        string AccessToken,
        DateTimeOffset ExpiresAt,
        string Role,
        string RefreshToken,
        DateTimeOffset RefreshTokenExpiresAt,
        Guid UserSubject,
        string UserEmail);

    private static async Task<IResult> Handle(
        DevSignInCommand command,
        IHostEnvironment env,
        IOptions<AuthOptions> authOptions,
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IJwtTokenGenerator jwt,
        CancellationToken ct)
    {
        // Development-only by default; Production opts in via Auth:AllowDevSignIn
        // so the seeded demo user (`subject="demo"`) sign-in button works.
        if (!env.IsDevelopment() && !authOptions.Value.AllowDevSignIn)
        {
            return Results.NotFound();
        }

        if (command is null || string.IsNullOrWhiteSpace(command.UserId))
        {
            return Results.Problem(
                statusCode: 400,
                title: "Auth.DevSignIn.MissingUserId",
                detail: "userId is required");
        }

        var role = ParseRole(command.Role);

        // Upsert keyed by (provider="dev", subject=userId). Repeated calls return
        // the same user but each call issues a fresh refresh token below.
        var user = await users.UpsertAsync(
            provider: "dev",
            subject: command.UserId,
            email: command.Email,
            defaultRole: role,
            ct).ConfigureAwait(false);

        UserRole resolvedRole;
        try
        {
            resolvedRole = RoleConstants.FromId(user.RoleId);
        }
        catch (ArgumentException)
        {
            return Results.Problem(
                statusCode: 500,
                title: "Auth.UnknownRole",
                detail: "User role unrecognized.");
        }

        var access = jwt.Generate(user.Id, user.Email, resolvedRole);
        var refresh = await refreshTokens.IssueAsync(user.Id, ct).ConfigureAwait(false);

        return Results.Ok(new DevSignInResult(
            AccessToken: access.AccessToken,
            ExpiresAt: access.ExpiresAt,
            Role: RoleConstants.NameOf(resolvedRole),
            RefreshToken: refresh.PlainToken,
            RefreshTokenExpiresAt: refresh.ExpiresAt,
            UserSubject: user.Id,
            UserEmail: user.Email ?? string.Empty));
    }

    private static UserRole ParseRole(string? role) => role?.ToLowerInvariant() switch
    {
        "admin" => UserRole.Admin,
        "paid_user" or "paid" => UserRole.PaidUser,
        _ => UserRole.FreeUser,
    };
}
