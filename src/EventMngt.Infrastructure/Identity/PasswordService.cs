using EventMngt.Application.Common.Interfaces;
using EventMngt.Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;

namespace EventMngt.Infrastructure.Identity;

/// <summary>PBKDF2 hashing from ASP.NET Core Identity (salted, versioned, upgrades old hashes on login).</summary>
public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public PasswordCheck Verify(User user, string password) => _hasher.VerifyHashedPassword(user, user.PasswordHash, password) switch
    {
        PasswordVerificationResult.Success => PasswordCheck.Success,
        PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
        _ => PasswordCheck.Failed,
    };
}
