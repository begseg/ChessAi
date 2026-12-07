using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Api.Infrastructure;

internal sealed class AuditWriteFilter(IServiceScopeFactory scopeFactory, IClock clock) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        if (!Guid.TryParse(context.HttpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var actor))
        {
            _ = await next();
            return;
        }
        var isWrite = IsWrite(request.Method);
        try
        {
            var result = await next();
            var exception = result.Exception;
            var statusCode = exception switch
            {
                Chess.Domain.Common.DomainException domainException => DomainExceptionStatus.Resolve(domainException.Code),
                BadHttpRequestException badRequest => badRequest.StatusCode,
                _ => (result.Result as IStatusCodeActionResult)?.StatusCode ?? context.HttpContext.Response.StatusCode
            };
            if (isWrite || IsRelevantDeniedRead(statusCode, exception as Chess.Domain.Common.DomainException))
                await RecordAsync(actor, request.Method, request.Path.Value, statusCode, context.HttpContext.TraceIdentifier, context.HttpContext.RequestAborted);
        }
        catch (Chess.Domain.Common.DomainException exception)
        {
            var statusCode = DomainExceptionStatus.Resolve(exception.Code);
            if (isWrite || IsRelevantDeniedRead(statusCode, exception))
                await RecordAsync(actor, request.Method, request.Path.Value, statusCode, context.HttpContext.TraceIdentifier, context.HttpContext.RequestAborted);
            throw;
        }
        catch (BadHttpRequestException exception)
        {
            if (isWrite)
                await RecordAsync(actor, request.Method, request.Path.Value, exception.StatusCode, context.HttpContext.TraceIdentifier, context.HttpContext.RequestAborted);
            throw;
        }
    }

    private static bool IsWrite(string method) =>
        HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

    private static bool IsRelevantDeniedRead(int statusCode, Chess.Domain.Common.DomainException? exception) =>
        statusCode == StatusCodes.Status403Forbidden || (statusCode == StatusCodes.Status404NotFound && exception?.Code is
            "academy.not_found" or "course.not_found" or "offering.not_found" or "enrollment.not_found" or
            "classroom.not_found" or "payment.not_found" or "teaching.session_not_found");

    private async Task RecordAsync(Guid actor, string method, string? route, int statusCode, string correlationId, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.AuditEvents.Add(AuditEvent.Create(actor, method, route, statusCode, correlationId, clock.UtcNow));
        await db.SaveChangesAsync(ct);
    }
}
