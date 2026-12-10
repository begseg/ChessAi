using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Chess.Api.Controllers;
using Chess.Application.Abstractions;
using Chess.Infrastructure.Integrations;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class FeatureFlagAndVersionTests(PublicApiFactory factory) : IClassFixture<PublicApiFactory>
{
    [Fact]
    public void FeatureFlags_DefaultToDisabled_AndRejectUnknownNames()
    {
        var options = new StaticOptionsMonitor<FeatureFlagOptions>(new FeatureFlagOptions());
        var service = new ConfigurationFeatureFlagService(options);

        Assert.All(FeatureFlagNames.All, flag => Assert.False(service.IsEnabled(flag, Guid.NewGuid())));
        Assert.False(service.IsEnabled("unknown.flag", Guid.NewGuid()));
    }

    [Fact]
    public void FeatureFlags_CanBeEnabledGloballyOrForOneUser()
    {
        var allowedUser = Guid.NewGuid();
        var otherUser = Guid.NewGuid();
        var options = new StaticOptionsMonitor<FeatureFlagOptions>(new FeatureFlagOptions
        {
            Flags = new Dictionary<string, FeatureFlagDefinition>(StringComparer.Ordinal)
            {
                [FeatureFlagNames.TransactionalEmailNotifications] = new() { Enabled = true },
                [FeatureFlagNames.TelegramNotifications] = new() { AllowedUserIds = [allowedUser] }
            }
        });
        var service = new ConfigurationFeatureFlagService(options);

        Assert.True(service.IsEnabled(FeatureFlagNames.TransactionalEmailNotifications, otherUser));
        Assert.True(service.IsEnabled(FeatureFlagNames.TelegramNotifications, allowedUser));
        Assert.False(service.IsEnabled(FeatureFlagNames.TelegramNotifications, otherUser));
        Assert.False(service.IsEnabled(FeatureFlagNames.ConnectedPlayerBots, allowedUser));
    }

    [Fact]
    public async Task FeatureSnapshot_RequiresAuthentication_AndReturnsOnlyKnownFlags()
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/features")).StatusCode);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/features");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Guid.NewGuid()));
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var snapshot = await response.Content.ReadFromJsonAsync<Dictionary<string, bool>>();

        Assert.NotNull(snapshot);
        Assert.Equal(FeatureFlagNames.All.OrderBy(value => value), snapshot.Keys.OrderBy(value => value));
        Assert.All(snapshot.Values, Assert.False);
    }

    [Fact]
    public async Task VersionEndpoint_ExposesBuildAndMigrationTraceabilityWithoutAuthentication()
    {
        using var client = factory.CreateClient();
        var response = await client.GetFromJsonAsync<ApplicationVersionResponse>("/api/v1/version");

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Version));
        Assert.False(string.IsNullOrWhiteSpace(response.Commit));
        Assert.Equal("Testing", response.Environment);
        Assert.False(string.IsNullOrWhiteSpace(response.LatestModelMigration));
    }

    private static string CreateToken(Guid subject)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject.ToString()),
            new Claim("session_version", "0"),
            new Claim(ClaimTypes.Role, "Player")
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            "ChessModern",
            "ChessModern.Web",
            claims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }

    private sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable OnChange(Action<T, string?> listener) => EmptyDisposable.Instance;

        private sealed class EmptyDisposable : IDisposable
        {
            public static readonly EmptyDisposable Instance = new();
            public void Dispose() { }
        }
    }
}
