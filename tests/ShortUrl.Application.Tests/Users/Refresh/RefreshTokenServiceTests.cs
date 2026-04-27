using NSubstitute;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Common;
using ShortUrl.Application.Users.Refresh;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Tests.Users.Refresh;

public class RefreshTokenServiceTests
{
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly IJwtTokenGenerator _jwt = Substitute.For<IJwtTokenGenerator>();

    private RefreshTokenService Build() => new(_refreshTokens, _jwt);

    [Fact]
    public async Task EmptyToken_ReturnsUnauthorized()
    {
        var result = await Build().HandleAsync(new RefreshTokenCommand(string.Empty), default);
        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Code.Should().Be("Auth.RefreshTokenMissing");
    }

    [Fact]
    public async Task UnknownToken_ReturnsUnauthorized()
    {
        _refreshTokens.ValidateAndRotateAsync("bad-token", Arg.Any<CancellationToken>())
            .Returns((RefreshRotationResult?)null);

        var result = await Build().HandleAsync(new RefreshTokenCommand("bad-token"), default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Auth.RefreshTokenInvalid");
    }

    [Fact]
    public async Task ValidToken_ReturnsNewAccessAndRefresh()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Provider = "google",
            Subject = "subj-1",
            Email = "x@y.com",
            RoleId = RoleConstants.FreeUserId
        };
        var newRefresh = new IssuedRefreshToken("rotated-plain", DateTimeOffset.UtcNow.AddDays(30));

        _refreshTokens.ValidateAndRotateAsync("good-token", Arg.Any<CancellationToken>())
            .Returns(new RefreshRotationResult(user, newRefresh));
        _jwt.Generate(userId, "x@y.com", UserRole.FreeUser)
            .Returns(new JwtTokenResult("new-access-jwt", DateTimeOffset.UtcNow.AddMinutes(15)));

        var result = await Build().HandleAsync(new RefreshTokenCommand("good-token"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.AccessToken.Should().Be("new-access-jwt");
        result.Value!.RefreshToken.Should().Be("rotated-plain");
        result.Value!.Role.Should().Be(RoleConstants.FreeUserName);
    }
}
