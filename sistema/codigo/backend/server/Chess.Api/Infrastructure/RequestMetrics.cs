using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Routing;

namespace Chess.Api.Infrastructure;

public sealed class RequestMetrics
{
    private readonly Counter<long> _requests;
    private readonly Counter<long> _serverErrors;
    private readonly Histogram<double> _durationMilliseconds;
    private readonly ConcurrentDictionary<RequestMetricKey, RequestMetricAggregate> _aggregates = new();
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;

    public RequestMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create("ChessFace.Api");
        _requests = meter.CreateCounter<long>("chess.http.requests", unit: "{request}", description: "Completed HTTP requests.");
        _serverErrors = meter.CreateCounter<long>("chess.http.server_errors", unit: "{error}", description: "Completed HTTP requests with a 5xx response.");
        _durationMilliseconds = meter.CreateHistogram<double>("chess.http.duration", unit: "ms", description: "Completed HTTP request duration.");
    }

    public void Record(HttpContext context, long elapsedMilliseconds, string? operationName = null)
    {
        var method = NormalizeMethod(context.Request.Method);
        var tags = new TagList
        {
            { "http.request.method", method },
            { "http.response.status_code", context.Response.StatusCode },
            { "http.route", operationName ?? OperationName(context) }
        };
        _requests.Add(1, tags);
        _durationMilliseconds.Record(elapsedMilliseconds, tags);
        var isServerError = context.Response.StatusCode >= StatusCodes.Status500InternalServerError;
        if (isServerError) _serverErrors.Add(1, tags);
        _aggregates.GetOrAdd(new RequestMetricKey(method, operationName ?? OperationName(context), context.Response.StatusCode), static _ => new RequestMetricAggregate())
            .Add(elapsedMilliseconds, isServerError);
    }

    public AdminOperationalMetricsDto Snapshot() => new(
        _startedAtUtc,
        _aggregates.Values.Sum(item => item.Count),
        _aggregates.Values.Sum(item => item.ServerErrors),
        _aggregates
            .Select(item => item.Value.ToDto(item.Key))
            .OrderByDescending(item => item.ServerErrors)
            .ThenByDescending(item => item.Count)
            .ThenBy(item => item.Route, StringComparer.Ordinal)
            .ToArray());

    // Route templates are bounded. A raw path can include account, academy, course or session identifiers,
    // which both leaks unnecessary operational data and creates an unbounded metrics cardinality.
    internal static string OperationName(HttpContext context) => context.GetEndpoint() switch
    {
        RouteEndpoint route when !string.IsNullOrWhiteSpace(route.RoutePattern.RawText) => route.RoutePattern.RawText,
        { DisplayName: { Length: > 0 } displayName } => displayName,
        _ => "unmatched"
    };

    // Request methods originate at the network boundary. Keep the metric label bounded even if a client
    // supplies a syntactically valid, but application-unknown, HTTP method.
    internal static string NormalizeMethod(string method) => method switch
    {
        var value when string.Equals(value, HttpMethods.Get, StringComparison.OrdinalIgnoreCase) => HttpMethods.Get,
        var value when string.Equals(value, HttpMethods.Post, StringComparison.OrdinalIgnoreCase) => HttpMethods.Post,
        var value when string.Equals(value, HttpMethods.Put, StringComparison.OrdinalIgnoreCase) => HttpMethods.Put,
        var value when string.Equals(value, HttpMethods.Patch, StringComparison.OrdinalIgnoreCase) => HttpMethods.Patch,
        var value when string.Equals(value, HttpMethods.Delete, StringComparison.OrdinalIgnoreCase) => HttpMethods.Delete,
        var value when string.Equals(value, HttpMethods.Head, StringComparison.OrdinalIgnoreCase) => HttpMethods.Head,
        var value when string.Equals(value, HttpMethods.Options, StringComparison.OrdinalIgnoreCase) => HttpMethods.Options,
        _ => "OTHER"
    };

    private sealed record RequestMetricKey(string Method, string Route, int StatusCode);

    private sealed class RequestMetricAggregate
    {
        private long _count;
        private long _serverErrors;
        private long _totalDurationMilliseconds;
        private long _maximumDurationMilliseconds;

        public long Count => Volatile.Read(ref _count);
        public long ServerErrors => Volatile.Read(ref _serverErrors);

        public void Add(long elapsedMilliseconds, bool isServerError)
        {
            var duration = Math.Max(0, elapsedMilliseconds);
            Interlocked.Increment(ref _count);
            Interlocked.Add(ref _totalDurationMilliseconds, duration);
            if (isServerError) Interlocked.Increment(ref _serverErrors);
            long observed;
            do
            {
                observed = Volatile.Read(ref _maximumDurationMilliseconds);
                if (duration <= observed) break;
            } while (Interlocked.CompareExchange(ref _maximumDurationMilliseconds, duration, observed) != observed);
        }

        public AdminRequestMetricBucketDto ToDto(RequestMetricKey key)
        {
            var count = Count;
            var totalDuration = Volatile.Read(ref _totalDurationMilliseconds);
            return new AdminRequestMetricBucketDto(key.Method, key.Route, key.StatusCode, count, ServerErrors, count == 0 ? 0 : Math.Round((double)totalDuration / count, 2), Volatile.Read(ref _maximumDurationMilliseconds));
        }
    }
}
