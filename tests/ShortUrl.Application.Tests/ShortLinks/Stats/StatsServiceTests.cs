using NSubstitute;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Application.Common;
using ShortUrl.Application.ShortLinks.Stats;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Tests.ShortLinks.Stats;

public class StatsServiceTests
{
    private readonly IShortLinkRepository _links = Substitute.For<IShortLinkRepository>();
    private readonly IClickEventRepository _clicks = Substitute.For<IClickEventRepository>();
    private readonly ICurrentUserContext _ctx = Substitute.For<ICurrentUserContext>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    private StatsService Build()
    {
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 4, 26, 10, 0, 0, TimeSpan.Zero));
        return new StatsService(_links, _clicks, _ctx, _clock);
    }

    private void StubAuth(Guid? userId, UserRole? role)
    {
        _ctx.UserId.Returns(userId);
        _ctx.Role.Returns(role);
        _ctx.IsAuthenticated.Returns(userId.HasValue);
        _ctx.IsAdmin.Returns(role == UserRole.Admin);
    }

    [Fact]
    public async Task NotAuthenticated_Returns_Unauthorized()
    {
        var svc = Build();
        StubAuth(null, null);

        var result = await svc.GetAsync("abc", default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task NonOwner_NonAdmin_Returns_Forbidden()
    {
        var svc = Build();
        var caller = Guid.NewGuid();
        var owner = Guid.NewGuid();
        StubAuth(caller, UserRole.FreeUser);
        _links.GetByCodeAsync("abc", Arg.Any<CancellationToken>())
            .Returns(new ShortLink { Code = "abc", OriginalUrl = "https://x.com", OwnerId = owner });

        var result = await svc.GetAsync("abc", default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Forbidden);
    }

    [Fact]
    public async Task Admin_Bypasses_Owner_Check()
    {
        var svc = Build();
        StubAuth(Guid.NewGuid(), UserRole.Admin);
        _links.GetByCodeAsync("abc", Arg.Any<CancellationToken>())
            .Returns(new ShortLink { Code = "abc", OriginalUrl = "https://x.com", OwnerId = Guid.NewGuid() });
        _clicks.CountByShortLinkAsync(default, default, default).ReturnsForAnyArgs(0);

        var result = await svc.GetAsync("abc", default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Code.Should().Be("abc");
    }

    [Fact]
    public async Task Owner_GetsStats_WithSequentialQueries()
    {
        var svc = Build();
        var caller = Guid.NewGuid();
        StubAuth(caller, UserRole.FreeUser);
        var entity = new ShortLink { Id = Guid.NewGuid(), Code = "abc", OriginalUrl = "https://x.com", OwnerId = caller };
        _links.GetByCodeAsync("abc", Arg.Any<CancellationToken>()).Returns(entity);
        _clicks.CountByShortLinkAsync(entity.Id, Arg.Is<DateTimeOffset>(d => d == DateTimeOffset.MinValue), Arg.Any<CancellationToken>())
            .Returns(42);
        _clicks.CountByShortLinkAsync(entity.Id, Arg.Is<DateTimeOffset>(d => d > DateTimeOffset.MinValue), Arg.Any<CancellationToken>())
            .Returns(7);

        var result = await svc.GetAsync("abc", default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.TotalClicks.Should().Be(42);
        result.Value!.LastHourClicks.Should().Be(7);
    }
}
