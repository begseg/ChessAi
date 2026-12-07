using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;
using System.Threading.RateLimiting;

namespace Chess.Api.Infrastructure;

/// <summary>Local per-account guard for authentication operations. The cache key is a SHA-256 digest, never the email itself.</summary>
public sealed class AccountRateLimitFilter(IMemoryCache cache) : IAsyncActionFilter
{
    private static readonly ConcurrentDictionary<string, object> Gates = new();

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var email = context.ActionArguments.Values.OfType<RegisterRequest>().Select(item => item.Email)
            .Concat(context.ActionArguments.Values.OfType<LoginRequest>().Select(item => item.Email))
            .Concat(context.ActionArguments.Values.OfType<RequestPasswordResetRequest>().Select(item => item.Email))
            .FirstOrDefault();
        if (string.IsNullOrWhiteSpace(email))
        {
            await next();
            return;
        }

        var partition = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToUpperInvariant())));
        var gate = Gates.GetOrAdd(partition, _ => new object());
        FixedWindowRateLimiter limiter;
        lock (gate)
        {
            limiter = cache.GetOrCreate(partition, entry =>
            {
                entry.SlidingExpiration = TimeSpan.FromMinutes(2);
                entry.RegisterPostEvictionCallback((key, value, _, _) =>
                {
                    (value as FixedWindowRateLimiter)?.Dispose();
                    if (key is string hash) Gates.TryRemove(hash, out _);
                });
                return new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            })!;
        }

        using var lease = limiter.AttemptAcquire();
        if (lease.IsAcquired)
        {
            await next();
            return;
        }

        if (lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        context.Result = new ObjectResult(ApiProblemDetails.Create(context.HttpContext, StatusCodes.Status429TooManyRequests, "Too many authentication attempts", "rate_limit.exceeded", "Retry after the interval indicated by the response."))
        {
            StatusCode = StatusCodes.Status429TooManyRequests,
            ContentTypes = { ApiProblemDetails.ContentType }
        };
    }
}
