namespace ShortUrl.Domain.Entities;

public sealed class ShortLink
{
    public Guid Id { get; init; }
    public required string Code { get; init; }
    public required string OriginalUrl { get; init; }
    public Guid? OwnerId { get; init; }
    public bool IsCustom { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
