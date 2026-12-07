using Chess.Infrastructure.Integrations;
using Microsoft.Extensions.Options;

namespace Chess.Api.Infrastructure;

internal sealed class SecurityHeadersMiddleware(RequestDelegate next, IOptions<JitsiOptions> jitsiOptions)
{
    // Stockfish 19 Lite is a local, same-origin WebAssembly worker. Modern
    // browsers gate WASM compilation behind this narrowly scoped CSP token;
    // it does not permit arbitrary inline scripts or external script origins.
    private readonly string jitsiOrigin = $"https://{jitsiOptions.Value.Domain}";

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.TryAdd("Content-Security-Policy", $"default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'; frame-ancestors 'self'; script-src 'self' 'wasm-unsafe-eval' {jitsiOrigin}; style-src 'self'; img-src 'self' https: data: blob:; font-src 'self' data:; connect-src 'self' ws: wss:; media-src 'self' blob:; worker-src 'self' blob:; frame-src 'self' {jitsiOrigin}");
            headers.TryAdd("X-Content-Type-Options", "nosniff");
            headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
            headers.TryAdd("Permissions-Policy", $"geolocation=(), payment=(), usb=(), microphone=(self \"{jitsiOrigin}\"), camera=(self \"{jitsiOrigin}\"), display-capture=(self \"{jitsiOrigin}\")");
            if (context.Request.IsHttps)
                headers.TryAdd("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
            return Task.CompletedTask;
        });

        await next(context);
    }
}
