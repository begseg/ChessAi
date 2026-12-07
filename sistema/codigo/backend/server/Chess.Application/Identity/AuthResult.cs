using Chess.Contracts.V1;

namespace Chess.Application.Identity;

public sealed record AuthResult(AuthResponse Response, string RefreshToken, DateTimeOffset RefreshExpiresAtUtc);
