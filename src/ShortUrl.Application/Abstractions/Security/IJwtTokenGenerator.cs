using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Abstractions.Security;

public sealed record JwtTokenResult(string AccessToken, DateTimeOffset ExpiresAt);

public interface IJwtTokenGenerator
{
    JwtTokenResult Generate(Guid userId, string? email, UserRole role);
}
