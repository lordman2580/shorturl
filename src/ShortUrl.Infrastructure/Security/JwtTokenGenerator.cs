using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Enums;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.Security;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly AuthOptions _opts;
    private readonly IDateTimeProvider _clock;
    private readonly SigningCredentials _signing;

    public JwtTokenGenerator(IOptions<AuthOptions> opts, IDateTimeProvider clock)
    {
        _opts = opts.Value;
        _clock = clock;

        var keyBytes = TryFromBase64(_opts.SigningKey)
                       ?? Encoding.UTF8.GetBytes(_opts.SigningKey);
        var key = new SymmetricSecurityKey(keyBytes);
        _signing = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }

    public JwtTokenResult Generate(Guid userId, string? email, UserRole role)
    {
        var now = _clock.UtcNow;
        var expires = now.AddSeconds(_opts.AccessTokenLifetimeSeconds);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, RoleConstants.NameOf(role)),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        if (!string.IsNullOrEmpty(email))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, email));
        }

        var token = new JwtSecurityToken(
            issuer: _opts.Issuer,
            audience: _opts.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: _signing);

        var jwt = new JwtSecurityTokenHandler().WriteToken(token);
        return new JwtTokenResult(jwt, expires);
    }

    private static byte[]? TryFromBase64(string s)
    {
        try { return Convert.FromBase64String(s); }
        catch (FormatException) { return null; }
    }
}
