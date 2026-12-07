using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Chess.Contracts.V1;
using Chess.Domain.Games;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class GameArbitrationTests(PublicApiFactory factory) : IClassFixture<PublicApiFactory>
{
    [Fact]
    public async Task Administrator_PausesAndResolvesGame_WithDurableReasonAndAuditTrail()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"arbiter-{suffix}@local.test", "Árbitra local", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var white = UserAccount.Create($"white-{suffix}@local.test", "Blancas", now);
        var black = UserAccount.Create($"black-{suffix}@local.test", "Negras", now);
        var game = Game.Create(white.Id, black.Id, "standard", "5+0", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, white, black);
            db.Games.Add(game);
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var token = Token(administrator.Id, SystemRole.Administrator);
        using (var pause = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/games/{game.Id}/pause") { Content = JsonContent.Create(new GameArbitrationReasonRequest("Incidencia técnica reportada por ambos jugadores.")) })
        {
            pause.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await client.SendAsync(pause);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True((await response.Content.ReadFromJsonAsync<AdminGameDetailDto>())!.Game.IsClockPaused);
        }
        using (var resolve = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/games/{game.Id}/resolve") { Content = JsonContent.Create(new ResolveAdministrativeGameRequest("1/2-1/2", "Acuerdo confirmado y registrado por el árbitro.")) })
        {
            resolve.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await client.SendAsync(resolve);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var detail = (await response.Content.ReadFromJsonAsync<AdminGameDetailDto>())!;
            Assert.Equal("Finished", detail.Game.Status);
            Assert.Equal("1/2-1/2", detail.Game.Result);
            Assert.Contains(detail.Actions, item => item.Action == "Paused" && item.AdministratorName == "Árbitra local");
            Assert.Contains(detail.Actions, item => item.Action == "Resolved" && item.Result == "1/2-1/2");
        }
        using var verification = factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(2, await verificationDb.GameArbitrationActions.CountAsync(item => item.GameId == game.Id));
        Assert.Contains(await verificationDb.AuditEvents.Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Route == $"/api/v1/admin/games/{game.Id}/resolve" && item.StatusCode == 200);
    }

    private static string Token(Guid subject, SystemRole role)
    {
        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, subject.ToString()), new Claim("session_version", "0"), new Claim(ClaimTypes.Role, role.ToString()) };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }
}
