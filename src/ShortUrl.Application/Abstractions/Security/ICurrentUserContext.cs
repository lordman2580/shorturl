using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Abstractions.Security;

public interface ICurrentUserContext
{
    Guid? UserId { get; }
    UserRole? Role { get; }
    string? Email { get; }
    bool IsAuthenticated => UserId.HasValue;
    bool IsAdmin => Role == UserRole.Admin;
}
