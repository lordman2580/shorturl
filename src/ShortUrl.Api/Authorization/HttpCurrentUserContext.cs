using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Api.Authorization;

public sealed class HttpCurrentUserContext : ICurrentUserContext
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentUserContext(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public Guid? UserId
    {
        get
        {
            var sub = ClaimValue(JwtRegisteredClaimNames.Sub) ?? ClaimValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(sub, out var id) ? id : null;
        }
    }

    public UserRole? Role
    {
        get
        {
            var name = ClaimValue(ClaimTypes.Role) ?? ClaimValue("role");
            if (string.IsNullOrEmpty(name)) return null;
            try { return RoleConstants.FromName(name); }
            catch (ArgumentException) { return null; }
        }
    }

    public string? Email => ClaimValue(JwtRegisteredClaimNames.Email) ?? ClaimValue(ClaimTypes.Email);

    private string? ClaimValue(string claimType)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true) return null;
        return user.FindFirst(claimType)?.Value;
    }
}
