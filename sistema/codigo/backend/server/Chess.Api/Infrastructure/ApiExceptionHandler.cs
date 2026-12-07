using Chess.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Infrastructure;

internal sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    private static readonly Action<ILogger, string, Exception?> LogUnhandledError =
        LoggerMessage.Define<string>(
            LogLevel.Error,
            new EventId(1000, "UnhandledApiError"),
            "Unhandled API error. CorrelationId: {CorrelationId}");

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is DomainException domainException)
        {
            var status = DomainExceptionStatus.Resolve(domainException.Code);
            httpContext.Response.StatusCode = status;
            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = ApiProblemDetails.Create(httpContext, status, "The request could not be completed.", domainException.Code, domainException.Message),
                Exception = exception
            });
        }

        if (exception is BadHttpRequestException badRequest)
        {
            httpContext.Response.StatusCode = badRequest.StatusCode;
            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = ApiProblemDetails.Create(httpContext, badRequest.StatusCode, "The request is invalid.", "request.invalid", badRequest.Message),
                Exception = exception
            });
        }

        LogUnhandledError(logger, httpContext.TraceIdentifier, exception);
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = ApiProblemDetails.Create(httpContext, StatusCodes.Status500InternalServerError, "An unexpected error occurred.", "server.unexpected"),
            Exception = exception
        });
    }
}
