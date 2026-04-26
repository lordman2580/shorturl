using ShortUrl.Domain.Entities;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Abstractions.Persistence;

public interface IUserRepository
{
    /// <summary>
    /// Insert if (provider, subject) pair is new, otherwise return existing user.
    /// Existing users keep their current role — never downgrade an Admin back to FreeUser.
    /// </summary>
    Task<User> UpsertAsync(string provider, string subject, string? email, UserRole defaultRole, CancellationToken ct);

    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);
}
