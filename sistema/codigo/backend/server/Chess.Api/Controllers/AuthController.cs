using Chess.Application.Identity;
using Chess.Api.Infrastructure;
using Chess.Contracts.V1;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace Chess.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(Chess.Application.Identity.AuthenticationService authenticationService, IWebHostEnvironment environment, ILogger<AuthController> logger, IAuthenticationSchemeProvider authenticationSchemes) : ControllerBase
{
    private const string RefreshCookie = "chess.refresh";
    private static readonly Action<ILogger, Exception?> GoogleExternalTicketMissing = LoggerMessage.Define(
        LogLevel.Warning,
        new EventId(4101, "GoogleExternalTicketMissing"),
        "Google callback did not contain a usable external authentication ticket.");
    private static readonly Action<ILogger, bool, bool, bool, Exception?> GoogleVerifiedEmailMissing = LoggerMessage.Define<bool, bool, bool>(
        LogLevel.Warning,
        new EventId(4102, "GoogleVerifiedEmailMissing"),
        "Google callback omitted a usable email or verified-email marker. HasEmail: {HasEmail}; HasEmailVerified: {HasEmailVerified}; HasVerifiedEmail: {HasVerifiedEmail}");

    [AllowAnonymous]
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    [ServiceFilter<AccountRateLimitFilter>]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authenticationService.RegisterAsync(request, Request.Headers.UserAgent, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        SetRefreshCookie(result.RefreshToken, result.RefreshExpiresAtUtc);
        return Ok(result.Response);
    }

    [AllowAnonymous, HttpGet("google"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Google([FromQuery] bool termsAccepted = false, [FromQuery] string? returnUrl = null)
    {
        // A local installation may deliberately omit OAuth secrets.  Do not
        // throw from Challenge with an unknown scheme; return to the same
        // user-facing failure flow used for a cancelled provider journey.
        if (await authenticationSchemes.GetSchemeAsync("Google") is null)
        {
            return Redirect(LoginFailureRedirect(SafeReturnUrl(returnUrl)));
        }
        var properties = new AuthenticationProperties { RedirectUri = Url.ActionLink(nameof(GoogleCallback)) };
        properties.Items["termsAccepted"] = termsAccepted ? "true" : "false";
        properties.Items["returnUrl"] = SafeReturnUrl(returnUrl) ?? string.Empty;
        return Challenge(properties, "Google");
    }

    // This is intentionally different from GoogleOAuth:CallbackPath. The handler
    // consumes the provider callback, writes the short-lived External cookie, then
    // redirects here to finish the ChessFace session.
    [AllowAnonymous, HttpGet("google/complete")]
    public async Task<IActionResult> GoogleCallback(CancellationToken cancellationToken)
    {
        var external = await HttpContext.AuthenticateAsync("External");
        if (!external.Succeeded || external.Principal is null)
        {
            GoogleExternalTicketMissing(logger, null);
            return Redirect(LoginFailureRedirect(ExternalReturnUrl(external.Properties)));
        }

        var email = external.Principal.FindFirstValue(ClaimTypes.Email) ?? external.Principal.FindFirstValue("email");
        // The Google user-info endpoints have used both spellings over time.
        // Accept either mapped claim, but never accept an absent or false marker.
        var verified = external.Principal.FindFirstValue("email_verified")
            ?? external.Principal.FindFirstValue("verified_email");
        if (string.IsNullOrWhiteSpace(email) || !string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase))
        {
            GoogleVerifiedEmailMissing(
                logger,
                !string.IsNullOrWhiteSpace(email),
                external.Principal.HasClaim(claim => claim.Type == "email_verified"),
                external.Principal.HasClaim(claim => claim.Type == "verified_email"),
                null);
            await HttpContext.SignOutAsync("External");
            return Redirect(LoginFailureRedirect(ExternalReturnUrl(external.Properties)));
        }
        var displayName = external.Principal.FindFirstValue(ClaimTypes.Name) ?? external.Principal.FindFirstValue("name") ?? email;
        var termsAccepted = external.Properties?.Items.TryGetValue("termsAccepted", out var accepted) == true && accepted == "true";
        var result = await authenticationService.LoginWithGoogleAsync(email, displayName, termsAccepted, Request.Headers.UserAgent, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        SetRefreshCookie(result.RefreshToken, result.RefreshExpiresAtUtc);
        await HttpContext.SignOutAsync("External");
        return Redirect(SafeReturnUrl(ExternalReturnUrl(external.Properties)) ?? "/inicio");
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [ServiceFilter<AccountRateLimitFilter>]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authenticationService.LoginAsync(request, Request.Headers.UserAgent, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        SetRefreshCookie(result.RefreshToken, result.RefreshExpiresAtUtc);
        return Ok(result.Response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting("auth-refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookie, out var refreshToken) || string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized();
        }

        var result = await authenticationService.RefreshAsync(refreshToken, Request.Headers.UserAgent, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        SetRefreshCookie(result.RefreshToken, result.RefreshExpiresAtUtc);
        return Ok(result.Response);
    }

    [AllowAnonymous]
    [HttpPost("password-reset-requests")]
    [EnableRateLimiting("auth")]
    [ServiceFilter<AccountRateLimitFilter>]
    public async Task<IActionResult> RequestPasswordReset(RequestPasswordResetRequest request, CancellationToken cancellationToken)
    {
        await authenticationService.RequestPasswordResetAsync(request, cancellationToken);
        return Accepted();
    }

    [AllowAnonymous]
    [HttpPost("password-resets")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await authenticationService.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }
    [AllowAnonymous, HttpPost("email-confirmations"), EnableRateLimiting("auth")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken) { await authenticationService.ConfirmEmailAsync(request.Token, cancellationToken); return NoContent(); }
    [AllowAnonymous, HttpPost("email-verification-requests"), EnableRateLimiting("auth"), ServiceFilter<AccountRateLimitFilter>]
    public async Task<IActionResult> ResendEmailVerification(ResendEmailVerificationRequest request, CancellationToken cancellationToken) { await authenticationService.ResendEmailVerificationAsync(request.Email, cancellationToken); return Accepted(); }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        Request.Cookies.TryGetValue(RefreshCookie, out var refreshToken);
        await authenticationService.LogoutAsync(refreshToken, cancellationToken);
        Response.Cookies.Delete(RefreshCookie, CookieOptions());
        return NoContent();
    }

    [Authorize]
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(subject, out var userId))
        {
            return Unauthorized();
        }

        await authenticationService.ChangePasswordAsync(userId, request, cancellationToken);
        Response.Cookies.Delete(RefreshCookie, CookieOptions());
        return NoContent();
    }

    [Authorize]
    [HttpGet("sessions")]
    public Task<IReadOnlyCollection<AccountSessionDto>> Sessions(CancellationToken cancellationToken) => authenticationService.ListAccountSessionsAsync(Actor(), cancellationToken);

    [Authorize]
    [HttpDelete("sessions/{familyId:guid}")]
    public async Task<IActionResult> RevokeSession(Guid familyId, CancellationToken cancellationToken)
    {
        await authenticationService.RevokeAccountSessionAsync(Actor(), familyId, cancellationToken);
        return NoContent();
    }

    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException());

    private void SetRefreshCookie(string value, DateTimeOffset expiresAtUtc) =>
        Response.Cookies.Append(RefreshCookie, value, CookieOptions(expiresAtUtc));

    private CookieOptions CookieOptions(DateTimeOffset? expiresAtUtc = null) => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment(),
        SameSite = SameSiteMode.Strict,
        Path = "/api/v1/auth",
        Expires = expiresAtUtc,
        IsEssential = true
    };

    private static string? SafeReturnUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var candidate = value.Trim();
        return candidate.StartsWith('/')
            && !candidate.StartsWith("//", StringComparison.Ordinal)
            && !candidate.StartsWith("/\\", StringComparison.Ordinal)
            && candidate.IndexOf('\r') < 0
            && candidate.IndexOf('\n') < 0
            ? candidate
            : null;
    }

    private static string? ExternalReturnUrl(AuthenticationProperties? properties) =>
        properties?.Items is { } items && items.TryGetValue("returnUrl", out var value) ? value : null;

    private static string LoginFailureRedirect(string? returnUrl)
    {
        var safeReturnUrl = SafeReturnUrl(returnUrl);
        return safeReturnUrl is null
            ? "/login?oauth=failed"
            : $"/login?oauth=failed&returnUrl={Uri.EscapeDataString(safeReturnUrl)}";
    }
}
