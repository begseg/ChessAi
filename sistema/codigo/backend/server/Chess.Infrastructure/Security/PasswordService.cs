using Chess.Application.Abstractions;
using Chess.Domain.Identity;
using Microsoft.AspNetCore.Identity;

namespace Chess.Infrastructure.Security;

internal sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<UserAccount> _hasher = new();

    public string Hash(UserAccount user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(UserAccount user, string passwordHash, string suppliedPassword) =>
        _hasher.VerifyHashedPassword(user, passwordHash, suppliedPassword) != PasswordVerificationResult.Failed;
}
