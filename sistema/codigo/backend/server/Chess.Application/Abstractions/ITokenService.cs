using Chess.Domain.Identity;

namespace Chess.Application.Abstractions;

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAtUtc);

public interface ITokenService
{
    AccessTokenResult CreateAccessToken(UserAccount user);

    string CreateRefreshToken();

    string HashRefreshToken(string token);

    TimeSpan RefreshLifetime { get; }
}
