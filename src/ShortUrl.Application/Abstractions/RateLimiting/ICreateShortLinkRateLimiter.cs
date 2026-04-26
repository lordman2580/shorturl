using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Abstractions.RateLimiting;

public sealed record RateLimitResult(bool Allowed, TimeSpan? RetryAfter);

/// <summary>
/// Role-based rate limit for POST /api/links.
/// - Admin: bypass (always allowed)
/// - PaidUser: 1 per 5 minutes (per user)
/// - FreeUser: 1 per hour (per user)
/// - Anonymous: 1 per hour (per IP)
/// State must live in Redis so multi-instance deployments stay consistent.
/// </summary>
public interface ICreateShortLinkRateLimiter
{
    Task<RateLimitResult> CheckAndConsumeAsync(
        Guid? userId,
        UserRole? role,
        string? clientIp,
        CancellationToken ct);
}
