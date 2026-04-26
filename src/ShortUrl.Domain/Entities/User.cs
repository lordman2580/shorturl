namespace ShortUrl.Domain.Entities;

public sealed class User
{
    public Guid Id { get; init; }
    public required string Provider { get; init; }
    public required string Subject { get; init; }
    public string? Email { get; init; }
    public required Guid RoleId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
