namespace ShortUrl.Domain.Entities;

public sealed class ClickEvent
{
    public Guid Id { get; init; }
    public required Guid ShortLinkId { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public string? Ip { get; init; }
    public string? UserAgent { get; init; }
    public string? Referer { get; init; }
}
