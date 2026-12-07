using Chess.Api.Controllers;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.IntegrationTests;

public sealed class AuthRateLimitTests
{
    [Fact]
    public void CredentialActions_KeepTheStrictPolicy_WhileRefreshUsesItsDedicatedPolicy()
    {
        var methods = new[] { nameof(AuthController.Register), nameof(AuthController.Login), nameof(AuthController.RequestPasswordReset), nameof(AuthController.ResetPassword) };
        foreach (var method in methods)
        {
            var attribute = typeof(AuthController).GetMethod(method)!.GetCustomAttributes(typeof(EnableRateLimitingAttribute), inherit: true)
                .Cast<EnableRateLimitingAttribute>().Single();
            Assert.Equal("auth", attribute.PolicyName);
        }

        var refresh = typeof(AuthController).GetMethod(nameof(AuthController.Refresh))!.GetCustomAttributes(typeof(EnableRateLimitingAttribute), inherit: true)
            .Cast<EnableRateLimitingAttribute>().Single();
        Assert.Equal("auth-refresh", refresh.PolicyName);
    }
}
