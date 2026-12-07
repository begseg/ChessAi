namespace Chess.Api.Infrastructure;

internal static class JwtAuthenticationFailure
{
    public const string ItemKey = "Chess.Api.JwtAuthenticationFailure";
    public const string InvalidToken = "identity.invalid_token";
    public const string ExpiredToken = "identity.expired_token";
    public const string SessionRevoked = "identity.session_revoked";

    public static string Resolve(HttpContext context) =>
        context.Items.TryGetValue(ItemKey, out var value) && value is string code
            ? code
            : "identity.authentication_required";
}
