using NSubstitute;
using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Common;
using ShortUrl.Application.ShortLinks.Delete;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Tests.ShortLinks.Delete;

public class DeleteShortLinkServiceTests
{
    private readonly IShortLinkRepository _links = Substitute.For<IShortLinkRepository>();
    private readonly IShortLinkCache _cache = Substitute.For<IShortLinkCache>();
    private readonly ICurrentUserContext _ctx = Substitute.For<ICurrentUserContext>();

    private DeleteShortLinkService Build() => new(_links, _cache, _ctx);

    private void StubAuth(Guid? userId, UserRole? role)
    {
        _ctx.UserId.Returns(userId);
        _ctx.Role.Returns(role);
        _ctx.IsAuthenticated.Returns(userId.HasValue);
        _ctx.IsAdmin.Returns(role == UserRole.Admin);
    }

    [Fact]
    public async Task Anonymous_Returns_Unauthorized()
    {
        StubAuth(null, null);
        var result = await Build().DeleteAsync("abc", default);
        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task Owner_Deletes_Successfully()
    {
        var caller = Guid.NewGuid();
        StubAuth(caller, UserRole.FreeUser);
        _links.GetByCodeAsync("abc", Arg.Any<CancellationToken>())
            .Returns(new ShortLink { Code = "abc", OriginalUrl = "https://x.com", OwnerId = caller });
        _links.DeleteAsync("abc", Arg.Any<CancellationToken>()).Returns(true);

        var result = await Build().DeleteAsync("abc", default);

        result.IsSuccess.Should().BeTrue();
        await _cache.Received(1).RemoveAsync("abc", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Admin_DeletesAnotherUsersLink()
    {
        StubAuth(Guid.NewGuid(), UserRole.Admin);
        _links.GetByCodeAsync("abc", Arg.Any<CancellationToken>())
            .Returns(new ShortLink { Code = "abc", OriginalUrl = "https://x.com", OwnerId = Guid.NewGuid() });
        _links.DeleteAsync("abc", Arg.Any<CancellationToken>()).Returns(true);

        var result = await Build().DeleteAsync("abc", default);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task NonOwner_NonAdmin_Returns_Forbidden()
    {
        StubAuth(Guid.NewGuid(), UserRole.FreeUser);
        _links.GetByCodeAsync("abc", Arg.Any<CancellationToken>())
            .Returns(new ShortLink { Code = "abc", OriginalUrl = "https://x.com", OwnerId = Guid.NewGuid() });

        var result = await Build().DeleteAsync("abc", default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Forbidden);
        await _links.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UnknownCode_Returns_NotFound()
    {
        StubAuth(Guid.NewGuid(), UserRole.FreeUser);
        _links.GetByCodeAsync("nope", Arg.Any<CancellationToken>()).Returns((ShortLink?)null);

        var result = await Build().DeleteAsync("nope", default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }
}
