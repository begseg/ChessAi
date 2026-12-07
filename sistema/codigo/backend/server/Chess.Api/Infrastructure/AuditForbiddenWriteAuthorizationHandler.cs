using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Api.Infrastructure;

/// <summary>
/// Preserves an audit trail for authenticated requests rejected by an authorization policy
/// before MVC can invoke <see cref="AuditWriteFilter"/>. Request bodies and query strings
/// are deliberately not recorded.
/// </summary>
internal sealed class AuditForbiddenWriteAuthorizationHandler(
    IServiceScopeFactory scopeFactory,
    IClock clock,
    ILogger<AuditForbiddenWriteAuthorizationHandler> logger) : IAuthorizationMiddlewareResultHandler
{
    private static readonly AuthorizationMiddlewareResultHandler DefaultHandler = new();
    private static readonly Action<ILogger, string, string, Exception?> AuditPersistenceFailed = LoggerMessage.Define<string, string>(
        LogLevel.Error,
        new EventId(3101, "AuthorizationDeniedWriteAuditFailed"),
        "Could not persist authorization-denied write audit event for {Method} {Path}");

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        await DefaultHandler.HandleAsync(next, context, policy, authorizeResult);

        if (IsApiRequest(context) && !context.Response.HasStarted && (authorizeResult.Challenged || authorizeResult.Forbidden))
        {
            var status = authorizeResult.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            context.Response.StatusCode = status;
            context.Response.ContentType = ApiProblemDetails.ContentType;
            await context.Response.WriteAsJsonAsync(
                ApiProblemDetails.Create(
                    context,
                    status,
                    authorizeResult.Challenged ? "Authentication is required." : "The current account is not allowed to perform this operation.",
                    authorizeResult.Challenged ? JwtAuthenticationFailure.Resolve(context) : "identity.access_denied"),
                typeof(ProblemDetails),
                options: null,
                contentType: ApiProblemDetails.ContentType,
                cancellationToken: context.RequestAborted);
        }

        if (!authorizeResult.Forbidden ||
            !Guid.TryParse(context.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var actor)) return;

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.AuditEvents.Add(AuditEvent.Create(actor, context.Request.Method, context.Request.Path.Value, StatusCodes.Status403Forbidden, context.TraceIdentifier, clock.UtcNow));
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            // Authorization has already been denied. Audit failure must not turn a safe 403 into a 500.
            AuditPersistenceFailed(logger, context.Request.Method, context.Request.Path.Value ?? string.Empty, exception);
        }
    }

    private static bool IsApiRequest(HttpContext context) => context.Request.Path.StartsWithSegments("/api");
}
