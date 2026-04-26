using NSubstitute;
using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Abstractions.ShortCodeGenerator;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Application.Common;
using ShortUrl.Application.ShortLinks.Create;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.ValueObjects;

namespace ShortUrl.Application.Tests.ShortLinks.Create;

public class CreateShortLinkServiceTests
{
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IShortLinkRepository _links = Substitute.For<IShortLinkRepository>();
    private readonly IShortCodeGenerator _gen = Substitute.For<IShortCodeGenerator>();
    private readonly IShortLinkCache _cache = Substitute.For<IShortLinkCache>();
    private readonly ICurrentUserContext _ctx = Substitute.For<ICurrentUserContext>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    private CreateShortLinkService Build()
    {
        _gen.GenerateAsync(default!, default).ReturnsForAnyArgs(Task.FromResult(ShortCode.FromBase62(1_000_000)));
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 4, 26, 10, 0, 0, TimeSpan.Zero));
        return new CreateShortLinkService(_uow, _links, _gen, _cache, _ctx, _clock);
    }

    [Fact]
    public async Task GeneratedCode_Path_Returns_Created_Result()
    {
        var svc = Build();
        var result = await svc.CreateAsync(new CreateShortLinkCommand("https://example.com", null, null), default);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Code.Should().Be(ShortCode.FromBase62(1_000_000).Value);
        await _uow.Received(1).BeginAsync(Arg.Any<CancellationToken>());
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        await _links.Received(1).AddAsync(Arg.Any<ShortLink>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CustomAlias_AlreadyTaken_Returns_Conflict()
    {
        var svc = Build();
        _links.GetByCodeAsync("MyAlias", Arg.Any<CancellationToken>())
            .Returns(new ShortLink { Code = "MyAlias", OriginalUrl = "https://other.com" });

        var result = await svc.CreateAsync(
            new CreateShortLinkCommand("https://example.com", "MyAlias", null), default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        await _uow.DidNotReceive().BeginAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UniqueViolation_OnInsert_Returns_Conflict_AndRollsBack()
    {
        var svc = Build();
        _links.AddAsync(Arg.Any<ShortLink>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException(new DuplicateShortCodeException("MyAlias")));

        var result = await svc.CreateAsync(
            new CreateShortLinkCommand("https://example.com", "MyAlias", null), default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        await _uow.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InvalidUrl_Returns_Validation_Error()
    {
        var svc = Build();
        var result = await svc.CreateAsync(new CreateShortLinkCommand("ftp://nope.com", null, null), default);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Validation);
        await _uow.DidNotReceive().BeginAsync(Arg.Any<CancellationToken>());
    }
}
