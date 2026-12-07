using System.Diagnostics;

namespace Chess.Api.Infrastructure;

internal sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger, RequestMetrics metrics)
{
    private static readonly Action<ILogger, string, string, int, long, string, Exception?> RequestCompleted = LoggerMessage.Define<string, string, int, long, string>(
        LogLevel.Information,
        new EventId(3401, "HttpRequestCompleted"),
        "HTTP {Method} {Operation} completed with {StatusCode} in {ElapsedMilliseconds} ms. CorrelationId: {CorrelationId}");

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        // ExceptionHandler can clear the endpoint while producing Problem Details. Capture the bounded
        // template before the rest of the pipeline so errors retain the same operation as successes.
        var operationName = RequestMetrics.OperationName(context);
        try { await next(context); }
        finally
        {
            stopwatch.Stop();
            RequestCompleted(logger, context.Request.Method, operationName, context.Response.StatusCode, stopwatch.ElapsedMilliseconds, context.TraceIdentifier, null);
            metrics.Record(context, stopwatch.ElapsedMilliseconds, operationName);
        }
    }
}
