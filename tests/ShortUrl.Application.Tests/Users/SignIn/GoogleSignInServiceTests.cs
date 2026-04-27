using NSubstitute;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Common;
using ShortUrl.Application.Users.SignIn;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Tests.Users.SignIn;

public class GoogleSignInServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly IJwtTokenGenerator _jwt = Substitute.For<IJwtTokenGenerator>();

    public GoogleSignInServiceTests()
    {
        _refreshTokens.IssueAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(new IssuedRefreshToken("refresh-plain", DateTimeOffset.UtcNow.AddDays(30)));
    }

    private GoogleSignInService Build() => new(_users, _refreshTokens, _jwt);

    [Fact]
    public async Task EmptySubject_Returns_Unauthorized()
    {
        var result = await Build().HandleAsync(new GoogleSignInCommand(string.Empty, "x@y.com"), default);
        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task FirstSignIn_DefaultsToFreeUser_ReturnsToken()
    {
        var userId = Guid.NewGuid();
        _users.UpsertAsync("google", "subj-1", "x@y.com", UserRole.FreeUser, Arg.Any<CancellationToken>())
            .Returns(new User
            {
                Id = userId,
                Provider = "google",
                Subject = "subj-1",
                Email = "x@y.com",
                RoleId = RoleConstants.FreeUserId
            });
        _jwt.Generate(userId, "x@y.com", UserRole.FreeUser)
            .Returns(new JwtTokenResult("the-jwt", DateTimeOffset.UtcNow.AddHours(1)));

        var result = await Build().HandleAsync(new GoogleSignInCommand("subj-1", "x@y.com"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.AccessToken.Should().Be("the-jwt");
        result.Value!.Role.Should().Be(RoleConstants.FreeUserName);
    }

    [Fact]
    public async Task ExistingAdmin_KeepsAdminRoleOnReSignIn()
    {
        var userId = Guid.NewGuid();
        _users.UpsertAsync("google", "subj-admin", null, UserRole.FreeUser, Arg.Any<CancellationToken>())
            .Returns(new User
            {
                Id = userId,
                Provider = "google",
                Subject = "subj-admin",
                RoleId = RoleConstants.AdminId
            });
        _jwt.Generate(userId, null, UserRole.Admin)
            .Returns(new JwtTokenResult("admin-jwt", DateTimeOffset.UtcNow.AddHours(1)));

        var result = await Build().HandleAsync(new GoogleSignInCommand("subj-admin", null), default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Role.Should().Be(RoleConstants.AdminName);
    }
}
