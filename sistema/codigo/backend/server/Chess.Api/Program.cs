using System.Text;
using Chess.Api.Infrastructure;
using Chess.Api.Hubs;
using Chess.Application.Abstractions;
using Chess.Application.Identity;
using Chess.Application.Games;
using Chess.Infrastructure;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.FileProviders;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var googleOAuthCallbackFailure = LoggerMessage.Define(
    LogLevel.Warning,
    new EventId(4103, "GoogleOAuthCallbackFailure"),
    "Google OAuth callback failed.");

// OAuth protects its correlation state with the ASP.NET Core data-protection
// key ring.  The default ephemeral ring is lost whenever an IIS worker is
// recycled, which makes a user return from Google with an invalid state. Keep
// a site-local, deployment-independent ring for every non-test host.
if (!builder.Environment.IsEnvironment("Testing"))
{
    var dataProtectionPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtection-Keys");
    Directory.CreateDirectory(dataProtectionPath);
    builder.Services.AddDataProtection()
        .SetApplicationName(builder.Configuration["DataProtection:ApplicationName"] ?? "ChessAI")
        .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath));
}

builder.Services.AddScoped<AuditWriteFilter>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, AuditForbiddenWriteAuthorizationHandler>();
builder.Services.AddControllers(options => options.Filters.AddService<AuditWriteFilter>());
builder.Services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = context =>
{
    var problem = ApiProblemDetails.Validation(context.HttpContext, context.ModelState);
    return new BadRequestObjectResult(problem) { ContentTypes = { ApiProblemDetails.ContentType } };
});
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<PaymentProofStorage>();
builder.Services.AddSingleton<ClassroomChatAttachmentStorage>();
builder.Services.AddSingleton<CourseHomeworkFileStorage>();
builder.Services.AddSingleton<AccountRateLimitFilter>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<ClassroomConnectionRegistry>();
builder.Services.AddSingleton<IClassroomConnectionRevoker, SignalRClassroomConnectionRevoker>();
builder.Services.AddSingleton<NotificationConnectionRegistry>();
builder.Services.AddSingleton<INotificationConnectionRevoker, SignalRNotificationConnectionRevoker>();
builder.Services.AddSingleton<GameConnectionRegistry>();
builder.Services.AddSingleton<IGameConnectionRevoker, SignalRGameConnectionRevoker>();
builder.Services.AddSingleton<BattleRushConnectionRegistry>();
builder.Services.AddSingleton<IBattleRushConnectionRevoker, SignalRBattleRushConnectionRevoker>();
builder.Services.AddMetrics();
builder.Services.AddSingleton<RequestMetrics>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = ApiProblemDetails.ContentType;
        await context.HttpContext.Response.WriteAsJsonAsync(
            ApiProblemDetails.Create(context.HttpContext, StatusCodes.Status429TooManyRequests, "Too many requests.", "rate_limit.exceeded", "Retry after the interval indicated by the response."),
            typeof(ProblemDetails),
            options: null,
            contentType: ApiProblemDetails.ContentType,
            cancellationToken: cancellationToken);
    };
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        $"{context.Request.Path}|{AuthenticationRateLimitPartition(context, builder.Environment.IsEnvironment("Testing"))}",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("auth-refresh", context => RateLimitPartition.GetFixedWindowLimiter(
        $"{context.Request.Path}|{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("analysis", context => RateLimitPartition.GetFixedWindowLimiter(
        $"{context.Request.Path}|{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("media-image-upload", context => RateLimitPartition.GetFixedWindowLimiter(
        $"media-image|{UploadActorPartition(context)}",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("recording-fragment-upload", context => RateLimitPartition.GetTokenBucketLimiter(
        $"recording-fragment|{UploadActorPartition(context)}",
        _ => new TokenBucketRateLimiterOptions { TokenLimit = 180, TokensPerPeriod = 180, ReplenishmentPeriod = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("tournament-chat", context => RateLimitPartition.GetTokenBucketLimiter(
        $"tournament-chat|{UploadActorPartition(context)}",
        _ => new TokenBucketRateLimiterOptions { TokenLimit = 12, TokensPerPeriod = 12, ReplenishmentPeriod = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("tournament-registration", context => RateLimitPartition.GetFixedWindowLimiter(
        $"tournament-registration|{UploadActorPartition(context)}",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("tournament-lobby", context => RateLimitPartition.GetTokenBucketLimiter(
        $"tournament-lobby|{UploadActorPartition(context)}",
        _ => new TokenBucketRateLimiterOptions { TokenLimit = 120, TokensPerPeriod = 120, ReplenishmentPeriod = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("tournament-operation", context => RateLimitPartition.GetFixedWindowLimiter(
        $"tournament-operation|{UploadActorPartition(context)}",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
});

static string AuthenticationRateLimitPartition(HttpContext context, bool isTesting)
{
    if (isTesting
        && Guid.TryParseExact(context.Request.Headers["X-Integration-Test-Rate-Limit-Partition"], "N", out var testPartition))
    {
        // TestServer exposes every request as the same loopback peer. This is intentionally
        // unavailable outside Testing, where the authenticated endpoint remains IP-partitioned.
        return $"test-{testPartition:N}";
    }

    return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}

builder.Services.AddSingleton<IRealtimeNotificationPublisher, SignalRNotificationPublisher>();
builder.Services.AddScoped<IGameRealtimePublisher, SignalRGamePublisher>();
builder.Services.AddSingleton<IClassroomRealtimePublisher, SignalRClassroomPublisher>();
builder.Services.AddSingleton<ITrainingRealtimePublisher, SignalRTrainingPublisher>();
builder.Services.AddSingleton<ITournamentChatRealtimePublisher, SignalRTournamentChatPublisher>();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddScoped<AuthenticationService>();
builder.Services.AddScoped<GameService>();
builder.Services.AddScoped<GameChallengeService>();
builder.Services.AddScoped<MatchmakingService>();
builder.Services.AddChessInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("sql-server");
builder.Services.Configure<BootstrapAdminOptions>(builder.Configuration.GetSection(BootstrapAdminOptions.SectionName));
builder.Services.Configure<LocalTestAccountsOptions>(builder.Configuration.GetSection(LocalTestAccountsOptions.SectionName));
builder.Services.AddHostedService<BootstrapAdminService>();
builder.Services.AddHostedService<LocalTestAccountsService>();
builder.Services.AddHostedService<NotificationOutboxDispatcher>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<ClassroomRecordingRetentionWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<AccountActivationExpiryWorker>();
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<GameClockDispatcher>();
    builder.Services.AddHostedService<BattleRushDispatcher>();
    builder.Services.AddHostedService<ArenaTournamentExpiryDispatcher>();
    builder.Services.AddHostedService<TournamentScheduleDispatcher>();
}

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration is required.");
if (Encoding.UTF8.GetByteCount(jwt.SigningKey) < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.HttpContext.Request.Path.StartsWithSegments("/hubs/notifications") || context.HttpContext.Request.Path.StartsWithSegments("/hubs/games") || context.HttpContext.Request.Path.StartsWithSegments("/hubs/battle-rush") || context.HttpContext.Request.Path.StartsWithSegments("/hubs/classrooms") || context.HttpContext.Request.Path.StartsWithSegments("/hubs/tournament-chat"))
                {
                    context.Token = context.Request.Query["access_token"];
                }
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var subject = context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
                var version = context.Principal?.FindFirst("session_version")?.Value;
                if (!Guid.TryParse(subject, out var userId) || !long.TryParse(version, out var tokenVersion))
                {
                    context.HttpContext.Items[JwtAuthenticationFailure.ItemKey] = JwtAuthenticationFailure.InvalidToken;
                    context.Fail("Invalid session token.");
                    return;
                }
                var identityStore = context.HttpContext.RequestServices.GetRequiredService<IIdentityStore>();
                var user = await identityStore.FindUserByIdAsync(userId, context.HttpContext.RequestAborted);
                if (user is null || !user.IsActive || user.SessionVersion != tokenVersion)
                {
                    context.HttpContext.Items[JwtAuthenticationFailure.ItemKey] = JwtAuthenticationFailure.SessionRevoked;
                    context.Fail("Session has been revoked.");
                }
            },
            OnAuthenticationFailed = context =>
            {
                context.HttpContext.Items[JwtAuthenticationFailure.ItemKey] = context.Exception is SecurityTokenExpiredException
                    ? JwtAuthenticationFailure.ExpiredToken
                    : JwtAuthenticationFailure.InvalidToken;
                return Task.CompletedTask;
            }
        };
    });
var googleClientId = builder.Configuration["GoogleOAuth:ClientId"];
var googleClientSecret = builder.Configuration["GoogleOAuth:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication()
        .AddCookie("External", options => { options.Cookie.Name = "chess.external"; options.ExpireTimeSpan = TimeSpan.FromMinutes(10); })
        .AddGoogle("Google", options =>
        {
            options.ClientId = googleClientId;
            options.ClientSecret = googleClientSecret;
            options.CallbackPath = builder.Configuration["GoogleOAuth:CallbackPath"] ?? "/api/v1/auth/google/callback";
            options.SignInScheme = "External";
            options.Scope.Add("openid"); options.Scope.Add("email"); options.Scope.Add("profile");
            // Google user-info responses have exposed both names. Persist both as
            // string claims; the callback accepts only an explicit true value.
            Microsoft.AspNetCore.Authentication.ClaimActionCollectionMapExtensions.MapJsonKey(options.ClaimActions, "email_verified", "email_verified");
            Microsoft.AspNetCore.Authentication.ClaimActionCollectionMapExtensions.MapJsonKey(options.ClaimActions, "verified_email", "verified_email");
            options.Events.OnRemoteFailure = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GoogleOAuth");
                googleOAuthCallbackFailure(logger, context.Failure);
                context.Response.Redirect("/login?oauth=failed");
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });
}
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build())
    .AddChessAuthorizationPolicies();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options =>
        options.AddPolicy("local-vite", policy =>
            policy.WithOrigins("http://localhost:5173")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()));
}

var app = builder.Build();

// Resolve the endpoint before correlation, logging and metrics so operational data uses route templates,
// never an identifier-bearing raw URL.
app.UseRouting();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseCors("local-vite");
}

// The SPA document must always point at the current Vite manifest. Hashed assets,
// on the other hand, are immutable for their content and can be cached safely.
// Without this split a browser can retain an old index.html after a local build and
// request a chunk that Vite has already removed from wwwroot.
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? string.Empty;
    if (!path.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
        && (path.Equals("/", StringComparison.Ordinal) || path.Equals("/index.html", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(Path.GetExtension(path))))
    {
        context.Response.Headers.CacheControl = "no-store, max-age=0";
    }

    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        if (context.Context.Request.Path.StartsWithSegments("/assets"))
            // Local development must not retain an asset if Vite happens to
            // reuse its name. Production keeps the immutable Vite contract.
            context.Context.Response.Headers.CacheControl = app.Environment.IsDevelopment()
                ? "no-store, max-age=0"
                : "public, max-age=31536000, immutable";
        else if (context.Context.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
            context.Context.Response.Headers.CacheControl = "no-store, max-age=0";
    }
});
// User-managed academy media must never be written under wwwroot: the Vite
// release build replaces that directory. Keep it beside the application data
// and deliberately expose only the academy-media URL prefix.
var academyMediaRoot = Path.Combine(app.Environment.ContentRootPath, "App_Data", "academy-media");
Directory.CreateDirectory(academyMediaRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(academyMediaRoot),
    RequestPath = "/uploads/academies",
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "public, max-age=3600"
});
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapHub<GameHub>("/hubs/games");
app.MapHub<BattleRushHub>("/hubs/battle-rush");
app.MapHub<TournamentSpectatorHub>("/hubs/tournament-spectators").AllowAnonymous();
app.MapHub<TournamentChatHub>("/hubs/tournament-chat");
app.MapHub<ClassroomHub>("/hubs/classrooms");
app.MapFallback("/api/{**path}", async context =>
{
    await Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "API route not found.",
        extensions: new Dictionary<string, object?>
        {
            ["code"] = "request.route_not_found",
            ["correlationId"] = context.TraceIdentifier
        }).ExecuteAsync(context);
}).AllowAnonymous();
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();

static string UploadActorPartition(HttpContext context) =>
    context.User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
    ?? context.Connection.RemoteIpAddress?.ToString()
    ?? "unknown";

public partial class Program;
