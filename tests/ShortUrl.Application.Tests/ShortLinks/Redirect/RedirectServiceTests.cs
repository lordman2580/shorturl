using NSubstitute;
using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Messaging;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Application.Common;
using ShortUrl.Application.ShortLinks.Redirect;
using ShortUrl.Domain.Entities;

namespace ShortUrl.Application.Tests.ShortLinks.Redirect;

public class RedirectServiceTests
{
    private readonly IShortLinkCache _cache = Substitute.For<IShortLinkCache>();
    private readonly IShortLinkRepository _links = Substitute.For<IShortLinkRepository>();
    private readonly IClickEventQueue _clicks = Substitute.For<IClickEventQueue>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    private RedirectService Build()
    {
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 4, 26, 10, 0, 0, TimeSpan.Zero));
        return new RedirectService(_cache, _links, _clicks, _clock);
    }

    [Fact]
    public async Task CacheHit_Returns_Url_AndEnqueuesClick()
    {
        var svc = Build();
        var fk = Guid.NewGuid();
        _cache.GetAsync("abc", Arg.Any<CancellationToken>())
            .Returns(new CachedShortLink(fk, "https://example.com"));

        var result = await svc.ResolveAsync("abc", "1.2.3.4", "ua", default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.OriginalUrl.Should().Be("https://example.com");
        _clicks.Received(1).TryEnqueue(Arg.Is<ClickEvent>(e => e.ShortLinkId == fk));
        await _links.DidNotReceive().GetByCodeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CacheMiss_DbHit_PrimesCache_AndReturnsUrl()
    {
        var svc = Build();
        var entity = new ShortLink
        {
            Id = Guid.NewGuid(),
            Code = "abc",
            OriginalUrl = "https://example.com"
        };
        _cache.GetAsync("abc", Arg.Any<CancellationToken>()).Returns((CachedShortLink?)null);
        _links.GetByCodeAsync("abc", Arg.Any<CancellationToken>()).Returns(entity);

        var result = await svc.ResolveAsync("abc", null, null, default);

        result.IsSuccess.Should().BeTrue();
        await _cache.Received(1).SetAsync("abc", Arg.Any<CachedShortLink>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UnknownCode_Returns_NotFound()
    {
        var svc = Build();
        _cache.GetAsync("nope", Arg.Any<CancellationToken>()).Returns((CachedShortLink?)null);
        _links.GetByCodeAsync("nope", Arg.Any<CancellationToken>()).Returns((ShortLink?)null);

        var result = await svc.ResolveAsync("nope", null, null, default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task ExpiredLink_Returns_NotFound()
    {
        var svc = Build();
        var entity = new ShortLink
        {
            Id = Guid.NewGuid(),
            Code = "old",
            OriginalUrl = "https://example.com",
            ExpiresAt = new DateTimeOffset(2026, 4, 25, 0, 0, 0, TimeSpan.Zero)
        };
        _cache.GetAsync("old", Arg.Any<CancellationToken>()).Returns((CachedShortLink?)null);
        _links.GetByCodeAsync("old", Arg.Any<CancellationToken>()).Returns(entity);

        var result = await svc.ResolveAsync("old", null, null, default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("ShortLink.Expired");
    }
}
