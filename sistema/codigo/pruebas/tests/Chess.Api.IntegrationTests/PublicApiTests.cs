using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Chess.Application.Abstractions;
using Chess.Application.Games;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Diagnostics.Metrics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Chess.Contracts.V1;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Chess.Domain.Backoffice;
using Chess.Domain.BoardAppearance;
using Chess.Domain.Academy;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Chess.Domain.Identity;
using Chess.Domain.Training;
using Chess.Domain.Common;
using Chess.Domain.Legacy;
using Chess.Infrastructure.Games;
using Microsoft.Extensions.Options;
using Chess.Api.Controllers;

namespace Chess.Api.IntegrationTests;

public sealed class PublicApiTests : IClassFixture<PublicApiFactory>
{
    private static readonly string[] ApprovedAnonymousControllerRoutes =
    [
        "GET api/v1/appearance",
        "GET api/v1/auth/google",
        "GET api/v1/auth/google/complete",
        "GET api/v1/messages/catalog/announcements",
        "GET api/v1/messages/catalog/broadcasts",
        "GET api/v1/public/academies",
        "GET api/v1/public/academies/{academyId:guid}",
        "GET api/v1/public/academy-directory",
        "GET api/v1/public/academy-offerings",
        "GET api/v1/public/academy-offerings/{offeringId:guid}",
        "GET api/v1/public/bootstrap",
        "GET api/v1/public/lesson-categories",
        "GET api/v1/public/lessons",
        "GET api/v1/public/rankings/standard",
        "GET api/v1/public/rankings/standard-page",
        "GET api/v1/public/rankings/standard/by-type/{typeCode}",
        "GET api/v1/public/tournaments",
        "GET api/v1/public/tournaments/{tournamentId:guid}",
        "GET api/v1/public/tournaments/{tournamentId:guid}/chat",
        "GET api/v1/public/tournaments/{tournamentId:guid}/games/{gameId:guid}",
        "GET api/v1/public/tournaments/{tournamentId:guid}/live",
        "GET api/v1/public/tournaments/{tournamentId:guid}/rounds",
        "GET api/v1/public/tournaments/{tournamentId:guid}/rounds/current",
        "GET api/v1/public/tournaments/{tournamentId:guid}/standings",
        "GET api/v1/studies/public",
        "GET api/v1/studies/public/discover",
        "GET api/v1/studies/shared/{token}",
        "GET api/v1/studies/{studyId:guid}",
        "GET api/v1/version",
        "POST api/v1/auth/email-confirmations",
        "POST api/v1/auth/email-verification-requests",
        "POST api/v1/auth/login",
        "POST api/v1/auth/password-reset-requests",
        "POST api/v1/auth/password-resets",
        "POST api/v1/auth/refresh",
        "POST api/v1/auth/register",
        "POST api/v1/chess/analyze",
        "POST api/v1/chess/validate-move",
        "POST api/v1/payments/mercadopago/webhook"
    ];
    private static readonly string[] ApprovedHubRoutes = ["hubs/battle-rush", "hubs/classrooms", "hubs/games", "hubs/notifications", "hubs/tournament-chat", "hubs/tournament-spectators"];
    private static readonly string[] ApprovedAnonymousHubRoutes = ["hubs/tournament-spectators"];
    private readonly PublicApiFactory _factory;
    private readonly HttpClient _client;

    public PublicApiTests(PublicApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public void AdministrativeEndpointPolicies_AreFixedToTheirApprovedScopes()
    {
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .Where(endpoint => endpoint.RoutePattern.RawText?.TrimStart('/').StartsWith("api/v1/admin", StringComparison.Ordinal) == true)
            .ToArray();

        Assert.NotEmpty(endpoints);
        foreach (var endpoint in endpoints)
        {
            var route = endpoint.RoutePattern.RawText!.TrimStart('/');
            Assert.DoesNotContain(endpoint.Metadata, metadata => metadata is IAllowAnonymous);
            var authorization = endpoint.Metadata.OfType<IAuthorizeData>().ToArray();

            if (route.StartsWith("api/v1/admin/academies", StringComparison.Ordinal) || route.StartsWith("api/v1/admin/payments", StringComparison.Ordinal) || route == "api/v1/admin/reference/countries")
            {
                Assert.Contains(authorization, item => item.Policy == "Backoffice");
                continue;
            }

            if (route.StartsWith("api/v1/admin/audit", StringComparison.Ordinal))
            {
                Assert.Contains(authorization, item => item.Policy == "AuditAdministration");
                continue;
            }

            if (route.StartsWith("api/v1/admin/migration", StringComparison.Ordinal))
            {
                Assert.Contains(authorization, item => item.Policy == "MigrationAdministration");
                continue;
            }

            if (route.StartsWith("api/v1/admin/operations", StringComparison.Ordinal)
                || route.StartsWith("api/v1/admin/system/database-schema", StringComparison.Ordinal)
                || route.StartsWith("api/v1/admin/system/notification-outbox", StringComparison.Ordinal)
                || route.StartsWith("api/v1/admin/system/application", StringComparison.Ordinal)
                || route.StartsWith("api/v1/admin/system/entities", StringComparison.Ordinal)
                || route.StartsWith("api/v1/admin/mercadopago", StringComparison.Ordinal))
            {
                Assert.Contains(authorization, item => item.Policy == "TechnicalOperations");
                continue;
            }

            if (route.StartsWith("api/v1/admin/tournaments", StringComparison.Ordinal))
            {
                Assert.Contains(authorization, item => item.Policy == "SystemAdministration");
                continue;
            }

            if (route.StartsWith("api/v1/admin/users/{userId:guid}", StringComparison.Ordinal))
            {
                Assert.Contains(authorization, item => item.Policy == "UserAdministration");
                continue;
            }

            if (route.StartsWith("api/v1/admin/security/roles", StringComparison.Ordinal))
            {
                Assert.Contains(authorization, item => item.Policy == "UserAdministration");
                continue;
            }

            if (route.StartsWith("api/v1/admin/users", StringComparison.Ordinal))
            {
                Assert.Contains(authorization, item => item.Policy == "UserDirectoryRead");
                continue;
            }

            Assert.Contains(authorization, item => item.Policy == "SystemAdministration");
        }
    }

    [Fact]
    public void GoogleProviderAndApplicationCallbacks_DoNotShareTheSameRoute()
    {
        var callback = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Single(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()?.ActionName == nameof(AuthController.GoogleCallback));

        Assert.Equal("api/v1/auth/google/complete", callback.RoutePattern.RawText);
        Assert.NotEqual("api/v1/auth/google/callback", callback.RoutePattern.RawText);
    }

    [Fact]
    public async Task SharedAuthorizationPolicies_EnforceTheCanonicalLeastPrivilegeRoleMatrix()
    {
        var provider = _factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        var expectedRoles = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Backoffice"] = [SystemRole.AcademyOwner.ToString(), SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()],
            ["MigrationAdministration"] = [SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()],
            ["AuditAdministration"] = [SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()],
            ["SystemAdministration"] = [SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()],
            ["TechnicalOperations"] = [SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()],
            ["UserDirectoryRead"] = [SystemRole.Administrator.ToString(), SystemRole.Architect.ToString(), SystemRole.OperationsAssistant.ToString()],
            ["UserAdministration"] = [SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()]
        };

        foreach (var (policyName, expected) in expectedRoles)
        {
            var policy = await provider.GetPolicyAsync(policyName);
            var roles = Assert.Single(policy!.Requirements.OfType<RolesAuthorizationRequirement>()).AllowedRoles
                .OrderBy(role => role, StringComparer.Ordinal)
                .ToArray();
            Assert.Equal(expected.OrderBy(role => role, StringComparer.Ordinal), roles);
        }
    }

    [Fact]
    public async Task EveryGlobalAdministrativeRoute_RejectsAcademyOwnersAndTeachers()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"global-owner-{Guid.NewGuid():N}@local.test", "Propietario aislado", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        var teacher = UserAccount.Create($"global-teacher-{Guid.NewGuid():N}@local.test", "Docente aislado", now);
        teacher.AddRole(SystemRole.Teacher, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, teacher);
            await db.SaveChangesAsync();
        }

        var routes = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .Select(endpoint => new { Route = endpoint.RoutePattern.RawText?.TrimStart('/'), Methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [] })
            .Where(item => item.Route?.StartsWith("api/v1/admin", StringComparison.Ordinal) == true)
            .Where(item => !item.Route!.Contains(":regex(", StringComparison.Ordinal))
            .Where(item => !item.Route!.StartsWith("api/v1/admin/academies", StringComparison.Ordinal)
                && !item.Route.StartsWith("api/v1/admin/payments", StringComparison.Ordinal)
                && item.Route != "api/v1/admin/reference/countries")
            .SelectMany(item => item.Methods.Select(method => (Method: method, Route: item.Route!)))
            .Distinct()
            .ToArray();

        Assert.NotEmpty(routes);
        foreach (var (role, userId) in new[] { (SystemRole.AcademyOwner, owner.Id), (SystemRole.Teacher, teacher.Id) })
        {
            foreach (var route in routes)
            {
                var path = "/" + Regex.Replace(route.Route, "\\{[^}]+\\}", _ => Guid.NewGuid().ToString());
                using var request = new HttpRequestMessage(new HttpMethod(route.Method), path);
                if (route.Method is "POST" or "PUT" or "PATCH") request.Content = JsonContent.Create(new { });
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
                var response = await _client.SendAsync(request);
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }
    }

    [Fact]
    public async Task Architect_HasGlobalAdministrationAndTechnicalOperations()
    {
        var now = DateTimeOffset.UtcNow;
        var architect = UserAccount.Create($"technical-architect-{Guid.NewGuid():N}@local.test", "Arquitecto técnico", now);
        architect.AddRole(SystemRole.Architect, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(architect);
            await db.SaveChangesAsync();
        }

        var technicalRoutes = new[]
        {
            "/api/v1/admin/operations/metrics",
            "/api/v1/admin/operations/health",
            "/api/v1/admin/operations/recovery-readiness",
            "/api/v1/admin/system/database-schema",
            "/api/v1/admin/system/notification-outbox",
            "/api/v1/admin/system/application",
            "/api/v1/admin/system/entities"
        };
        var functionalGlobalRoutes = new[] { "/api/v1/admin/users", "/api/v1/admin/summary", "/api/v1/admin/academies" };

        foreach (var (role, userId) in new[] { (SystemRole.Architect, architect.Id) })
        {
            foreach (var route in technicalRoutes)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, route);
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
                var response = await _client.SendAsync(request);
                Assert.True(response.IsSuccessStatusCode, $"{role} must read {route}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
            }

            foreach (var route in functionalGlobalRoutes)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, route);
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
                var response = await _client.SendAsync(request);
                Assert.True(response.IsSuccessStatusCode, $"{role} must administer {route}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
            }
        }
    }

    [Fact]
    public async Task Administrator_CanPersistExternalServiceSettingsWithTheCanonicalJwtSubjectClaim()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"service-settings-{Guid.NewGuid():N}@local.test", "Administrador de integraciones", now);
        administrator.AddRole(SystemRole.Administrator, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.Administrator, administrator.Id);
        using var smtp = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/smtp")
        {
            Content = JsonContent.Create(new SaveSmtpConfigurationRequest(false, "smtp.local.test", 25, false, "sender", null, "sender@local.test", "ChessFace"))
        };
        smtp.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        using var smtpResponse = await _client.SendAsync(smtp);
        Assert.Equal(HttpStatusCode.OK, smtpResponse.StatusCode);

        using var mercadoPago = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/mercadopago")
        {
            Content = JsonContent.Create(new SaveMercadoPagoConfigurationRequest(false, false, null, null, ""))
        };
        mercadoPago.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        using var mercadoPagoResponse = await _client.SendAsync(mercadoPago);
        Assert.Equal(HttpStatusCode.OK, mercadoPagoResponse.StatusCode);
    }

    [Fact]
    public async Task BackofficeAuthorizationMatrix_CoversSixProfilesAcrossTwoIsolatedAcademies()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"matrix-player-{Guid.NewGuid():N}@local.test", "Jugador matriz", now);
        var student = UserAccount.Create($"matrix-student-{Guid.NewGuid():N}@local.test", "Alumno matriz", now);
        student.AddRole(SystemRole.Student, now);
        var teacher = UserAccount.Create($"matrix-teacher-{Guid.NewGuid():N}@local.test", "Docente matriz", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var owner = UserAccount.Create($"matrix-owner-{Guid.NewGuid():N}@local.test", "Propietario matriz", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        var administrator = UserAccount.Create($"matrix-administrator-{Guid.NewGuid():N}@local.test", "Administrador matriz", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var technical = UserAccount.Create($"matrix-technical-{Guid.NewGuid():N}@local.test", "Arquitecto matriz", now);
        technical.AddRole(SystemRole.Architect, now);
        var academyA = Academy.Create($"MATRIX-A-{Guid.NewGuid():N}", "Academia matriz A", null, owner.Id, null, null, null, null, null, now);
        var academyB = Academy.Create($"MATRIX-B-{Guid.NewGuid():N}", "Academia matriz B", null, administrator.Id, null, null, null, null, null, now);

        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(player, student, teacher, owner, administrator, technical);
            db.Academies.AddRange(academyA, academyB);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> GetAsync(SystemRole role, Guid userId, string route)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, route);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
            return await _client.SendAsync(request);
        }

        using (var playerManagement = await GetAsync(SystemRole.Player, player.Id, "/api/v1/management/academies"))
            Assert.Equal(HttpStatusCode.OK, playerManagement.StatusCode);
        using (var studentManagement = await GetAsync(SystemRole.Student, student.Id, "/api/v1/management/academies"))
            Assert.Equal(HttpStatusCode.OK, studentManagement.StatusCode);
        using (var teacherMine = await GetAsync(SystemRole.Teacher, teacher.Id, "/api/v1/teaching/mine"))
            Assert.Equal(HttpStatusCode.OK, teacherMine.StatusCode);

        using (var playerGlobal = await GetAsync(SystemRole.Player, player.Id, "/api/v1/admin/summary"))
            Assert.Equal(HttpStatusCode.Forbidden, playerGlobal.StatusCode);
        using (var studentAcademy = await GetAsync(SystemRole.Student, student.Id, $"/api/v1/admin/academies/{academyA.Id}"))
            Assert.Equal(HttpStatusCode.Forbidden, studentAcademy.StatusCode);

        using (var ownerList = await GetAsync(SystemRole.AcademyOwner, owner.Id, "/api/v1/admin/academies"))
        {
            Assert.Equal(HttpStatusCode.OK, ownerList.StatusCode);
            var visible = await ownerList.Content.ReadFromJsonAsync<AcademyDto[]>();
            Assert.Equal([academyA.Id], visible!.Select(item => item.Id));
        }
        using (var ownerOwn = await GetAsync(SystemRole.AcademyOwner, owner.Id, $"/api/v1/admin/academies/{academyA.Id}"))
            Assert.Equal(HttpStatusCode.OK, ownerOwn.StatusCode);
        using (var ownerForeign = await GetAsync(SystemRole.AcademyOwner, owner.Id, $"/api/v1/admin/academies/{academyB.Id}"))
            Assert.Equal(HttpStatusCode.NotFound, ownerForeign.StatusCode);
        using (var ownerGlobal = await GetAsync(SystemRole.AcademyOwner, owner.Id, "/api/v1/admin/summary"))
            Assert.Equal(HttpStatusCode.Forbidden, ownerGlobal.StatusCode);

        using (var administratorGlobal = await GetAsync(SystemRole.Administrator, administrator.Id, "/api/v1/admin/summary"))
            Assert.Equal(HttpStatusCode.OK, administratorGlobal.StatusCode);
        using (var administratorAcademies = await GetAsync(SystemRole.Administrator, administrator.Id, "/api/v1/admin/academies"))
        {
            Assert.Equal(HttpStatusCode.OK, administratorAcademies.StatusCode);
            var visible = await administratorAcademies.Content.ReadFromJsonAsync<AcademyDto[]>();
            Assert.Contains(visible!, item => item.Id == academyA.Id);
            Assert.Contains(visible!, item => item.Id == academyB.Id);
        }

        using (var technicalHealth = await GetAsync(SystemRole.Architect, technical.Id, "/api/v1/admin/operations/health"))
            Assert.Equal(HttpStatusCode.OK, technicalHealth.StatusCode);
        using (var technicalGlobal = await GetAsync(SystemRole.Architect, technical.Id, "/api/v1/admin/summary"))
            Assert.Equal(HttpStatusCode.OK, technicalGlobal.StatusCode);
        using (var technicalAcademy = await GetAsync(SystemRole.Architect, technical.Id, $"/api/v1/admin/academies/{academyA.Id}"))
            Assert.Equal(HttpStatusCode.OK, technicalAcademy.StatusCode);
    }

    [Fact]
    public async Task OwnerSelfService_CreatesAndOperatesOnlyItsOwnAcademyEndToEnd()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"self-service-owner-{Guid.NewGuid():N}@local.test", "Propietaria autogestión", now);
        var teacher = UserAccount.Create($"self-service-teacher-{Guid.NewGuid():N}@local.test", "Docente autogestión", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var foreignOwner = UserAccount.Create($"self-service-foreign-{Guid.NewGuid():N}@local.test", "Propietaria ajena", now);
        foreignOwner.AddRole(SystemRole.AcademyOwner, now);
        var foreignAcademy = Academy.Create($"SELF-FOREIGN-{Guid.NewGuid():N}", "Academia ajena", null, foreignOwner.Id, null, null, null, null, null, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, teacher, foreignOwner);
            db.Academies.Add(foreignAcademy);
            await db.SaveChangesAsync();
        }

        var playerToken = CreateToken(SystemRole.Player, owner.Id);
        using (var countries = new HttpRequestMessage(HttpMethod.Get, "/api/v1/management/countries"))
        {
            countries.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", playerToken);
            var countriesResponse = await _client.SendAsync(countries);
            Assert.Equal(HttpStatusCode.OK, countriesResponse.StatusCode);
            Assert.NotNull(await countriesResponse.Content.ReadFromJsonAsync<CountryDto[]>());
        }
        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/management/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest(null, "Academia de autogestión", "Creada desde Mi gestión.", null, null, null, "contacto@academy.local.test", null, null, null, null, "contacto@academy.local.test", null, null, null, null))
        };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", playerToken);
        var createResponse = await _client.SendAsync(createAcademy);
        Assert.True(createResponse.IsSuccessStatusCode, await createResponse.Content.ReadAsStringAsync());
        var academy = (await createResponse.Content.ReadFromJsonAsync<AcademyDto>())!;
        Assert.NotNull(academy.Owner);
        Assert.Equal(owner.Id, academy.Owner!.Id);
        Assert.Equal(owner.DisplayName, academy.Owner.DisplayName);
        Assert.Equal(owner.UserName, academy.Owner.UserName);

        using (var verification = _factory.Services.CreateScope())
        {
            var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(owner.Id, (await db.Academies.SingleAsync(item => item.Id == academy.Id)).OwnerUserId);
            Assert.Contains(await db.UserRoles.Where(item => item.UserId == owner.Id).ToArrayAsync(), item => item.Role == SystemRole.AcademyOwner);
        }

        using (var ownManagement = new HttpRequestMessage(HttpMethod.Get, "/api/v1/management/academies"))
        {
            ownManagement.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", playerToken);
            var response = await _client.SendAsync(ownManagement);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var listedAcademy = Assert.Single((await response.Content.ReadFromJsonAsync<AcademyDto[]>())!, item => item.Id == academy.Id);
            Assert.NotNull(listedAcademy.Owner);
            Assert.Equal(owner.Id, listedAcademy.Owner!.Id);
        }

        var ownerToken = CreateToken(SystemRole.AcademyOwner, owner.Id);
        async Task<T> PostAsOwnerAsync<T>(string route, object body)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(body) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<T>())!;
        }

        var course = await PostAsOwnerAsync<CourseDto>($"/api/v1/admin/academies/{academy.Id}/courses", new CreateCourseRequest("SELF-SERVICE", "Curso propio", "Curso creado por la propietaria."));
        var startsAt = now.AddDays(1);
        var offering = await PostAsOwnerAsync<CourseOfferingDto>($"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/offerings", new CreateCourseOfferingRequest(teacher.Id, "Oferta propia", null, startsAt, startsAt.AddDays(7), 0m, 1, 12, "Sábados"));
        var session = await PostAsOwnerAsync<ClassroomSessionDto>($"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions", new CreateClassroomSessionRequest(startsAt.AddHours(1), startsAt.AddHours(2)));
        Assert.Equal(academy.Id, course.AcademyId);
        Assert.Equal(academy.Id, offering.AcademyId);
        Assert.Equal(academy.Id, session.AcademyId);

        using var foreignRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{foreignAcademy.Id}");
        foreignRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignRead)).StatusCode);
    }

    [Fact]
    public async Task AcademyTournamentOperations_RequireTheOwningAcademyScopeAndOperationCapability()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var ownerA = UserAccount.Create($"academy-tournament-owner-a-{suffix}@local.test", "Propietaria A", now);
        ownerA.AddRole(SystemRole.AcademyOwner, now);
        var ownerB = UserAccount.Create($"academy-tournament-owner-b-{suffix}@local.test", "Propietaria B", now);
        ownerB.AddRole(SystemRole.AcademyOwner, now);
        var administrator = UserAccount.Create($"academy-tournament-admin-{suffix}@local.test", "Administradora", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var academyA = Academy.Create($"ACA-TOURNAMENT-A-{suffix}", "Academia torneo A", null, ownerA.Id, null, null, null, null, null, now);
        var academyB = Academy.Create($"ACA-TOURNAMENT-B-{suffix}", "Academia torneo B", null, ownerB.Id, null, null, null, null, null, now);
        var tournament = Tournament.Create($"ACA-TOURNAMENT-{suffix}", "Torneo de academia", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Private");

        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(ownerA, ownerB, administrator);
            db.Academies.AddRange(academyA, academyB);
            db.Tournaments.Add(tournament);
            db.AcademyTournamentAssignments.Add(AcademyTournamentAssignment.Create(academyA.Id, tournament.Id, now));
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> SendAsync(HttpMethod method, Guid academyId, SystemRole role, Guid userId)
        {
            var request = new HttpRequestMessage(method, $"/api/v1/admin/academies/{academyId}/tournaments/{tournament.Id}" + (method == HttpMethod.Post ? "/cancel" : string.Empty));
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
            return await _client.SendAsync(request);
        }

        using (var directRead = _factory.Services.CreateScope())
            _ = await directRead.ServiceProvider.GetRequiredService<IAcademyAdministrationService>().GetAcademyTournamentAsync(academyA.Id, tournament.Id, ownerA.Id, CancellationToken.None);

        using (var ownerRead = await SendAsync(HttpMethod.Get, academyA.Id, SystemRole.AcademyOwner, ownerA.Id))
            Assert.True(ownerRead.IsSuccessStatusCode, await ownerRead.Content.ReadAsStringAsync());

        using (var foreignRead = await SendAsync(HttpMethod.Get, academyA.Id, SystemRole.AcademyOwner, ownerB.Id))
            Assert.Equal(HttpStatusCode.NotFound, foreignRead.StatusCode);

        using (var foreignOperation = await SendAsync(HttpMethod.Post, academyA.Id, SystemRole.AcademyOwner, ownerB.Id))
            Assert.Equal(HttpStatusCode.NotFound, foreignOperation.StatusCode);

        using (var wrongRelation = await SendAsync(HttpMethod.Post, academyB.Id, SystemRole.Administrator, administrator.Id))
            Assert.Equal(HttpStatusCode.NotFound, wrongRelation.StatusCode);

        using (var administratorOperation = await SendAsync(HttpMethod.Post, academyA.Id, SystemRole.Administrator, administrator.Id))
            Assert.Equal(HttpStatusCode.NoContent, administratorOperation.StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(TournamentStatus.Cancelled, (await verificationDb.Tournaments.SingleAsync(item => item.Id == tournament.Id)).Status);
    }

    [Fact]
    public async Task AcademyVerticalJourney_CourseOfferingEnrollmentPaymentAndClassroom_EnforcesEveryActorBoundary()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"aca11-owner-{suffix}@local.test", "Propietaria vertical", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        var foreignOwner = UserAccount.Create($"aca11-foreign-owner-{suffix}@local.test", "Propietaria ajena", now);
        foreignOwner.AddRole(SystemRole.AcademyOwner, now);
        var teacher = UserAccount.Create($"aca11-teacher-{suffix}@local.test", "Docente vertical", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"aca11-student-{suffix}@local.test", "Alumno vertical", now);
        student.AddRole(SystemRole.Student, now);
        var visitor = UserAccount.Create($"aca11-visitor-{suffix}@local.test", "Visitante vertical", now);
        var administrator = UserAccount.Create($"aca11-administrator-{suffix}@local.test", "Administradora vertical", now);
        administrator.AddRole(SystemRole.Administrator, now);

        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, foreignOwner, teacher, student, visitor, administrator);
            await db.SaveChangesAsync();
        }

        async Task<T> SendAsAsync<T>(HttpMethod method, string route, SystemRole role, Guid userId, object? body = null)
        {
            using var request = new HttpRequestMessage(method, route);
            if (body is not null) request.Content = JsonContent.Create(body);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, $"{method} {route}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
            return (await response.Content.ReadFromJsonAsync<T>())!;
        }

        var ownerToken = CreateToken(SystemRole.AcademyOwner, owner.Id);
        var academy = await SendAsAsync<AcademyDto>(HttpMethod.Post, "/api/v1/admin/academies", SystemRole.AcademyOwner, owner.Id,
            new CreateAcademyRequest(null, "Academia recorrido", "Vertical ACA-11", null, null, null, null, null, null, null, null, null, null, null, null, null));
        var course = await SendAsAsync<CourseDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses", SystemRole.AcademyOwner, owner.Id,
            new CreateCourseRequest($"ACA11-{suffix[..8]}", "Curso recorrido", "Curso de aceptación local"));
        var offering = await SendAsAsync<CourseOfferingDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/offerings", SystemRole.AcademyOwner, owner.Id,
            new CreateCourseOfferingRequest(teacher.Id, "Grupo recorrido", null, now.AddDays(-1), now.AddDays(14), 75m, 3, 4, "Martes y jueves"));
        _ = await SendAsAsync<CourseOfferingDto>(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/publication", SystemRole.AcademyOwner, owner.Id,
            new UpdateCourseOfferingPublicationRequest(true));

        var enrollment = await SendAsAsync<EnrollmentDto>(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/enroll", SystemRole.Student, student.Id);
        Assert.Equal("Pending", enrollment.Status);
        var submittedPayment = await SendAsAsync<StudentPaymentDto>(HttpMethod.Post, "/api/v1/learning/payments", SystemRole.Student, student.Id,
            new SubmitEnrollmentPaymentRequest(enrollment.Id, $"ACA11-{suffix}", null));
        Assert.Equal("Submitted", submittedPayment.PaymentStatus);
        var paymentId = Assert.IsType<Guid>(submittedPayment.PaymentId);

        _ = await SendAsAsync<AcademyPaymentDto>(HttpMethod.Put, $"/api/v1/admin/payments/{paymentId}/review", SystemRole.AcademyOwner, owner.Id,
            new ReviewEnrollmentPaymentRequest(true, "Pago validado en el recorrido local."));
        var session = await SendAsAsync<ClassroomSessionDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions", SystemRole.AcademyOwner, owner.Id,
            new CreateClassroomSessionRequest(now.AddMinutes(-15), now.AddHours(1)));
        var ownerOverview = await SendAsAsync<AdminClassroomOverviewDto[]>(HttpMethod.Get, "/api/v1/admin/academies/classroom-overview", SystemRole.AcademyOwner, owner.Id);
        var ownerClassroom = Assert.Single(ownerOverview, item => item.SessionId == session.Id);
        Assert.Equal(academy.Id, ownerClassroom.AcademyId);
        Assert.Equal(owner.Id, ownerClassroom.OwnerUserId);
        Assert.Equal(course.Id, ownerClassroom.CourseId);
        Assert.Equal(offering.Id, ownerClassroom.OfferingId);
        Assert.Equal("Propietaria vertical", ownerClassroom.OwnerDisplayName);
        var foreignOwnerOverview = await SendAsAsync<AdminClassroomOverviewDto[]>(HttpMethod.Get, "/api/v1/admin/academies/classroom-overview", SystemRole.AcademyOwner, foreignOwner.Id);
        Assert.DoesNotContain(foreignOwnerOverview, item => item.SessionId == session.Id);
        var administratorOverview = await SendAsAsync<AdminClassroomOverviewDto[]>(HttpMethod.Get, "/api/v1/admin/academies/classroom-overview", SystemRole.Administrator, administrator.Id);
        Assert.Contains(administratorOverview, item => item.SessionId == session.Id);
        using (var ownerCannotStart = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/open"))
        {
            ownerCannotStart.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(ownerCannotStart)).StatusCode);
        }
        _ = await SendAsAsync<TeacherClassroomSessionDto>(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/open", SystemRole.Teacher, teacher.Id);

        var teacherBoard = await SendAsAsync<ClassroomBoardDto>(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/board", SystemRole.Teacher, teacher.Id);
        var studentBoard = await SendAsAsync<ClassroomBoardDto>(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board", SystemRole.Student, student.Id);
        Assert.Equal(teacherBoard.Fen, studentBoard.Fen);
        _ = await SendAsAsync<ClassroomAttendanceDto>(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/attendance/join", SystemRole.Student, student.Id);
        var assignedBoard = await SendAsAsync<ClassroomBoardDto>(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/board/controllers", SystemRole.Teacher, teacher.Id,
            new AssignClassroomBoardControllerRequest("white", student.Id, teacherBoard.Revision));
        Assert.Equal(student.Id, assignedBoard.WhiteControllerUserId);
        Assert.Equal(teacher.Id, assignedBoard.BlackControllerUserId);
        Assert.Equal("Alumno vertical", assignedBoard.WhiteControllerName);

        using (var teacherCannotMoveStudentColor = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/moves")
        {
            Content = JsonContent.Create(new MakeClassroomBoardMoveRequest("e2", "e4", null, assignedBoard.Revision))
        })
        {
            teacherCannotMoveStudentColor.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(teacherCannotMoveStudentColor)).StatusCode);
        }
        var movedByStudent = await SendAsAsync<ClassroomBoardDto>(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/board/moves", SystemRole.Student, student.Id,
            new MakeClassroomBoardMoveRequest("e2", "e4", null, assignedBoard.Revision));
        Assert.Equal("e2", movedByStudent.LastMoveFrom);
        Assert.Equal("e4", movedByStudent.LastMoveTo);

        var resetBoard = await SendAsAsync<ClassroomBoardDto>(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/board/controllers", SystemRole.Teacher, teacher.Id,
            new AssignClassroomBoardControllerRequest("trainer", null, movedByStudent.Revision));
        Assert.Equal(teacher.Id, resetBoard.WhiteControllerUserId);
        Assert.Equal(teacher.Id, resetBoard.BlackControllerUserId);
        var synchronizedBoard = await SendAsAsync<ClassroomBoardSynchronizationDto>(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/synchronize", SystemRole.Teacher, teacher.Id);
        Assert.NotEqual(Guid.Empty, synchronizedBoard.SynchronizationId);
        Assert.Equal(resetBoard.Fen, synchronizedBoard.Board.Fen);
        Assert.Equal(resetBoard.Revision, synchronizedBoard.Board.Revision);
        var boardAfterSynchronization = await SendAsAsync<ClassroomBoardDto>(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/board", SystemRole.Teacher, teacher.Id);
        Assert.Equal(resetBoard.Revision, boardAfterSynchronization.Revision);

        async Task<HttpStatusCode> StatusAsAsync(string route, SystemRole role, Guid userId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, route);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
            return (await _client.SendAsync(request)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.NotFound, await StatusAsAsync($"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions", SystemRole.AcademyOwner, foreignOwner.Id));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsAsync($"/api/v1/learning/classroom-sessions/{session.Id}/board", SystemRole.Player, visitor.Id));

        _ = await SendAsAsync<TeacherClassroomSessionDto>(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/close", SystemRole.Teacher, teacher.Id);
        var historicalBoard = await SendAsAsync<ClassroomBoardDto>(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board", SystemRole.Student, student.Id);
        var historicalAnnotations = await SendAsAsync<ClassroomBoardAnnotationsDto>(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board/annotations", SystemRole.Student, student.Id);
        Assert.Equal(boardAfterSynchronization.Fen, historicalBoard.Fen);
        Assert.Equal(session.Id, historicalAnnotations.ClassroomSessionId);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var persistedEnrollment = await verificationDb.Enrollments.SingleAsync(item => item.Id == enrollment.Id);
        Assert.Equal(EnrollmentStatus.Active, persistedEnrollment.Status);
        Assert.Equal(2, persistedEnrollment.AvailableSessions);
        Assert.Equal(PaymentStatus.Approved, (await verificationDb.EnrollmentPayments.SingleAsync(item => item.Id == paymentId)).Status);
    }

    [Fact]
    public async Task AcademyTournamentJourney_RegistersPlayersStartsRoundAndCreatesScopedGames()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"aca11-tournament-owner-{suffix}@local.test", "Propietaria torneo", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        var playerOne = UserAccount.Create($"aca11-tournament-one-{suffix}@local.test", "Jugador uno", now);
        var playerTwo = UserAccount.Create($"aca11-tournament-two-{suffix}@local.test", "Jugador dos", now);
        var outsider = UserAccount.Create($"aca11-tournament-outsider-{suffix}@local.test", "Jugador ajeno", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, playerOne, playerTwo, outsider);
            for (var index = 0; index < 3; index++)
            {
                var completedGame = Game.Create(
                    playerOne.Id,
                    playerTwo.Id,
                    "standard",
                    "5+0",
                    300_000,
                    "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
                    now.AddDays(-index - 1));
                completedGame.Resign(playerTwo.Id, now.AddDays(-index - 1).AddMinutes(1));
                db.Games.Add(completedGame);
            }
            await db.SaveChangesAsync();
        }

        async Task<T> SendAsAsync<T>(HttpMethod method, string route, SystemRole role, Guid userId, object? body = null)
        {
            using var request = new HttpRequestMessage(method, route);
            if (body is not null) request.Content = JsonContent.Create(body);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, $"{method} {route}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
            return (await response.Content.ReadFromJsonAsync<T>())!;
        }

        var academy = await SendAsAsync<AcademyDto>(HttpMethod.Post, "/api/v1/admin/academies", SystemRole.AcademyOwner, owner.Id,
            new CreateAcademyRequest(null, "Academia torneo recorrido", null, null, null, null, null, null, null, null, null, null, null, null, null, null));
        var tournamentConfiguration = await SendAsAsync<AcademyTournamentConfigurationDto>(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/tournaments/configuration", SystemRole.AcademyOwner, owner.Id);
        Assert.Contains(tournamentConfiguration.Variants, item => item.Code == "standard");
        Assert.Contains(tournamentConfiguration.Modes, item => item.Code == "rapid" && item.TimeControls.Any(control => control.InitialMinutes == 10 && control.IncrementSeconds == 0));
        var tournament = await SendAsAsync<AcademyTournamentDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/tournaments", SystemRole.AcademyOwner, owner.Id,
            new CreateAcademyTournamentRequest("CODIGO-MANUAL-IGNORADO", "Torneo recorrido", now.AddMinutes(-1), now.AddDays(1), "Swiss", "rapid", "standard", null, 600, 0, 1, 0, 3000, 2, 4, "Public"));
        Assert.Matches("^[0-9]{6}$", tournament.Code);
        Assert.NotEqual("CODIGO-MANUAL-IGNORADO", tournament.Code);
        var academyTournaments = await SendAsAsync<AcademyTournamentDto[]>(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/tournaments", SystemRole.AcademyOwner, owner.Id);
        Assert.Contains(academyTournaments, item => item.Id == tournament.Id);

        _ = await SendAsAsync<TournamentRegistrationDto>(HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/registrations/me", SystemRole.Player, playerOne.Id);
        _ = await SendAsAsync<TournamentRegistrationDto>(HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/registrations/me", SystemRole.Player, playerTwo.Id);
        var round = await SendAsAsync<TournamentRoundDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/tournaments/{tournament.Id}/start", SystemRole.AcademyOwner, owner.Id);
        Assert.Equal(1, round.Number);
        Assert.NotEmpty(round.Pairings);

        using (var outsiderStart = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/tournaments/{tournament.Id}/start"))
        {
            outsiderStart.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(outsiderStart)).StatusCode);
        }

        var detail = await SendAsAsync<AcademyTournamentDetailDto>(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/tournaments/{tournament.Id}", SystemRole.AcademyOwner, owner.Id);
        Assert.Single(detail.Rounds);
        Assert.Contains(detail.Rounds.Single().Pairings, pairing => pairing.GameId.HasValue);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
        var gameId = detail.Rounds.Single().Pairings.Single().GameId;
        Assert.True(gameId.HasValue);
        Assert.Equal("Tournament", (await verificationDb.Games.SingleAsync(item => item.Id == gameId.Value)).Origin);
    }

    [Fact]
    public async Task ExceptionHandler_ProducesTheUniformSafeProblemContractFor400_409_422And500()
    {
        var handler = Assert.Single(_factory.Services.GetServices<IExceptionHandler>());

        async Task<(DefaultHttpContext Context, JsonDocument Body)> InvokeAsync(Exception exception)
        {
            var context = new DefaultHttpContext { RequestServices = _factory.Services, TraceIdentifier = $"errors_{Guid.NewGuid():N}" };
            context.Request.Headers.Accept = "application/problem+json";
            context.Response.Body = new MemoryStream();
            Assert.True(await handler.TryHandleAsync(context, exception, CancellationToken.None));
            context.Response.Body.Position = 0;
            return (context, await JsonDocument.ParseAsync(context.Response.Body));
        }

        var cases = new (Exception Exception, int Status, string Code)[]
        {
            (new BadHttpRequestException("Malformed input."), StatusCodes.Status400BadRequest, "request.invalid"),
            (new DomainException("game.concurrent_update", "The internal command state must not be leaked."), StatusCodes.Status409Conflict, "game.concurrent_update"),
            (new DomainException("identity.weak_password", "Password policy did not pass."), StatusCodes.Status422UnprocessableEntity, "identity.weak_password"),
            (new InvalidOperationException("Sensitive implementation detail."), StatusCodes.Status500InternalServerError, "server.unexpected")
        };

        foreach (var testCase in cases)
        {
            var (context, problem) = await InvokeAsync(testCase.Exception);
            using (problem)
            {
                Assert.Equal(testCase.Status, context.Response.StatusCode);
                Assert.StartsWith("application/problem+json", context.Response.ContentType, StringComparison.OrdinalIgnoreCase);
                Assert.Equal(testCase.Status, problem.RootElement.GetProperty("status").GetInt32());
                Assert.Equal(testCase.Code, problem.RootElement.GetProperty("code").GetString());
                Assert.Equal(context.TraceIdentifier, problem.RootElement.GetProperty("correlationId").GetString());
                if (testCase.Status == StatusCodes.Status500InternalServerError)
                {
                    Assert.False(problem.RootElement.TryGetProperty("detail", out _));
                    Assert.DoesNotContain("Sensitive implementation detail", problem.RootElement.GetRawText(), StringComparison.Ordinal);
                }
            }
        }
    }

    [Fact]
    public async Task CountryCatalog_SuppressesAnUnsafeHistoricFlagPath()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"country-flag-admin-{Guid.NewGuid():N}@local.test", "Administradora de banderas", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var country = ReferenceCountry.Create($"FLG-{Guid.NewGuid():N}"[..30], "Bandera histórica", "https://legacy.example.test/flag.png");
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.ReferenceCountries.Add(country);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reference/countries");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var response = await _client.SendAsync(request);

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var countries = await response.Content.ReadFromJsonAsync<CountryDto[]>();
        Assert.Null(countries!.Single(item => item.Id == country.Id).FlagImagePath);
    }

    [Fact]
    public async Task RemovingTeacherRole_RevokesAnAlreadyIssuedTeachingToken()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"role-admin-{Guid.NewGuid():N}@local.test", "Administradora de roles", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var teacher = UserAccount.Create($"role-teacher-{Guid.NewGuid():N}@local.test", "Docente revocado", now);
        teacher.AddRole(SystemRole.Teacher, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, teacher);
            await db.SaveChangesAsync();
        }

        var issuedTeacherToken = CreateToken(SystemRole.Teacher, teacher.Id);
        using (var removeRole = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{teacher.Id}/roles")
        {
            Content = JsonContent.Create(new UpdateUserRolesRequest([SystemRole.Player.ToString()]))
        })
        {
            removeRole.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(removeRole)).StatusCode);
        }

        using var staleTeachingRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/teaching/mine");
        staleTeachingRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", issuedTeacherToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(staleTeachingRequest)).StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var updatedTeacher = await verificationDb.Users.Include(item => item.Roles).SingleAsync(item => item.Id == teacher.Id);
        Assert.Equal(1, updatedTeacher.SessionVersion);
        Assert.DoesNotContain(updatedTeacher.Roles, item => item.Role == SystemRole.Teacher);
        Assert.Contains(updatedTeacher.Roles, item => item.Role == SystemRole.Player);
        Assert.Contains(await verificationDb.AuditEvents.Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Method == "PUT" && item.Route == $"/api/v1/admin/users/{teacher.Id}/roles" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task UserRoleAdministration_PreservesTheLastActiveAdministrator()
    {
        var now = DateTimeOffset.UtcNow;
        var actor = UserAccount.Create($"role-actor-{Guid.NewGuid():N}@local.test", "Administradora operadora", now);
        var target = UserAccount.Create($"role-target-{Guid.NewGuid():N}@local.test", "Administradora protegida", now);
        target.AddRole(SystemRole.Administrator, now);
        await using var isolatedFactory = new PublicApiFactory();
        using (var scope = isolatedFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(actor, target); await db.SaveChangesAsync();
        }

        using var verification = isolatedFactory.Services.CreateScope();
        var service = verification.ServiceProvider.GetRequiredService<IUserAdministrationService>();
        var remove = await Assert.ThrowsAsync<Chess.Domain.Common.DomainException>(() => service.UpdateRolesAsync(target.Id, new UpdateUserRolesRequest([SystemRole.Player.ToString()]), actor.Id, CancellationToken.None));
        Assert.Equal("identity.last_administrator_required", remove.Code);
        var deactivate = await Assert.ThrowsAsync<Chess.Domain.Common.DomainException>(() => service.UpdateStatusAsync(target.Id, new UpdateUserStatusRequest(false), actor.Id, CancellationToken.None));
        Assert.Equal("identity.last_administrator_required", deactivate.Code);
    }

    [Fact]
    public async Task Administrator_DeactivatesAnotherAccountWithReasonAndRevokesItsSession()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"status-admin-{Guid.NewGuid():N}@local.test", "Administradora de cuentas", now); administrator.AddRole(SystemRole.Administrator, now);
        var target = UserAccount.Create($"status-target-{Guid.NewGuid():N}@local.test", "Cuenta suspendida", now);
        using (var setup = _factory.Services.CreateScope()) { var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>(); db.Users.AddRange(administrator, target); await db.SaveChangesAsync(); }
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{target.Id}/status") { Content = JsonContent.Create(new UpdateUserStatusRequest(false, "Incumplimiento de normas", now.AddDays(1))) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(request)).StatusCode);
        using var verification = _factory.Services.CreateScope(); var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var stored = await verificationDb.Users.SingleAsync(item => item.Id == target.Id);
        Assert.False(stored.IsActive); Assert.Equal("Incumplimiento de normas", stored.DeactivationReason); Assert.NotNull(stored.ReactivateAtUtc);
        Assert.Contains(await verificationDb.UserNotifications.ToArrayAsync(), item => item.RecipientUserId == target.Id && item.Type == "identity.account_deactivated");
    }

    [Fact]
    public async Task FallbackAuthorization_RequiresExplicitAnonymousOptInWhileKeepingApprovedPublicSurfacesAndReadinessAvailable()
    {
        var policyProvider = _factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        var fallback = await policyProvider.GetFallbackPolicyAsync();

        Assert.NotNull(fallback);
        Assert.Contains(fallback.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);

        using var validation = new HttpRequestMessage(HttpMethod.Post, "/api/v1/chess/validate-move")
        {
            Content = JsonContent.Create(new ValidateChessMoveRequest("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", "e2", "e4", null))
        };
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(validation)).StatusCode);
        var readiness = await _client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, readiness.StatusCode);
        Assert.Contains("Healthy", await readiness.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/v1/training/puzzles")).StatusCode);
    }

    [Fact]
    public void ExplicitlyAnonymousControllerAndHubSurfaces_AreLimitedToTheApprovedPublicContract()
    {
        var dataSource = _factory.Services.GetRequiredService<EndpointDataSource>();
        var publicControllerRoutes = dataSource.Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .SelectMany(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods
                .Select(method => $"{method} {endpoint.RoutePattern.RawText!.TrimStart('/')}"))
            .OrderBy(route => route, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(ApprovedAnonymousControllerRoutes, publicControllerRoutes);

        var hubEndpoints = dataSource.Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.TrimStart('/').StartsWith("hubs/", StringComparison.Ordinal) == true)
            .Select(endpoint => new
            {
                Route = endpoint.RoutePattern.RawText!.TrimStart('/').Replace("/negotiate", string.Empty, StringComparison.Ordinal),
                IsPublic = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
            })
            .ToArray();
        Assert.All(hubEndpoints.GroupBy(endpoint => endpoint.Route), group => Assert.Single(group.Select(endpoint => endpoint.IsPublic).Distinct()));
        var hubs = hubEndpoints
            .GroupBy(endpoint => endpoint.Route)
            .Select(group => new { Route = group.Key, IsPublic = group.First().IsPublic })
            .OrderBy(endpoint => endpoint.Route, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(ApprovedHubRoutes, hubs.Select(hub => hub.Route));
        Assert.Equal(ApprovedAnonymousHubRoutes, hubs.Where(hub => hub.IsPublic).Select(hub => hub.Route));
    }

    [Fact]
    public async Task Administrator_UpdatesFullBotConfiguration()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"bot-config-admin-{Guid.NewGuid():N}@local.test", "Administradora de bot", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var category = BotCategory.Create($"BOT-CAT-{Guid.NewGuid():N}", "Categoría de bot", "Configuración", null, 0, PublicationStatus.Active, now);
        var bot = BotProfile.Create(category.Id, $"BOT-{Guid.NewGuid():N}", "Bot inicial", "Configuración inicial", 1, 1200, "level: 1", 0, 2, PublicationStatus.Active, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.BotCategories.Add(category);
            db.Bots.Add(bot);
            await db.SaveChangesAsync();
        }

        var update = new UpdateBackofficeModuleItemRequest(
            "Bot", bot.Code, "Bot avanzado", "Configuración actualizada", "Active",
            Difficulty: 4, Rating: 1850, EngineConfiguration: "level: 6", MinThinkTimeSeconds: 1, MaxThinkTimeSeconds: 5);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{bot.Id}") { Content = JsonContent.Create(update) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));

        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(request)).StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var persisted = await verificationDb.Bots.SingleAsync(item => item.Id == bot.Id);
        Assert.Equal("Bot avanzado", persisted.Name);
        Assert.Equal(4, persisted.Difficulty);
        Assert.Equal(1850, persisted.Rating);
        Assert.Equal("level: 6", persisted.EngineConfiguration);
        Assert.Equal(1, persisted.MinThinkTimeSeconds);
        Assert.Equal(5, persisted.MaxThinkTimeSeconds);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Method == "PUT" && item.Route == $"/api/v1/admin/modules/{bot.Id}" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task ActiveBot_CanBeRetrievedForPractice()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"bot-practice-player-{Guid.NewGuid():N}@local.test", "Jugador de práctica", now);
        var category = BotCategory.Create($"BOT-PRACTICE-CAT-{Guid.NewGuid():N}", "Práctica", "Bots disponibles", null, 0, PublicationStatus.Active, now);
        var bot = BotProfile.Create(category.Id, $"BOT-PRACTICE-{Guid.NewGuid():N}", "Bot disponible", "Listo para práctica", 2, 900, "level: 2", 0, 1, PublicationStatus.Active, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(player);
            db.BotCategories.Add(category);
            db.Bots.Add(bot);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/bots/{bot.Id}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ActiveBotDto>();
        Assert.NotNull(result);
        Assert.Equal(bot.Id, result!.Id);
        Assert.Equal("Bot disponible", result.Name);
    }

    [Fact]
    public async Task Administrator_UpdatesFullLessonConfiguration()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"lesson-config-admin-{Guid.NewGuid():N}@local.test", "Administradora de lección", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var category = LessonCategory.Create($"LESSON-CAT-{Guid.NewGuid():N}", "Categoría de lección", "Configuración", 0, PublicationStatus.Active, now);
        var lesson = Lesson.Create(category.Id, $"LESSON-{Guid.NewGuid():N}", "Lección inicial", "Configuración inicial", 1, "startpos", PublicationStatus.Active, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.LessonCategories.Add(category);
            db.Lessons.Add(lesson);
            await db.SaveChangesAsync();
        }

        var updatedFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var update = new UpdateBackofficeModuleItemRequest("Lesson", lesson.Code, "Lección actualizada", "Configuración actualizada", "Active", Fen: updatedFen, MaximumMoves: 4);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{lesson.Id}") { Content = JsonContent.Create(update) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));

        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(request)).StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var persisted = await verificationDb.Lessons.SingleAsync(item => item.Id == lesson.Id);
        Assert.Equal("Lección actualizada", persisted.Name);
        Assert.Equal(updatedFen, persisted.Fen);
        Assert.Equal(4, persisted.MaximumMoves);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Method == "PUT" && item.Route == $"/api/v1/admin/modules/{lesson.Id}" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Administrator_UpdatesFullTournamentConfigurationBeforeItStarts()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"tournament-config-admin-{Guid.NewGuid():N}@local.test", "Administradora de torneo", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var tournament = Tournament.Create($"CFG-{Guid.NewGuid():N}", "Configuración inicial", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Public");
        var position = GamePositionCatalog.Create($"BOTTOM-{Guid.NewGuid():N}", "Blancas abajo", "Posición legacy", PublicationStatus.Active, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.Tournaments.Add(tournament);
            db.GamePositions.Add(position);
            await db.SaveChangesAsync();
        }

        var updatedStart = now.AddDays(3);
        var updatedEnd = now.AddDays(4);
        var update = new UpdateBackofficeModuleItemRequest(
            "Tournament", tournament.Code, "Configuración editada", null, null,
            StartsAtUtc: updatedStart, EndsAtUtc: updatedEnd, TournamentType: "Arena", GameMode: "Rapid", Variant: "Standard",
            InitialSeconds: 900, IncrementSeconds: 5, Rounds: 5, MinimumRating: 800, MaximumRating: 2600,
            MinimumPlayers: 4, MaximumPlayers: 40, Visibility: "Private", InitialFen: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            TrainerUserId: administrator.Id, EvaluationType: "No evaluada", InitialPositionId: position.Id,
            ManualDurationMinutes: 12.5m, ManualIncrement: 2.25m, ReplaceLegacyConfiguration: true);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{tournament.Id}") { Content = JsonContent.Create(update) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));

        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(request)).StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var persisted = await verificationDb.Tournaments.SingleAsync(item => item.Id == tournament.Id);
        Assert.Equal("Configuración editada", persisted.Name);
        Assert.Equal(updatedStart, persisted.StartsAtUtc);
        Assert.Equal(updatedEnd, persisted.EndsAtUtc);
        Assert.Equal("Arena", persisted.Type);
        Assert.Equal("Rapid", persisted.GameMode);
        Assert.Equal(900, persisted.InitialSeconds);
        Assert.Equal(5, persisted.IncrementSeconds);
        Assert.Equal(5, persisted.Rounds);
        Assert.Equal(800, persisted.MinimumRating);
        Assert.Equal(2600, persisted.MaximumRating);
        Assert.Equal(4, persisted.MinimumPlayers);
        Assert.Equal(40, persisted.MaximumPlayers);
        Assert.Equal("Private", persisted.Visibility);
        var profile = await verificationDb.TournamentConfigurationProfiles.SingleAsync(item => item.TournamentId == tournament.Id);
        Assert.Equal(administrator.Id, profile.TrainerUserId);
        Assert.Equal(TournamentEvaluationTypes.NotEvaluated, profile.EvaluationType);
        Assert.Equal(position.Id, profile.InitialPositionId);
        Assert.Equal(12.5m, profile.ManualDurationMinutes);
        Assert.Equal(2.25m, profile.ManualIncrement);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Method == "PUT" && item.Route == $"/api/v1/admin/modules/{tournament.Id}" && item.StatusCode == StatusCodes.Status200OK);

        var unsupportedVariant = update with { Variant = "Crazyhouse" };
        using var unsupportedRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{tournament.Id}") { Content = JsonContent.Create(unsupportedVariant) };
        unsupportedRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var unsupportedResponse = await _client.SendAsync(unsupportedRequest);
        Assert.Equal(HttpStatusCode.BadRequest, unsupportedResponse.StatusCode);
        Assert.Contains("game.variant_unsupported", await unsupportedResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Administrator_CancelsOnlyPreRoundTournamentWithoutDeletingRegistrations()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"tournament-cancel-admin-{suffix}@local.test", "Administradora de cancelación", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var player = UserAccount.Create($"tournament-cancel-player-{suffix}@local.test", "Jugador inscrito", now);
        var cancelable = Tournament.Create($"CANCEL-{suffix}", "Cancelación previa", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Public");
        var protectedTournament = Tournament.Create($"ROUND-{suffix}", "Con ronda", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Public");
        var existingRound = TournamentRound.Create(protectedTournament.Id, 1, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, player);
            db.Tournaments.AddRange(cancelable, protectedTournament);
            db.TournamentParticipants.Add(TournamentParticipant.Create(cancelable.Id, player.Id));
            db.TournamentRounds.Add(existingRound);
            await db.SaveChangesAsync();
        }

        using (var playerAttempt = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{cancelable.Id}/cancel"))
        {
            playerAttempt.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(playerAttempt)).StatusCode);
        }

        async Task<HttpStatusCode> CancelAsync(Guid tournamentId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournamentId}/cancel");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            return (await _client.SendAsync(request)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.NoContent, await CancelAsync(cancelable.Id));
        Assert.Equal(HttpStatusCode.NoContent, await CancelAsync(cancelable.Id));
        Assert.Equal(HttpStatusCode.Conflict, await CancelAsync(protectedTournament.Id));

        var publicTournaments = await _client.GetFromJsonAsync<PublicTournamentDto[]>("/api/v1/public/tournaments");
        Assert.DoesNotContain(publicTournaments ?? [], item => item.Id == cancelable.Id);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(TournamentStatus.Cancelled, (await verificationDb.Tournaments.SingleAsync(item => item.Id == cancelable.Id)).Status);
        Assert.Single(await verificationDb.TournamentParticipants.Where(item => item.TournamentId == cancelable.Id && item.UserId == player.Id).ToArrayAsync());
        Assert.Equal(TournamentStatus.Scheduled, (await verificationDb.Tournaments.SingleAsync(item => item.Id == protectedTournament.Id)).Status);
        var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id).ToArrayAsync();
        Assert.Contains(audits, item => item.Method == "POST" && item.Route == $"/api/v1/admin/tournaments/{cancelable.Id}/cancel" && item.StatusCode == StatusCodes.Status204NoContent);
        Assert.Contains(audits, item => item.Method == "POST" && item.Route == $"/api/v1/admin/tournaments/{protectedTournament.Id}/cancel" && item.StatusCode == StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Administrator_OperatesPrivateTournamentRoundsWithoutPublishingThem()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"private-tournament-admin-{suffix}@local.test", "Administradora privada", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var player = UserAccount.Create($"private-tournament-player-{suffix}@local.test", "Participante privado", now);
        var tournament = Tournament.Create($"PRIVATE-{suffix}", "Torneo privado", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Private");
        var round = TournamentRound.Create(tournament.Id, 1, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, player);
            db.Tournaments.Add(tournament);
            db.TournamentParticipants.Add(TournamentParticipant.Create(tournament.Id, player.Id));
            db.TournamentRounds.Add(round);
            await db.SaveChangesAsync();
        }

        var administratorToken = CreateToken(SystemRole.Administrator, administrator.Id);
        using (var unauthorized = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/tournaments/{tournament.Id}/rounds/current"))
        {
            unauthorized.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(unauthorized)).StatusCode);
        }
        using (var current = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/tournaments/{tournament.Id}/rounds/current"))
        {
            current.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
            var response = await _client.SendAsync(current);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(round.Id, (await response.Content.ReadFromJsonAsync<TournamentRoundDto>())!.Id);
        }
        using (var standings = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/tournaments/{tournament.Id}/standings"))
        {
            standings.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
            var response = await _client.SendAsync(standings);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Single((await response.Content.ReadFromJsonAsync<TournamentStandingDto[]>())!);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/public/tournaments/{tournament.Id}/rounds/current")).StatusCode);
    }

    [Fact]
    public async Task PublicTournamentDiscovery_FiltersTheCalendarAndNeverExposesPrivateTournaments()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var publicSwiss = Tournament.Create($"CUP-{suffix}", "Copa pública", now.AddDays(2), now.AddDays(3), "Swiss", "Standard", "Standard", 600, 5, 4, 900, 2400, 2, 32, "Public");
        var runningArena = Tournament.Create($"ARENA-{suffix}", "Arena pública", now.AddHours(-1), now.AddHours(2), "Arena", "Blitz", "Standard", 180, 0, 1, 0, 3000, 2, 64, "Public");
        runningArena.Start();
        var privateTournament = Tournament.Create($"PRIVATE-{suffix}", "Liga privada", now.AddDays(2), now.AddDays(3), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Private");
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.AddRange(publicSwiss, runningArena, privateTournament);
            await db.SaveChangesAsync();
        }

        var startsOn = DateOnly.FromDateTime(publicSwiss.StartsAtUtc.UtcDateTime).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var filtered = await _client.GetFromJsonAsync<PublicTournamentDto[]>($"/api/v1/public/tournaments?search=Copa&type=Swiss&gameMode=Standard&startsOn={startsOn}");

        Assert.Single(filtered!);
        Assert.Equal(publicSwiss.Id, filtered![0].Id);
        Assert.Equal("Scheduled", filtered[0].Status);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/v1/public/tournaments/{publicSwiss.Id}")).StatusCode);
        var running = await _client.GetFromJsonAsync<PublicTournamentDto>($"/api/v1/public/tournaments/{runningArena.Id}");
        Assert.Equal("Running", running!.Status);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/public/tournaments/{privateTournament.Id}")).StatusCode);
        var publicList = await _client.GetFromJsonAsync<PublicTournamentDto[]>("/api/v1/public/tournaments");
        Assert.DoesNotContain(publicList!, item => item.Id == privateTournament.Id);
    }

    [Fact]
    public async Task FinishedPublicTournament_RemainsAvailableToAnonymousHistoryReaders()
    {
        var now = DateTimeOffset.UtcNow;
        var tournament = Tournament.Create($"HISTORY-{Guid.NewGuid():N}", "Copa histórica", now.AddHours(-3), now.AddHours(-1), "Swiss", "Standard", "Standard", 600, 0, 1, 0, 3000, 2, 20, "Public");
        tournament.Start();
        tournament.Finish();
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.Add(tournament);
            await db.SaveChangesAsync();
        }

        var catalog = await _client.GetFromJsonAsync<PublicTournamentDto[]>("/api/v1/public/tournaments");
        var historical = Assert.Single(catalog!, item => item.Id == tournament.Id);
        Assert.Equal("Finished", historical.Status);

        var detail = await _client.GetFromJsonAsync<PublicTournamentDto>($"/api/v1/public/tournaments/{tournament.Id}");
        Assert.Equal("Finished", detail!.Status);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/v1/public/tournaments/{tournament.Id}/rounds")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/v1/public/tournaments/{tournament.Id}/standings")).StatusCode);
        var live = await _client.GetFromJsonAsync<TournamentLiveStateDto>($"/api/v1/public/tournaments/{tournament.Id}/live");
        Assert.NotNull(live);
        Assert.Equal("Finished", live!.Status);
        Assert.Empty(live.Games);
    }

    [Fact]
    public async Task PrivateTournament_RequiresOneUseInvitationAndAppearsInMemberHistory()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"private-admin-{suffix}@local.test", "Administradora privada", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var invited = UserAccount.Create($"private-invited-{suffix}@local.test", "Participante invitada", now);
        invited.AddRole(SystemRole.Player, now);
        var outsider = UserAccount.Create($"private-outsider-{suffix}@local.test", "Participante externa", now);
        outsider.AddRole(SystemRole.Player, now);
        var tournament = Tournament.Create($"PRIVATE-VIS-{suffix}", "Torneo privado por invitación", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 1, 0, 3000, 2, 20, "Private", minimumGames: 0);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, invited, outsider);
            db.Tournaments.Add(tournament);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/public/tournaments/{tournament.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync($"/api/v1/tournaments/{tournament.Id}")).StatusCode);

        using var publish = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/publish");
        publish.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(publish)).StatusCode);

        using var createInvitation = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/invitations")
        {
            Content = JsonContent.Create(new CreateTournamentInvitationRequest(72))
        };
        createInvitation.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var invitationResponse = await _client.SendAsync(createInvitation);
        Assert.Equal(HttpStatusCode.OK, invitationResponse.StatusCode);
        var invitation = (await invitationResponse.Content.ReadFromJsonAsync<TournamentInvitationDto>())!;
        Assert.False(string.IsNullOrWhiteSpace(invitation.Code));
        Assert.Contains($"/torneos/{tournament.Id}?invite=", invitation.LinkPath, StringComparison.Ordinal);

        using (var invitationList = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/tournaments/{tournament.Id}/invitations"))
        {
            invitationList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            var response = await _client.SendAsync(invitationList);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var protectedInvitation = Assert.Single((await response.Content.ReadFromJsonAsync<TournamentInvitationDto[]>())!);
            Assert.Null(protectedInvitation.Code);
            Assert.Equal(string.Empty, protectedInvitation.LinkPath);
        }

        async Task<HttpResponseMessage> SendAsPlayerAsync(Guid userId, HttpMethod method, string path, object? body = null)
        {
            var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, userId));
            if (body is not null) request.Content = JsonContent.Create(body);
            return await _client.SendAsync(request);
        }

        using (var deniedBeforeRedemption = await SendAsPlayerAsync(invited.Id, HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}"))
            Assert.Equal(HttpStatusCode.NotFound, deniedBeforeRedemption.StatusCode);

        using (var redemption = await SendAsPlayerAsync(invited.Id, HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/invitations/redeem", new RedeemTournamentInvitationRequest(invitation.Code!)))
            Assert.Equal(HttpStatusCode.OK, redemption.StatusCode);

        using (var accessibleDetail = await SendAsPlayerAsync(invited.Id, HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}"))
            Assert.Equal(HttpStatusCode.OK, accessibleDetail.StatusCode);
        using (var accessibleLiveState = await SendAsPlayerAsync(invited.Id, HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}/live"))
            Assert.Equal(HttpStatusCode.OK, accessibleLiveState.StatusCode);

        using (var revoke = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/tournaments/{tournament.Id}/invitations/{invitation.Id}"))
        {
            revoke.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(revoke)).StatusCode);
        }
        using (var deniedAfterRevocation = await SendAsPlayerAsync(invited.Id, HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}"))
            Assert.Equal(HttpStatusCode.NotFound, deniedAfterRevocation.StatusCode);
        using (var deniedLiveStateAfterRevocation = await SendAsPlayerAsync(invited.Id, HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}/live"))
            Assert.Equal(HttpStatusCode.NotFound, deniedLiveStateAfterRevocation.StatusCode);

        using var replacementRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/invitations")
        {
            Content = JsonContent.Create(new CreateTournamentInvitationRequest(72))
        };
        replacementRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var replacementResponse = await _client.SendAsync(replacementRequest);
        Assert.Equal(HttpStatusCode.OK, replacementResponse.StatusCode);
        var replacement = (await replacementResponse.Content.ReadFromJsonAsync<TournamentInvitationDto>())!;
        using (var replacementRedemption = await SendAsPlayerAsync(invited.Id, HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/invitations/redeem", new RedeemTournamentInvitationRequest(replacement.Code!)))
            Assert.Equal(HttpStatusCode.OK, replacementRedemption.StatusCode);

        using (var registration = await SendAsPlayerAsync(invited.Id, HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/registrations/me"))
            Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
        using (var mine = await SendAsPlayerAsync(invited.Id, HttpMethod.Get, "/api/v1/tournaments/mine"))
        {
            Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
            Assert.Contains((await mine.Content.ReadFromJsonAsync<PublicTournamentDto[]>())!, item => item.Id == tournament.Id && item.Visibility == "Private" && item.IsRegistered);
        }
        using (var reusedByOutsider = await SendAsPlayerAsync(outsider.Id, HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/invitations/redeem", new RedeemTournamentInvitationRequest(replacement.Code!)))
            Assert.Equal(HttpStatusCode.Conflict, reusedByOutsider.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/public/tournaments/{tournament.Id}")).StatusCode);
    }

    [Fact]
    public async Task Administrator_ArchivesCatalogRecordsReversiblyAuditsTheActionAndProtectsActiveChildren()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"archive-admin-{Guid.NewGuid():N}@local.test", "Administradora de archivo", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var topic = PuzzleTopic.Create($"ARCHIVE-T-{Guid.NewGuid():N}", "Tema archivable", null, 1, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"ARCHIVE-P-{Guid.NewGuid():N}", "Ejercicio archivable", null, 1, null, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, PublicationStatus.Active, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.PuzzleTopics.Add(topic);
            db.Puzzles.Add(puzzle);
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.Administrator, administrator.Id);
        using (var playerCannotArchive = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/modules/{puzzle.Id}?module=Puzzle"))
        {
            playerCannotArchive.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, administrator.Id));
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(playerCannotArchive)).StatusCode);
        }
        using (var activeParent = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/modules/{topic.Id}?module=PuzzleTopic"))
        {
            activeParent.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(activeParent)).StatusCode);
        }

        using (var archivePuzzle = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/modules/{puzzle.Id}?module=Puzzle"))
        {
            archivePuzzle.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(archivePuzzle)).StatusCode);
        }

        using (var archiveTopic = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/modules/{topic.Id}?module=PuzzleTopic"))
        {
            archiveTopic.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(archiveTopic)).StatusCode);
        }

        using (var restorePuzzleBeforeParent = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{puzzle.Id}")
        {
            Content = JsonContent.Create(new UpdateBackofficeModuleItemRequest("Puzzle", puzzle.Code, puzzle.Name, puzzle.Description, "Active"))
        })
        {
            restorePuzzleBeforeParent.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(restorePuzzleBeforeParent)).StatusCode);
        }

        using (var restoreTopic = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{topic.Id}")
        {
            Content = JsonContent.Create(new UpdateBackofficeModuleItemRequest("PuzzleTopic", topic.Code, topic.Name, topic.Description, "Active"))
        })
        {
            restoreTopic.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(restoreTopic)).StatusCode);
        }

        using (var restorePuzzle = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{puzzle.Id}")
        {
            Content = JsonContent.Create(new UpdateBackofficeModuleItemRequest("Puzzle", puzzle.Code, puzzle.Name, puzzle.Description, "Active"))
        })
        {
            restorePuzzle.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(restorePuzzle);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Active", (await response.Content.ReadFromJsonAsync<BackofficeModuleItemDto>())!.Status);
        }

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(PublicationStatus.Active, (await verificationDb.PuzzleTopics.SingleAsync(item => item.Id == topic.Id)).Status);
        Assert.Equal(PublicationStatus.Active, (await verificationDb.Puzzles.SingleAsync(item => item.Id == puzzle.Id)).Status);
        var archiveAudits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id && item.Method == "DELETE").ToArrayAsync();
        Assert.Contains(archiveAudits, item => item.Route == $"/api/v1/admin/modules/{puzzle.Id}" && item.StatusCode == StatusCodes.Status204NoContent);
        Assert.Contains(archiveAudits, item => item.Route == $"/api/v1/admin/modules/{topic.Id}" && item.StatusCode == StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task Administrator_ArchivesAndRestoresAnotherOwnersStudyWithoutDeletingChapters()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"study-archive-admin-{suffix}@local.test", "Administradora de estudios", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var owner = UserAccount.Create($"study-archive-owner-{suffix}@local.test", "Autora de estudios", now);
        var study = Study.Create(owner.Id, "Estudio archivable", "Conserva capítulos.", StudyVisibility.Public, PublicationStatus.Active, now);
        var chapter = StudyChapter.Create(study.Id, "Capítulo preservado", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", "*", "white", 0);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, owner);
            db.Studies.Add(study);
            db.StudyChapters.Add(chapter);
            await db.SaveChangesAsync();
        }

        var administratorToken = CreateToken(SystemRole.Administrator, administrator.Id);
        using (var playerArchive = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/modules/{study.Id}?module=Study"))
        {
            playerArchive.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(playerArchive)).StatusCode);
        }
        using (var archive = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/modules/{study.Id}?module=Study"))
        {
            archive.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(archive)).StatusCode);
        }
        Assert.DoesNotContain(await _client.GetFromJsonAsync<StudyDto[]>("/api/v1/studies/public") ?? [], item => item.Id == study.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/studies/{study.Id}")).StatusCode);

        using (var restore = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{study.Id}")
        {
            Content = JsonContent.Create(new UpdateBackofficeModuleItemRequest("Study", "", study.Title, study.Description, "Active"))
        })
        {
            restore.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(restore)).StatusCode);
        }

        var publicStudies = await _client.GetFromJsonAsync<StudyDto[]>("/api/v1/studies/public");
        var restored = Assert.Single(publicStudies!, item => item.Id == study.Id);
        Assert.Equal(chapter.Id, Assert.Single(restored.Chapters).Id);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(PublicationStatus.Active, (await verificationDb.Studies.SingleAsync(item => item.Id == study.Id)).Status);
        Assert.Single(await verificationDb.StudyChapters.Where(item => item.StudyId == study.Id).ToArrayAsync());
        var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id).ToArrayAsync();
        Assert.Contains(audits, item => item.Method == "DELETE" && item.Route == $"/api/v1/admin/modules/{study.Id}" && item.StatusCode == StatusCodes.Status204NoContent);
        Assert.Contains(audits, item => item.Method == "PUT" && item.Route == $"/api/v1/admin/modules/{study.Id}" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Administrator_ManagesValidatedStudyChapterConfiguration()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"study-module-admin-{Guid.NewGuid():N}@local.test", "Administradora de estudios", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var study = Study.Create(administrator.Id, "Estudio administrativo", null, StudyVisibility.Private, PublicationStatus.Draft, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.Studies.Add(study);
            await db.SaveChangesAsync();
        }

        const string initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var token = CreateToken(SystemRole.Administrator, administrator.Id);
        var invalidRequest = new CreateBackofficeModuleItemRequest(
            Module: "StudyChapter", ParentId: study.Id, Code: "", Name: "Capítulo inválido", Description: null, SortOrder: 0,
            Fen: "no-es-fen", Pgn: "*", InitialMove: null, FinalMove: null, SolutionMoves: null, Mode: "white", Hint: null,
            Difficulty: null, Rating: null, EngineConfiguration: null, MinThinkTimeSeconds: null, MaxThinkTimeSeconds: null,
            MaximumMoves: null, StartsAtUtc: null, EndsAtUtc: null, TournamentType: null, GameMode: null, Variant: null,
            InitialSeconds: null, IncrementSeconds: null, Rounds: null, MinimumRating: null, MaximumRating: null,
            MinimumPlayers: null, MaximumPlayers: null, Visibility: null, MaximumAttempts: null);
        using (var invalidCreate = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/modules") { Content = JsonContent.Create(invalidRequest) })
        {
            invalidCreate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(invalidCreate)).StatusCode);
        }

        var createRequest = invalidRequest with { Name = "Capítulo inicial", Fen = initialFen };
        var invalidPgnRequest = createRequest with { Name = "PGN inválido", Pgn = "1. e9" };
        using (var invalidPgnCreate = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/modules") { Content = JsonContent.Create(invalidPgnRequest) })
        {
            invalidPgnCreate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(invalidPgnCreate);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("study.invalid_pgn", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
        BackofficeModuleItemDto created;
        using (var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/modules") { Content = JsonContent.Create(createRequest) })
        {
            create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(create);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            created = (await response.Content.ReadFromJsonAsync<BackofficeModuleItemDto>())!;
        }

        var updateRequest = new UpdateBackofficeModuleItemRequest("StudyChapter", "", "Capítulo editado", null, "Active", SortOrder: 2, Fen: initialFen, Pgn: "1. e4", Mode: "black");
        using (var update = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/modules/{created.Id}") { Content = JsonContent.Create(updateRequest) })
        {
            update.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(update);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var updated = (await response.Content.ReadFromJsonAsync<BackofficeModuleItemDto>())!;
            Assert.Equal("Capítulo editado", updated.Name);
            Assert.Equal(2, updated.SortOrder);
            Assert.Equal("black", updated.Summary);
            Assert.Equal("1. e4", updated.Details!["PGN"]);
        }

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var persisted = await verificationDb.StudyChapters.SingleAsync(item => item.Id == created.Id);
        Assert.Equal("Capítulo editado", persisted.Name);
        Assert.Equal(initialFen, persisted.Fen);
        Assert.Equal("1. e4", persisted.Pgn);
        Assert.Equal("black", persisted.Orientation);
        Assert.Equal(2, persisted.SortOrder);
        var writes = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id && item.Route == "/api/v1/admin/modules").ToArrayAsync();
        Assert.Contains(writes, item => item.Method == "POST" && item.StatusCode == StatusCodes.Status400BadRequest);
        Assert.Contains(writes, item => item.Method == "POST" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Bootstrap_ReturnsApplicationMetadata()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/public/bootstrap", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("Chess Modern", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuthenticationAccountRateLimit_IsolatedByHashedNormalizedEmail()
    {
        var email = $"limit-{Guid.NewGuid():N}@local.test";
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email.ToUpperInvariant(), "invalid"));
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var limitedRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login") { Content = JsonContent.Create(new LoginRequest(email, "invalid")) };
        limitedRequest.Headers.Add("X-Correlation-Id", "auth-rate-limit_20261106");
        var limited = await _client.SendAsync(limitedRequest);
        Assert.Equal((HttpStatusCode)StatusCodes.Status429TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        Assert.True(limited.Headers.TryGetValues("Retry-After", out var retryAfter) && int.TryParse(retryAfter.Single(), out var seconds) && seconds is > 0 and <= 60);
        var limitedBody = await limited.Content.ReadAsStringAsync();
        using var limitedProblem = JsonDocument.Parse(limitedBody);
        Assert.True(limitedProblem.RootElement.TryGetProperty("code", out var code), limitedBody);
        Assert.True(limitedProblem.RootElement.TryGetProperty("correlationId", out var correlationId), limitedBody);
        Assert.Equal("rate_limit.exceeded", code.GetString());
        Assert.Equal("auth-rate-limit_20261106", correlationId.GetString());

        var otherAccount = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest($"other-{Guid.NewGuid():N}@local.test", "invalid"));
        Assert.Equal(HttpStatusCode.Unauthorized, otherAccount.StatusCode);
    }

    [Fact]
    public async Task AuthenticationIpRateLimit_RemainsEnforcedForOneIntegrationClient()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest($"ip-limit-{attempt}-{Guid.NewGuid():N}@local.test", "invalid"));
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var limitedRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login") { Content = JsonContent.Create(new LoginRequest($"ip-limit-overflow-{Guid.NewGuid():N}@local.test", "invalid")) };
        limitedRequest.Headers.Add("X-Correlation-Id", "ip-rate-limit_20261106");
        var limited = await _client.SendAsync(limitedRequest);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        var limitedBody = await limited.Content.ReadAsStringAsync();
        using var limitedProblem = JsonDocument.Parse(limitedBody);
        Assert.True(limitedProblem.RootElement.TryGetProperty("code", out var code), limitedBody);
        Assert.True(limitedProblem.RootElement.TryGetProperty("correlationId", out var correlationId), limitedBody);
        Assert.Equal("rate_limit.exceeded", code.GetString());
        Assert.Equal("ip-rate-limit_20261106", correlationId.GetString());
    }

    [Fact]
    public async Task Login_UsesGenericInvalidCredentialsBoundaryAndIssuesOnlyNewSessionOnSuccess()
    {
        var email = $"login-boundary-{Guid.NewGuid():N}@local.test";
        var registration = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, "Login boundary", "Aa123!!", $"login-{Guid.NewGuid():N}"[..18], true));
        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
        var registered = (await registration.Content.ReadFromJsonAsync<AuthResponse>())!;

        var invalidKnown = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "incorrect-password"));
        var invalidUnknown = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest($"unknown-{Guid.NewGuid():N}@local.test", "incorrect-password"));
        Assert.Equal(HttpStatusCode.Unauthorized, invalidKnown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, invalidUnknown.StatusCode);

        var knownProblem = (await invalidKnown.Content.ReadFromJsonAsync<ProblemDetails>())!;
        var unknownProblem = (await invalidUnknown.Content.ReadFromJsonAsync<ProblemDetails>())!;
        Assert.Equal(knownProblem.Status, unknownProblem.Status);
        Assert.Equal(knownProblem.Title, unknownProblem.Title);
        Assert.Equal(knownProblem.Detail, unknownProblem.Detail);
        Assert.True(knownProblem.Extensions.TryGetValue("code", out var knownCode));
        Assert.True(unknownProblem.Extensions.TryGetValue("code", out var unknownCode));
        Assert.Equal(knownCode?.ToString(), unknownCode?.ToString());
        Assert.DoesNotContain(email, await invalidKnown.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(email, await invalidUnknown.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var successful = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Aa123!!"));
        Assert.Equal(HttpStatusCode.OK, successful.StatusCode);
        var authenticated = (await successful.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal(registered.User.UserId, authenticated.User.UserId);
        Assert.True(successful.Headers.TryGetValues("Set-Cookie", out var cookies));
        Assert.Contains(cookies, value => value.StartsWith("chess.refresh=", StringComparison.Ordinal) && value.Contains("httponly", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Refresh_RotatesTheCookieAndRejectsReplayOfThePriorToken()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var registration = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"refresh-{suffix}@local.test", "Refresh local", "Aa123!!", $"refresh-{suffix[..12]}", true));
        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
        var originalCookie = registration.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("chess.refresh=", StringComparison.OrdinalIgnoreCase)).Split(';')[0];

        using var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refresh.Headers.TryAddWithoutValidation("Cookie", originalCookie);
        var rotated = await _client.SendAsync(refresh);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        Assert.Contains(rotated.Headers.GetValues("Set-Cookie"), value => value.StartsWith("chess.refresh=", StringComparison.OrdinalIgnoreCase) && !value.StartsWith(originalCookie, StringComparison.OrdinalIgnoreCase));

        using var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        replay.Headers.TryAddWithoutValidation("Cookie", originalCookie);
        var rejected = await _client.SendAsync(replay);
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
    }

    [Fact]
    public async Task Sessions_ListAndSelectiveRevocationLeaveTheCurrentFamilyUsable()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"sessions-{suffix}@local.test";
        var registration = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, "Sesiones local", "Aa123!!", $"sessions-{suffix[..12]}", true));
        var oldCookie = registration.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("chess.refresh=", StringComparison.OrdinalIgnoreCase)).Split(';')[0];
        var login = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Aa123!!"));
        var current = (await login.Content.ReadFromJsonAsync<AuthResponse>())!;
        using var listRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/sessions");
        listRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", current.AccessToken);
        var list = await _client.SendAsync(listRequest);
        var sessions = (await list.Content.ReadFromJsonAsync<AccountSessionDto[]>())!;
        Assert.True(sessions.Length >= 2);
        var revokedFamily = sessions.OrderBy(item => item.CreatedAtUtc).First().FamilyId;
        using var revoke = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/auth/sessions/{revokedFamily}");
        revoke.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", current.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(revoke)).StatusCode);
        using var oldRefresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        oldRefresh.Headers.TryAddWithoutValidation("Cookie", oldCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(oldRefresh)).StatusCode);
        using var surviving = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/sessions");
        surviving.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", current.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(surviving)).StatusCode);
    }

    [Fact]
    public async Task RegistrationAccountRateLimit_BlocksRepeatedNormalizedIdentityWithoutBlockingAnother()
    {
        var email = $"register-limit-{Guid.NewGuid():N}@local.test";
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var response = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email.ToUpperInvariant(), "Registro limitado", "Aa123!!", $"rate-limit-{attempt}", true));
            Assert.NotEqual((HttpStatusCode)StatusCodes.Status429TooManyRequests, response.StatusCode);
        }

        var limited = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, "Registro limitado", "Aa123!!", "rate-limit-final", true));
        Assert.Equal((HttpStatusCode)StatusCodes.Status429TooManyRequests, limited.StatusCode);
        Assert.True(limited.Headers.TryGetValues("Retry-After", out var retryAfter) && int.TryParse(retryAfter.Single(), out var seconds) && seconds is > 0 and <= 60);

        var otherAccount = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"register-other-{Guid.NewGuid():N}@local.test", "Registro independiente", "Aa123!!", $"other-{Guid.NewGuid():N}"[..18], true));
        Assert.Equal(HttpStatusCode.OK, otherAccount.StatusCode);
    }

    [Fact]
    public async Task Registration_RequiresTermsAndCreatesAnUniqueUserName()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var userNameSuffix = suffix[..12];
        var missingTerms = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"terms-missing-{suffix}@local.test", "Terms missing", "Aa123!!", $"terms-{userNameSuffix}", false));
        Assert.Equal(HttpStatusCode.BadRequest, missingTerms.StatusCode);
        var missingTermsProblem = await missingTerms.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(missingTermsProblem);
        Assert.Equal("identity.terms_required", missingTermsProblem.Extensions["code"]?.ToString());

        var first = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"terms-first-{suffix}@local.test", "Terms first", "Aa123!!", $"player-{userNameSuffix}", true));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var registered = await first.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(registered);
        Assert.Equal($"player-{userNameSuffix}", registered!.User.UserName);

        var duplicate = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"terms-second-{suffix}@local.test", "Terms second", "Aa123!!", $"PLAYER-{userNameSuffix}", true));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        var duplicateProblem = await duplicate.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(duplicateProblem);
        Assert.Equal("identity.user_name_in_use", duplicateProblem!.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task CorrelationId_IsReturnedAndOnlyAcceptsSafeCallerValues()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/public/bootstrap");
        request.Headers.Add("X-Correlation-Id", "migration-smoke_20261103");
        var response = await _client.SendAsync(request);
        Assert.Equal("migration-smoke_20261103", response.Headers.GetValues("X-Correlation-Id").Single());

        using var unsafeRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/public/bootstrap");
        unsafeRequest.Headers.Add("X-Correlation-Id", "unsafe value");
        var unsafeResponse = await _client.SendAsync(unsafeRequest);
        Assert.NotEqual("unsafe value", unsafeResponse.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task AutomaticModelValidation_UsesTheTypedCorrelatedProblemContract()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Correlation-Id", "api-validation_20261106");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        using var problem = JsonDocument.Parse(body);
        Assert.Equal("request.validation_failed", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal("api-validation_20261106", problem.RootElement.GetProperty("correlationId").GetString());
        Assert.True(problem.RootElement.TryGetProperty("errors", out var errors) && errors.EnumerateObject().Any());
    }

    [Fact]
    public async Task UnknownApiRoute_ReturnsCorrelatedProblemInsteadOfTheSpaFallback()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/route-that-does-not-exist");
        request.Headers.Add("X-Correlation-Id", "missing-api-route_20261109");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("request.route_not_found", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal("missing-api-route_20261109", problem.RootElement.GetProperty("correlationId").GetString());
        Assert.Equal("missing-api-route_20261109", response.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task AuthenticatedWrite_AuditsOnlyTheValidatedCorrelationIdentifier()
    {
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"correlation-white-{Guid.NewGuid():N}@local.test", "Blancas correlación", now);
        var black = UserAccount.Create($"correlation-black-{Guid.NewGuid():N}@local.test", "Negras correlación", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            await db.SaveChangesAsync();
        }

        const string safeCorrelation = "game-write_20261104";
        using var safeRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games")
        {
            Content = JsonContent.Create(new CreateGameRequest(black.Id, "5+3"))
        };
        safeRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
        safeRequest.Headers.Add("X-Correlation-Id", safeCorrelation);
        var safeResponse = await _client.SendAsync(safeRequest);
        Assert.Equal(HttpStatusCode.Created, safeResponse.StatusCode);
        Assert.Equal(safeCorrelation, safeResponse.Headers.GetValues("X-Correlation-Id").Single());

        using var unsafeRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games")
        {
            Content = JsonContent.Create(new CreateGameRequest(black.Id, "10+0"))
        };
        unsafeRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
        const string unsafeCorrelation = "not valid";
        unsafeRequest.Headers.Add("X-Correlation-Id", unsafeCorrelation);
        var unsafeResponse = await _client.SendAsync(unsafeRequest);
        Assert.Equal(HttpStatusCode.Conflict, unsafeResponse.StatusCode);
        Assert.NotEqual(unsafeCorrelation, unsafeResponse.Headers.GetValues("X-Correlation-Id").Single());

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var auditEvents = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == white.Id && item.Route == "/api/v1/games").OrderBy(item => item.OccurredAtUtc).ToArrayAsync();
        Assert.Contains(auditEvents, item => item.Method == "POST" && item.StatusCode == StatusCodes.Status201Created && item.CorrelationId == safeCorrelation);
        Assert.DoesNotContain(auditEvents, item => item.CorrelationId == unsafeCorrelation);
    }

    [Fact]
    public async Task DirectGameCreation_ReplaysTheSameCommandWithoutCreatingAnotherGame()
    {
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"direct-game-white-{Guid.NewGuid():N}@local.test", "Blancas repetición", now);
        var black = UserAccount.Create($"direct-game-black-{Guid.NewGuid():N}@local.test", "Negras repetición", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            await db.SaveChangesAsync();
        }

        var commandId = Guid.NewGuid();
        async Task<GameDto> CreateAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games")
            {
                Content = JsonContent.Create(new CreateGameRequest(black.Id, "5+3", CommandId: commandId))
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<GameDto>())!;
        }

        var created = await CreateAsync();
        var replay = await CreateAsync();
        Assert.Equal(created.Id, replay.Id);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(1, await verificationDb.Games.CountAsync(game => game.WhitePlayerId == white.Id && game.CreationCommandId == commandId));
    }

    [Fact]
    public async Task DatabaseSchemaStatus_IsReadOnlyAndRestrictedToSystemAdministration()
    {
        using var denied = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/system/database-schema");
        denied.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(denied)).StatusCode);

        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/system/database-schema");
        allowed.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator));
        var response = await _client.SendAsync(allowed);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var status = await response.Content.ReadFromJsonAsync<DatabaseSchemaStatusDto>();
        Assert.NotNull(status);
        Assert.True(status!.AppliedMigrationCount >= 0);
        Assert.True(status.PendingMigrationCount >= 0);
    }

    [Fact]
    public async Task NotificationOutboxStatus_IsAggregateOnlyAndRestrictedToSystemAdministration()
    {
        using var denied = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/system/notification-outbox");
        denied.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(denied)).StatusCode);

        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/system/notification-outbox");
        allowed.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator));
        var response = await _client.SendAsync(allowed);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var status = await response.Content.ReadFromJsonAsync<NotificationOutboxStatusDto>();
        Assert.NotNull(status);
        Assert.All([status!.PendingCount, status.DeferredRetryCount, status.LeasedCount, status.DeliveredCount, status.FailedAttemptCount], value => Assert.True(value >= 0));
    }

    [Fact]
    public async Task TechnicalConfiguration_IsReadOnlyAndLimitedToTechnicalRoles()
    {
        using var denied = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/system/application");
        denied.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(denied)).StatusCode);

        using var application = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/system/application");
        application.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Architect));
        var applicationResponse = await _client.SendAsync(application);
        Assert.Equal(HttpStatusCode.OK, applicationResponse.StatusCode);
        var status = await applicationResponse.Content.ReadFromJsonAsync<TechnicalApplicationStatusDto>();
        Assert.NotNull(status);
        Assert.False(string.IsNullOrWhiteSpace(status!.Environment));
        Assert.False(string.IsNullOrWhiteSpace(status.ApplicationVersion));

        using var entities = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/system/entities");
        entities.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Architect));
        var entitiesResponse = await _client.SendAsync(entities);
        Assert.Equal(HttpStatusCode.OK, entitiesResponse.StatusCode);
        var catalog = await entitiesResponse.Content.ReadFromJsonAsync<IReadOnlyCollection<TechnicalEntityCatalogItemDto>>();
        Assert.Contains(catalog!, item => item.Code == "identity" && item.Route == "/admin/usuarios");
        Assert.DoesNotContain(catalog!, item => item.Description.Contains("connection", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SecurityHeaders_ProtectSpaAndApiResponsesWithoutBlockingApprovedRealtimeOrJitsiOrigins()
    {
        var response = await _client.GetAsync("/api/v1/public/bootstrap");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        var permissions = response.Headers.GetValues("Permissions-Policy").Single();
        Assert.Contains("microphone=(self \"https://jitsi2.lexonlms.com\")", permissions, StringComparison.Ordinal);
        Assert.Contains("camera=(self \"https://jitsi2.lexonlms.com\")", permissions, StringComparison.Ordinal);
        var policy = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'self'", policy, StringComparison.Ordinal);
        Assert.Contains("object-src 'none'", policy, StringComparison.Ordinal);
        Assert.Contains("script-src 'self' 'wasm-unsafe-eval' https://jitsi2.lexonlms.com", policy, StringComparison.Ordinal);
        Assert.Contains("connect-src 'self' ws: wss:", policy, StringComparison.Ordinal);
        Assert.Contains("frame-src 'self' https://jitsi2.lexonlms.com", policy, StringComparison.Ordinal);
        Assert.Contains("img-src 'self' https: data: blob:", policy, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuthenticatedAvatarUploads_AreRateLimitedPerAuthenticatedActor()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var user = UserAccount.Create($"upload-rate-{Guid.NewGuid():N}@local.test", "Upload rate", DateTimeOffset.UtcNow);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> UploadAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/avatar") { Content = new MultipartFormDataContent() };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            return await client.SendAsync(request);
        }

        for (var attempt = 0; attempt < 10; attempt++)
        {
            using var rejected = await UploadAsync();
            Assert.NotEqual(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        }

        using var limited = await UploadAsync();
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.True(limited.Headers.TryGetValues("Retry-After", out var retryAfter) && int.TryParse(retryAfter.Single(), out var seconds) && seconds is > 0 and <= 60);
    }

    [Fact]
    public void MediaWriteEndpoints_UseTheDedicatedRateLimitPolicies()
    {
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToArray();
        RouteEndpoint RateLimitedEndpoint(string route) => endpoints.First(endpoint =>
            string.Equals(endpoint.RoutePattern.RawText, route, StringComparison.Ordinal));
        string? PolicyFor(string route) => RateLimitedEndpoint(route).Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
        long? MaximumBodyFor(string route) => RateLimitedEndpoint(route).Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize;

        Assert.Equal("media-image-upload", PolicyFor("api/v1/session/avatar"));
        Assert.Equal("media-image-upload", PolicyFor("api/v1/admin/academies/{academyId:guid}/media"));
        Assert.Equal("recording-fragment-upload", PolicyFor("api/v1/classrooms/{classroomSessionId:guid}/recordings/{recordingId:guid}/fragments/{sequence:int}"));
        Assert.Equal(8L * 1024 * 1024, MaximumBodyFor("api/v1/classrooms/{classroomSessionId:guid}/recordings/{recordingId:guid}/fragments/{sequence:int}"));
    }

    [Fact]
    public void TournamentWriteEndpoints_UseActorPartitionedRateLimitPolicies()
    {
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToArray();
        string? PolicyFor(string route, string method) => endpoints.Single(endpoint =>
                string.Equals(endpoint.RoutePattern.RawText, route, StringComparison.Ordinal)
                && endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains(method, StringComparer.OrdinalIgnoreCase) == true)
            .Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

        Assert.Equal("tournament-registration", PolicyFor("api/v1/tournaments/{tournamentId:guid}/invitations/redeem", "POST"));
        Assert.Equal("tournament-registration", PolicyFor("api/v1/tournaments/{tournamentId:guid}/registrations/me", "POST"));
        Assert.Equal("tournament-registration", PolicyFor("api/v1/tournaments/{tournamentId:guid}/registrations/me", "DELETE"));
        Assert.Equal("tournament-lobby", PolicyFor("api/v1/tournaments/arena/{tournamentId:guid}/lobby/heartbeat", "POST"));
        Assert.Equal("tournament-chat", PolicyFor("api/v1/tournaments/{tournamentId:guid}/chat", "POST"));
        Assert.Equal("tournament-operation", PolicyFor("api/v1/admin/tournaments/{tournamentId:guid}/pair", "POST"));
        Assert.Equal("tournament-operation", PolicyFor("api/v1/admin/academies/{academyId:guid}/tournaments/{tournamentId:guid}/rounds/next", "POST"));
    }

    [Fact]
    public async Task TournamentRegistrationRateLimit_RejectsTheThirtyFirstWriteForTheSameActor()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var user = UserAccount.Create($"tournament-rate-{Guid.NewGuid():N}@local.test", "Tournament rate", DateTimeOffset.UtcNow);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> RegisterAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/tournaments/{Guid.NewGuid()}/registrations/me");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            return await client.SendAsync(request);
        }

        for (var attempt = 0; attempt < 30; attempt++)
        {
            using var response = await RegisterAsync();
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }

        using var limited = await RegisterAsync();
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.True(limited.Headers.TryGetValues("Retry-After", out var retryAfter) && int.TryParse(retryAfter.Single(), out var seconds) && seconds is > 0 and <= 60);
    }

    [Fact]
    public async Task RequestMetrics_RecordsBoundedRouteTemplatesInsteadOfRawPaths()
    {
        var measurements = new System.Collections.Concurrent.ConcurrentQueue<(long Value, Dictionary<string, object?> Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == "ChessFace.Api" && instrument.Name == "chess.http.requests") meterListener.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
        {
            if (instrument.Name != "chess.http.requests") return;
            var copiedTags = new Dictionary<string, object?>();
            foreach (var tag in tags) copiedTags[tag.Key] = tag.Value;
            measurements.Enqueue((value, copiedTags));
        });
        listener.Start();

        var response = await _client.GetAsync(new Uri("/api/v1/public/bootstrap?ignored=secret", UriKind.Relative));
        var academyId = Guid.NewGuid();
        var protectedResponse = await _client.GetAsync(new Uri($"/api/v1/admin/academies/{academyId}", UriKind.Relative));
        const string unboundedMethod = "X-METRICS-CARDINALITY-PROBE";
        using var unusualRequest = new HttpRequestMessage(new HttpMethod(unboundedMethod), "/api/v1/public/bootstrap");
        var unusualResponse = await _client.SendAsync(unusualRequest);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(protectedResponse.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.NotFound });
        Assert.Contains(unusualResponse.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.NotFound });
        Assert.Contains(measurements, item => item.Value == 1
            && item.Tags.TryGetValue("http.request.method", out var method) && Equals("GET", method)
            && item.Tags.TryGetValue("http.response.status_code", out var status) && Equals(StatusCodes.Status200OK, status)
            && item.Tags.TryGetValue("http.route", out var route) && Equals("api/v1/public/bootstrap", route));
        Assert.Contains(measurements, item => item.Value == 1
            && item.Tags.TryGetValue("http.response.status_code", out var status) && Equals((int)protectedResponse.StatusCode, status)
            && item.Tags.TryGetValue("http.route", out var route) && Equals("api/v1/admin/academies/{academyId:guid}", route)
            && !route!.ToString()!.Contains(academyId.ToString(), StringComparison.OrdinalIgnoreCase));
        Assert.Contains(measurements, item => item.Tags.TryGetValue("http.request.method", out var method) && Equals("OTHER", method)
            && !item.Tags.Values.Any(value => value?.ToString()?.Contains(unboundedMethod, StringComparison.Ordinal) == true));
    }

    [Fact]
    public async Task AdminSummary_CountsOnlyUnexpiredPendingChallenges()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"summary-admin-{Guid.NewGuid():N}@local.test", "Administradora resumen", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var challenger = UserAccount.Create($"summary-challenger-{Guid.NewGuid():N}@local.test", "Retador resumen", now);
        var opponent = UserAccount.Create($"summary-opponent-{Guid.NewGuid():N}@local.test", "Rival resumen", now);
        var active = GameChallenge.Create(challenger.Id, opponent.Id, "10+0", now, now.AddMinutes(15));
        var expired = GameChallenge.Create(opponent.Id, challenger.Id, "5+0", now.AddMinutes(-20), now.AddMinutes(-1));
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, challenger, opponent);
            db.GameChallenges.AddRange(active, expired);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/summary");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<AdminSummaryDto>();
        Assert.NotNull(summary);
        Assert.True(summary!.OpenChallenges >= 1);
    }

    [Fact]
    public async Task AdminUsers_ArePagedFilteredAndExportedForUsersSelectButWritesRemainAdministratorOnly()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"users-admin-{Guid.NewGuid():N}@local.test", "Administradora usuarios", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var teacher = UserAccount.Create($"users-teacher-{Guid.NewGuid():N}@local.test", "Docente filtrable", now.AddMinutes(-1));
        teacher.AddRole(SystemRole.Teacher, now);
        var assistant = UserAccount.Create($"users-assistant-{Guid.NewGuid():N}@local.test", "Asistente de consulta", now.AddMinutes(-1));
        assistant.AddRole(SystemRole.OperationsAssistant, now);
        var inactive = UserAccount.Create($"users-inactive-{Guid.NewGuid():N}@local.test", "Cuenta inactiva", now.AddMinutes(-2));
        inactive.SetActive(false, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, teacher, assistant, inactive); await db.SaveChangesAsync();
        }

        using var list = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users?search=Docente%20filtrable&role=Teacher&active=true&page=1&pageSize=5&sort=name_asc");
        list.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var listResponse = await _client.SendAsync(list);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var page = await listResponse.Content.ReadFromJsonAsync<AdminUserPageDto>();
        Assert.NotNull(page); Assert.Contains(page!.Items, item => item.Id == teacher.Id); Assert.DoesNotContain(page.Items, item => item.Id == inactive.Id);

        using var export = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users/export?search=Docente&role=Teacher&active=true");
        export.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var exportResponse = await _client.SendAsync(export);
        Assert.Equal(HttpStatusCode.OK, exportResponse.StatusCode);
        Assert.Equal("text/csv", exportResponse.Content.Headers.ContentType!.MediaType);
        Assert.Contains("Docente filtrable", await exportResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        using var assistantList = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users?role=Teacher");
        assistantList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.OperationsAssistant, assistant.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(assistantList)).StatusCode);

        using var assistantWrite = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{teacher.Id}/status") { Content = JsonContent.Create(new UpdateUserStatusRequest(false, "Sin autorización")) };
        assistantWrite.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.OperationsAssistant, assistant.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(assistantWrite)).StatusCode);

        using var forbiddenExport = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users/export");
        forbiddenExport.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(forbiddenExport)).StatusCode);
    }

    [Fact]
    public async Task AdministratorCanInspectRolesAndManageMembershipWhileBaseRolesRemainProtected()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"roles-admin-{Guid.NewGuid():N}@local.test", "Administradora de roles", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var target = UserAccount.Create($"roles-target-{Guid.NewGuid():N}@local.test", "Usuario de rol", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, target);
            await db.SaveChangesAsync();
        }

        using var list = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/security/roles");
        list.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var listResponse = await _client.SendAsync(list);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var roles = await listResponse.Content.ReadFromJsonAsync<IReadOnlyCollection<AdminRoleDto>>();
        Assert.Contains(roles!, role => role.Code == SystemRole.Teacher.ToString());

        using var assign = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/security/roles/Teacher/members/{target.Id}") { Content = JsonContent.Create(new UpdateRoleMemberRequest(true)) };
        assign.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var assignResponse = await _client.SendAsync(assign);
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        Assert.Contains(SystemRole.Teacher.ToString(), (await assignResponse.Content.ReadFromJsonAsync<AdminUserDto>())!.Roles);

        using var detail = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/security/roles/Teacher");
        detail.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var detailResponse = await _client.SendAsync(detail);
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var roleDetail = await detailResponse.Content.ReadFromJsonAsync<AdminRoleDetailDto>();
        Assert.Contains(roleDetail!.Members, user => user.Id == target.Id);
        Assert.Contains(roleDetail.Accesses, access => access.StartsWith("Teaching:", StringComparison.Ordinal));

        using var removeBase = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/security/roles/Player/members/{target.Id}") { Content = JsonContent.Create(new UpdateRoleMemberRequest(false)) };
        removeBase.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(removeBase)).StatusCode);
    }

    [Fact]
    public async Task OperationalMetrics_AreBoundedAndRestrictedToSystemAdministration()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"operations-admin-{Guid.NewGuid():N}@local.test", "Administradora operativa", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var academyOwner = UserAccount.Create($"operations-owner-{Guid.NewGuid():N}@local.test", "Propietaria operativa", now);
        academyOwner.AddRole(SystemRole.AcademyOwner, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, academyOwner);
            await db.SaveChangesAsync();
        }

        var variableValue = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/v1/public/bootstrap?ignored={variableValue}")).StatusCode);

        using var administratorRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/operations/metrics");
        administratorRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var administratorResponse = await _client.SendAsync(administratorRequest);
        Assert.Equal(HttpStatusCode.OK, administratorResponse.StatusCode);
        var metrics = await administratorResponse.Content.ReadFromJsonAsync<AdminOperationalMetricsDto>();
        Assert.NotNull(metrics);
        var bootstrap = Assert.Single(metrics!.Buckets, item => item.Method == "GET" && item.Route == "api/v1/public/bootstrap" && item.StatusCode == StatusCodes.Status200OK);
        Assert.True(bootstrap.Count >= 1);
        Assert.DoesNotContain(metrics.Buckets, item => item.Route.Contains(variableValue.ToString(), StringComparison.OrdinalIgnoreCase) || item.Route.Contains('?'));

        using var ownerRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/operations/metrics");
        ownerRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, academyOwner.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(ownerRequest)).StatusCode);
    }

    [Fact]
    public async Task OperationalHealth_IsAggregateOnlyAndRestrictedToSystemAdministration()
    {
        using var denied = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/operations/health");
        denied.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(denied)).StatusCode);

        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/operations/health");
        allowed.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator));
        var response = await _client.SendAsync(allowed);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var status = await response.Content.ReadFromJsonAsync<AdminHealthStatusDto>();
        Assert.NotNull(status);
        Assert.NotEmpty(status!.Checks);
        Assert.All(status.Checks, item => Assert.False(string.IsNullOrWhiteSpace(item.Name)));
    }

    [Fact]
    public async Task RecoveryReadiness_IsReadOnlyAndRestrictedToSystemAdministration()
    {
        using var denied = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/operations/recovery-readiness");
        denied.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(denied)).StatusCode);

        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/operations/recovery-readiness");
        allowed.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator));
        var response = await _client.SendAsync(allowed);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AdminRecoveryReadinessDto>();
        Assert.NotNull(payload);
        Assert.True(payload!.CanConnect);
    }

    [Fact]
    public async Task ValidateMove_AcceptsStandardLegalMove()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/api/v1/chess/validate-move", UriKind.Relative),
            new
            {
                fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
                from = "e2",
                to = "e4"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"san\":\"e4\"", json, StringComparison.Ordinal);
        Assert.Contains("4P3", json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", "g1", "f3", null, "Nf3")]
    [InlineData("rnbqkbnr/1ppppppp/p7/8/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2", "f1", "b5", null, "Bb5")]
    [InlineData("4k3/8/8/8/8/8/8/4K2R w - - 0 1", "h1", "h8", null, "Rh8+")]
    [InlineData("4k3/8/8/8/8/8/8/3QK3 w - - 0 1", "d1", "d7", null, "Qd7+")]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1", "g1", null, "O-O")]
    [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "e5", "d6", null, "exd6")]
    [InlineData("4k3/P7/8/8/8/8/8/4K3 w - - 0 1", "a7", "a8", "q", "a8=Q+")]
    [InlineData("4k3/P7/8/8/8/8/8/4K3 w - - 0 1", "a7", "a8", "r", "a8=R+")]
    [InlineData("4k3/P7/8/8/8/8/8/4K3 w - - 0 1", "a7", "a8", "b", "a8=B")]
    [InlineData("4k3/P7/8/8/8/8/8/4K3 w - - 0 1", "a7", "a8", "n", "a8=N")]
    public async Task ValidateMove_AcceptsEveryStandardPieceAndSpecialRule(string fen, string from, string to, string? promotion, string expectedSan)
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/api/v1/chess/validate-move", UriKind.Relative),
            new { fen, from, to, promotion });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ValidateChessMoveResponse>();
        Assert.NotNull(result);
        Assert.Equal(expectedSan, result!.San);
    }

    [Fact]
    public async Task ValidateMove_RejectsANewMoveWhenThePositionHasAlreadyEnded()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/api/v1/chess/validate-move", UriKind.Relative),
            new { fen = "4k3/8/8/8/8/8/8/2B1K3 w - - 0 1", from = "c1", to = "h6" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("chess.game_over", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("rnbqkbnr/pppp1ppp/8/4p3/6P1/5P2/PPPPP2P/RNBQKBNR b KQkq - 0 2", "d8", "h4", "Qh4#", "0-1", "Checkmate")]
    [InlineData("4k3/8/8/8/8/8/8/2B1K1N1 w - - 99 50", "g1", "f3", "Nf3", "1/2-1/2", "FiftyMoveRule")]
    [InlineData("7k/5Q2/5K2/8/8/8/8/8 w - - 0 1", "f7", "g6", "Qg6$", "1/2-1/2", "Stalemate")]
    public async Task ValidateMove_ReportsTerminalCheckmateAndFiftyMoveDraw(string fen, string from, string to, string expectedSan, string expectedResult, string expectedTerminationReason)
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/api/v1/chess/validate-move", UriKind.Relative),
            new { fen, from, to });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ValidateChessMoveResponse>();
        Assert.NotNull(result);
        Assert.Equal(expectedSan, result!.San);
        Assert.True(result.IsGameOver);
        Assert.Equal(expectedResult, result.Result);
        Assert.Equal(expectedTerminationReason, result.TerminationReason);
    }

    [Fact]
    public async Task ValidateMove_RejectsIllegalMove()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/api/v1/chess/validate-move", UriKind.Relative),
            new
            {
                fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
                from = "e2",
                to = "e5"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("chess.illegal_move", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidateMove_RejectsInvalidFen()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/api/v1/chess/validate-move", UriKind.Relative),
            new { fen = "not-a-fen", from = "e2", to = "e4" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("chess.invalid_fen", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GameCreation_UsesTheRequestedActiveVariant()
    {
        var now = DateTimeOffset.UtcNow;
        var creator = UserAccount.Create($"game-scope-creator-{Guid.NewGuid():N}@local.test", "Creador estándar", now);
        var opponent = UserAccount.Create($"game-scope-opponent-{Guid.NewGuid():N}@local.test", "Rival estándar", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(creator, opponent);
            await db.SaveChangesAsync();
        }

        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games")
        {
            Content = new StringContent($"{{\"opponentId\":\"{opponent.Id}\",\"timeControl\":\"5+3\",\"variant\":\"chess960\"}}", Encoding.UTF8, "application/json")
        };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, creator.Id));
        var created = await _client.SendAsync(create);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var game = (await created.Content.ReadFromJsonAsync<GameDto>())!;
        Assert.Equal("chess960", game.Variant);
        Assert.Equal("5+3", game.TimeControl);
        Assert.NotEqual("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", game.InitialFen);
    }

    [Fact]
    public async Task GameCreation_RejectsAPlayerAlreadyInAnActiveGameWithoutCreatingAnotherGame()
    {
        var now = DateTimeOffset.UtcNow;
        var creator = UserAccount.Create($"game-busy-creator-{Guid.NewGuid():N}@local.test", "Creador ocupado", now);
        var firstOpponent = UserAccount.Create($"game-busy-first-{Guid.NewGuid():N}@local.test", "Primer rival", now);
        var secondOpponent = UserAccount.Create($"game-busy-second-{Guid.NewGuid():N}@local.test", "Segundo rival", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(creator, firstOpponent, secondOpponent);
            await db.SaveChangesAsync();
        }

        using (var first = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games") { Content = JsonContent.Create(new CreateGameRequest(firstOpponent.Id, "5+3")) })
        {
            first.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, creator.Id));
            Assert.Equal(HttpStatusCode.Created, (await _client.SendAsync(first)).StatusCode);
        }

        using var second = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games") { Content = JsonContent.Create(new CreateGameRequest(secondOpponent.Id, "10+0")) };
        second.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, creator.Id));
        var rejected = await _client.SendAsync(second);

        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        Assert.Contains("game.player_busy", await rejected.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        using var verification = _factory.Services.CreateScope();
        var games = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().Games.Where(item => item.WhitePlayerId == creator.Id || item.BlackPlayerId == creator.Id).ToArrayAsync();
        Assert.Single(games);
    }

    [Fact]
    public async Task PositionAnalysis_IsPublicRateLimitedBoundedAndNeverCreatesAGame()
    {
        var requestBody = new AnalyzeChessPositionRequest("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 2);
        int gamesBefore;
        using (var before = _factory.Services.CreateScope())
        {
            gamesBefore = await before.ServiceProvider.GetRequiredService<ChessDbContext>().Games.CountAsync();
        }
        var response = await _client.PostAsJsonAsync(new Uri("/api/v1/chess/analyze", UriKind.Relative), requestBody);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var analysis = await response.Content.ReadFromJsonAsync<AnalyzeChessPositionResponse>();
        Assert.NotNull(analysis);
        Assert.Equal("Material evaluator (deterministic)", analysis!.Evaluator);
        Assert.Equal(1, analysis.Depth);
        Assert.Equal(0, analysis.EvaluationCentipawns);
        Assert.Equal(2, analysis.Lines.Count);
        Assert.All(analysis.Lines, line => Assert.NotEqual(requestBody.Fen, line.FenAfter));
        using var verification = _factory.Services.CreateScope();
        Assert.Equal(gamesBefore, await verification.ServiceProvider.GetRequiredService<ChessDbContext>().Games.CountAsync());
    }

    [Fact]
    public async Task PositionAnalysis_RejectsRequestsThatExceedThePublicHardLimit()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"analysis-limit-{Guid.NewGuid():N}@local.test", "Analista limitado", now);
        player.AddRole(SystemRole.Player, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(player);
            await db.SaveChangesAsync();
        }

        var requestBody = new AnalyzeChessPositionRequest("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 6);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/chess/analyze") { Content = JsonContent.Create(requestBody) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;
        Assert.NotEmpty(problem.Extensions);
    }

    [Fact]
    public async Task ChessAnalysisService_EnforcesTheConfiguredProfileBeforeCallingTheEngine()
    {
        var rules = new RecordingChessRulesEngine();
        using var service = new ChessAnalysisService(
            rules,
            Options.Create(new ChessAnalysisOptions
            {
                MaximumConcurrentRequests = 1,
                TimeoutMilliseconds = 500,
                MaximumCandidateLines = 1,
                EngineProfile = "TestBoundedProfile"
            }));

        var exception = await Assert.ThrowsAsync<DomainException>(() =>
            service.AnalyzeAsync("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 2, CancellationToken.None));

        Assert.Equal("chess.analysis_limit_exceeded", exception.Code);
        Assert.False(rules.WasAskedToAnalyze);
    }

    [Fact]
    public async Task ChessAnalysisService_StopsACooperativeEngineAtTheConfiguredTimeout()
    {
        var rules = new CancellationAwareChessRulesEngine();
        using var service = new ChessAnalysisService(
            rules,
            Options.Create(new ChessAnalysisOptions
            {
                MaximumConcurrentRequests = 1,
                TimeoutMilliseconds = 50,
                MaximumCandidateLines = 1,
                EngineProfile = "TestTimeoutProfile"
            }));

        var exception = await Assert.ThrowsAsync<DomainException>(() =>
            service.AnalyzeAsync("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 1, CancellationToken.None));

        Assert.Equal("chess.analysis_timeout", exception.Code);
        Assert.True(rules.WasAskedToAnalyze);
        Assert.True(rules.ObservedCancellation);
    }

    [Fact]
    public async Task Games_RequireAuthentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{Guid.NewGuid()}");
        request.Headers.Add("X-Correlation-Id", "api-authentication_20261106");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.Contains("WWW-Authenticate"));
        var body = await response.Content.ReadAsStringAsync();
        using var problem = JsonDocument.Parse(body);
        Assert.Equal("identity.authentication_required", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal("api-authentication_20261106", problem.RootElement.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task JwtFailures_ExposeSafeTypedProblemsWhilePreservingBearerChallenge()
    {
        async Task AssertFailureAsync(string token, string expectedCode, string correlationId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/games/mine");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add("X-Correlation-Id", correlationId);
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.True(response.Headers.Contains("WWW-Authenticate"));
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(expectedCode, problem.RootElement.GetProperty("code").GetString());
            Assert.Equal(correlationId, problem.RootElement.GetProperty("correlationId").GetString());
        }

        await AssertFailureAsync("not-a-jwt", "identity.invalid_token", "jwt-invalid_20261106");
        await AssertFailureAsync(CreateToken(SystemRole.Player, expiresAtUtc: DateTime.UtcNow.AddMinutes(-2)), "identity.expired_token", "jwt-expired_20261106");

        var revoked = UserAccount.Create($"jwt-revoked-{Guid.NewGuid():N}@local.test", "Sesión revocada", DateTimeOffset.UtcNow);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(revoked);
            await db.SaveChangesAsync();
            revoked.InvalidateSessions(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }
        await AssertFailureAsync(CreateToken(SystemRole.Player, revoked.Id), "identity.session_revoked", "jwt-revoked_20261106");
    }

    [Fact]
    public async Task AuthenticationAndAuthorizationFailures_UseTheUniformCorrelatedProblemContract()
    {
        using var anonymous = new HttpRequestMessage(HttpMethod.Get, "/api/v1/games/mine");
        anonymous.Headers.Add("X-Correlation-Id", "uniform-401_20261109");
        var unauthorized = await _client.SendAsync(anonymous);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.True(unauthorized.Headers.Contains("WWW-Authenticate"));
        Assert.Equal("application/problem+json", unauthorized.Content.Headers.ContentType?.MediaType);
        using (var problem = JsonDocument.Parse(await unauthorized.Content.ReadAsStringAsync()))
        {
            Assert.Equal("identity.authentication_required", problem.RootElement.GetProperty("code").GetString());
            Assert.Equal("uniform-401_20261109", problem.RootElement.GetProperty("correlationId").GetString());
        }

        using var denied = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/academies");
        denied.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player));
        denied.Headers.Add("X-Correlation-Id", "uniform-403_20261109");
        var forbidden = await _client.SendAsync(denied);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal("application/problem+json", forbidden.Content.Headers.ContentType?.MediaType);
        using var forbiddenProblem = JsonDocument.Parse(await forbidden.Content.ReadAsStringAsync());
        Assert.Equal("identity.access_denied", forbiddenProblem.RootElement.GetProperty("code").GetString());
        Assert.Equal("uniform-403_20261109", forbiddenProblem.RootElement.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task MyGames_RequireAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/games/mine", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GameHubNegotiation_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri("/hubs/games/negotiate?negotiateVersion=1", UriKind.Relative), null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ClassroomHubNegotiation_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri("/hubs/classrooms/negotiate?negotiateVersion=1", UriKind.Relative), null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task BattleRushHubNegotiation_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri("/hubs/battle-rush/negotiate?negotiateVersion=1", UriKind.Relative), null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task BattleRushHubNegotiation_AcceptsBrowserQueryAccessToken()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"battle-hub-browser-{Guid.NewGuid():N}@local.test", "Jugador Battle navegador", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var seedDb = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            seedDb.Users.Add(player);
            await seedDb.SaveChangesAsync();
        }

        var token = CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id);
        var response = await _client.PostAsync(new Uri($"/hubs/battle-rush/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GameResignation_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/games/{Guid.NewGuid()}/resign", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GameCancellation_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/games/{Guid.NewGuid()}/cancel", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GameCancellation_IsIdempotentBeforeTheFirstMoveAndDoesNotSettleRating()
    {
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"cancel-retry-white-{Guid.NewGuid():N}@local.test", "Blancas", now);
        var black = UserAccount.Create($"cancel-retry-black-{Guid.NewGuid():N}@local.test", "Negras", now);
        var game = Game.Create(white.Id, black.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            db.Games.Add(game);
            await db.SaveChangesAsync();
        }

        async Task<GameDto> CancelAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/cancel");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<GameDto>())!;
        }

        var first = await CancelAsync();
        var retry = await CancelAsync();
        Assert.Equal("Cancelled", first.Status);
        Assert.Null(first.Result);
        Assert.Equal(first.Revision, retry.Revision);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(GameStatus.Cancelled, (await verificationDb.Games.SingleAsync(item => item.Id == game.Id)).Status);
        Assert.Empty(await verificationDb.RatingChanges.Where(item => item.GameId == game.Id).ToArrayAsync());
        Assert.Equal(2, await verificationDb.AuditEvents.CountAsync(item => item.ActorUserId == white.Id && item.Method == "POST" && item.Route == $"/api/v1/games/{game.Id}/cancel" && item.StatusCode == StatusCodes.Status200OK));
    }

    [Fact]
    public async Task GameCancellation_RejectsStartedAndTournamentGames()
    {
        var now = DateTimeOffset.UtcNow;
        var startedWhite = UserAccount.Create($"cancel-started-white-{Guid.NewGuid():N}@local.test", "Blancas iniciadas", now);
        var startedBlack = UserAccount.Create($"cancel-started-black-{Guid.NewGuid():N}@local.test", "Negras iniciadas", now);
        var tournamentWhite = UserAccount.Create($"cancel-tournament-white-{Guid.NewGuid():N}@local.test", "Blancas torneo", now);
        var tournamentBlack = UserAccount.Create($"cancel-tournament-black-{Guid.NewGuid():N}@local.test", "Negras torneo", now);
        var initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var startedGame = Game.Create(startedWhite.Id, startedBlack.Id, "standard", "5+3", 300_000, initialFen, now);
        startedGame.RecordValidatedMove(Guid.NewGuid(), startedWhite.Id, 0, "e2", "e4", null, "e4", "after-e4", "1. e4", now);
        var tournamentGame = Game.Create(tournamentWhite.Id, tournamentBlack.Id, "standard", "5+3", 300_000, initialFen, now);
        var tournament = Tournament.Create($"CANCEL-{Guid.NewGuid():N}", "Torneo no anulable", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 300, 3, 1, 0, 3500, 2, 2, "Public");
        var round = TournamentRound.Create(tournament.Id, 1, now);
        var pairing = TournamentPairing.Create(tournament.Id, round.Id, tournamentWhite.Id, tournamentBlack.Id, tournamentGame.Id, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(startedWhite, startedBlack, tournamentWhite, tournamentBlack);
            db.Games.AddRange(startedGame, tournamentGame);
            db.Tournaments.Add(tournament);
            db.TournamentRounds.Add(round);
            db.TournamentPairings.Add(pairing);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> CancelAsync(Guid gameId, Guid actorId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{gameId}/cancel");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actorId));
            return await _client.SendAsync(request);
        }

        var startedResponse = await CancelAsync(startedGame.Id, startedWhite.Id);
        Assert.Equal(HttpStatusCode.Conflict, startedResponse.StatusCode);
        Assert.Contains("game.cancel_after_move", await startedResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var tournamentResponse = await CancelAsync(tournamentGame.Id, tournamentWhite.Id);
        Assert.Equal(HttpStatusCode.Conflict, tournamentResponse.StatusCode);
        Assert.Contains("game.tournament_cancellation_forbidden", await tournamentResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GameCancellation_ReleasesBothPlayersForAnotherDirectGame()
    {
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"cancel-release-white-{Guid.NewGuid():N}@local.test", "Blancas disponibles", now);
        var black = UserAccount.Create($"cancel-release-black-{Guid.NewGuid():N}@local.test", "Negras disponibles", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> CreateAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games")
            {
                Content = JsonContent.Create(new CreateGameRequest(black.Id, "5+3"))
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
            return await _client.SendAsync(request);
        }

        var firstResponse = await CreateAsync();
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        var first = (await firstResponse.Content.ReadFromJsonAsync<GameDto>())!;
        using (var cancel = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{first.Id}/cancel"))
        {
            cancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(cancel)).StatusCode);
        }

        var replacementResponse = await CreateAsync();
        Assert.Equal(HttpStatusCode.Created, replacementResponse.StatusCode);
        var replacement = (await replacementResponse.Content.ReadFromJsonAsync<GameDto>())!;
        Assert.NotEqual(first.Id, replacement.Id);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(GameStatus.Cancelled, (await verificationDb.Games.SingleAsync(item => item.Id == first.Id)).Status);
        Assert.Equal(2, await verificationDb.ActiveGameParticipants.CountAsync(item => item.GameId == replacement.Id));
        Assert.Empty(await verificationDb.ActiveGameParticipants.Where(item => item.GameId == first.Id).ToArrayAsync());
    }

    [Fact]
    public async Task GameResignation_RetryReturnsTheDurableTerminalSnapshotWithoutDoubleSettlement()
    {
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"resign-retry-white-{Guid.NewGuid():N}@local.test", "Blancas", now);
        var black = UserAccount.Create($"resign-retry-black-{Guid.NewGuid():N}@local.test", "Negras", now);
        var game = Game.Create(white.Id, black.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            db.Games.Add(game);
            await db.SaveChangesAsync();
        }

        async Task<GameDto> ResignAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/resign");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<GameDto>())!;
        }

        var first = await ResignAsync();
        var retry = await ResignAsync();
        Assert.Equal("Finished", first.Status);
        Assert.Equal("0-1", first.Result);
        Assert.Equal(first.Revision, retry.Revision);
        Assert.Equal(first.Result, retry.Result);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(GameStatus.Finished, (await verificationDb.Games.SingleAsync(item => item.Id == game.Id)).Status);
        Assert.Equal(2, await verificationDb.RatingChanges.CountAsync(item => item.GameId == game.Id));
        Assert.Equal(2, await verificationDb.AuditEvents.CountAsync(item => item.ActorUserId == white.Id && item.Method == "POST" && item.Route == $"/api/v1/games/{game.Id}/resign" && item.StatusCode == StatusCodes.Status200OK));
    }

    [Fact]
    public async Task GameChallenges_RequireAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/game-challenges/mine", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GameChallengeCreation_RequiresAuthentication()
    {
        var response = await _client.PostAsJsonAsync(new Uri("/api/v1/game-challenges", UriKind.Relative), new { opponentUserId = Guid.NewGuid(), timeControl = "10+0" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PlayerDirectory_SearchesByUserNameAsWellAsDisplayName()
    {
        var now = DateTimeOffset.UtcNow;
        var actor = UserAccount.Create($"directory-actor-{Guid.NewGuid():N}@local.test", "Directorio actor", now);
        var usernameToken = $"directory-{Guid.NewGuid():N}"[..20];
        var target = UserAccount.Create($"{usernameToken}@local.test", "Nombre visible distinto", now, usernameToken);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(actor, target);
            await db.SaveChangesAsync();
        }

        using (var verification = _factory.Services.CreateScope())
        {
            var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var storedTarget = await db.Users.AsNoTracking().SingleAsync(item => item.Id == target.Id);
            Assert.True(storedTarget.IsActive);
            Assert.Equal(usernameToken.ToUpperInvariant(), storedTarget.NormalizedUserName);
            Assert.False(await db.UserChallengeBlocks.AnyAsync(block => (block.UserId == actor.Id && block.BlockedUserId == target.Id) || (block.UserId == target.Id && block.BlockedUserId == actor.Id)));
            var identityStore = verification.ServiceProvider.GetRequiredService<IIdentityStore>();
            var matches = await identityStore.ListActiveUsersAsync(actor.Id, usernameToken, CancellationToken.None);
            Assert.Contains(matches, item => item.Id == target.Id);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/game-challenges/players?search={usernameToken}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actor.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var players = (await response.Content.ReadFromJsonAsync<PlayerDirectoryEntryDto[]>())!;
        Assert.Contains(players, item => item.UserId == target.Id && item.DisplayName == "Nombre visible distinto");
    }

    [Fact]
    public async Task OpenChallenge_AppearsInThePublicLobbyAndCanBeAcceptedByAnEligiblePlayer()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"open-challenge-owner-{Guid.NewGuid():N}@local.test", "Desafiante público", now);
        var opponent = UserAccount.Create($"open-challenge-rival-{Guid.NewGuid():N}@local.test", "Rival disponible", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(challenger, opponent);
            await db.SaveChangesAsync();
        }

        GameChallengeDto created;
        using (var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-challenges/open")
        {
            Content = JsonContent.Create(new CreateOpenGameChallengeRequest("10+0", "standard", -200, 300))
        })
        {
            create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
            var response = await _client.SendAsync(create);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            created = (await response.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        }

        Assert.True(created.IsOpen);
        Assert.Null(created.OpponentUserId);
        Assert.Equal(1300, created.MinimumRating);
        Assert.Equal(1800, created.MaximumRating);

        using (var available = new HttpRequestMessage(HttpMethod.Get, "/api/v1/game-challenges/available"))
        {
            available.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, opponent.Id));
            var response = await _client.SendAsync(available);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains((await response.Content.ReadFromJsonAsync<GameChallengeDto[]>())!, item => item.Id == created.Id && item.IsOpen);
        }

        using var accept = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/game-challenges/{created.Id}/accept");
        accept.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, opponent.Id));
        var acceptedResponse = await _client.SendAsync(accept);
        Assert.Equal(HttpStatusCode.OK, acceptedResponse.StatusCode);
        var accepted = (await acceptedResponse.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        Assert.Equal(opponent.Id, accepted.OpponentUserId);
        Assert.NotNull(accepted.GameId);

        using (var mine = new HttpRequestMessage(HttpMethod.Get, "/api/v1/game-challenges/mine"))
        {
            mine.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
            var response = await _client.SendAsync(mine);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains((await response.Content.ReadFromJsonAsync<GameChallengeDto[]>())!, item => item.Id == created.Id && item.Status == "Accepted" && item.GameId == accepted.GameId && item.OpponentUserId == opponent.Id);
        }

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Contains(await verificationDb.Games.AsNoTracking().ToArrayAsync(), game => game.Id == accepted.GameId && game.WhitePlayerId == challenger.Id && game.BlackPlayerId == opponent.Id);
    }

    [Fact]
    public async Task DirectChallenge_PersistsOnePrivateNotificationAndOutboxForTheInvitedPlayer()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"challenge-notification-challenger-{Guid.NewGuid():N}@local.test", "Desafiante", now);
        var opponent = UserAccount.Create($"challenge-notification-opponent-{Guid.NewGuid():N}@local.test", "Invitado", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(challenger, opponent);
            await db.SaveChangesAsync();
        }

        async Task<GameChallengeDto> CreateAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-challenges") { Content = JsonContent.Create(new CreateGameChallengeRequest(opponent.Id, "5+3")) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        }

        var created = await CreateAsync();
        var replay = await CreateAsync();
        Assert.Equal(created.Id, replay.Id);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var notification = Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == opponent.Id && item.Type == "game.challenge_requested").ToArrayAsync());
        Assert.Equal("/jugar", notification.TargetPath);
        Assert.Single(await verificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
        Assert.Empty(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == challenger.Id && item.Type == "game.challenge_requested").ToArrayAsync());
    }

    [Fact]
    public async Task DirectChallenge_UsesConfirmedStandardScopeAndRejectsLegacyOnlyFields()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"challenge-scope-challenger-{Guid.NewGuid():N}@local.test", "Desafiante de alcance", now);
        var opponent = UserAccount.Create($"challenge-scope-opponent-{Guid.NewGuid():N}@local.test", "Invitado de alcance", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(challenger, opponent);
            await db.SaveChangesAsync();
        }

        using (var unsupported = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-challenges")
        {
            Content = new StringContent($"{{\"opponentUserId\":\"{opponent.Id}\",\"timeControl\":\"5+3\",\"eloMinimo\":1200,\"variante\":\"chess960\"}}", Encoding.UTF8, "application/json")
        })
        {
            unsupported.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(unsupported)).StatusCode);
        }

        GameChallengeDto challenge;
        using (var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-challenges") { Content = JsonContent.Create(new CreateGameChallengeRequest(opponent.Id, "5+3")) })
        {
            create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
            var response = await _client.SendAsync(create);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            challenge = (await response.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        }

        Assert.Equal(opponent.Id, challenge.OpponentUserId);
        Assert.Equal("5+3", challenge.TimeControl);
        Assert.InRange(challenge.ExpiresAtUtc - challenge.CreatedAtUtc, TimeSpan.FromMinutes(29), TimeSpan.FromMinutes(31));
        using var accept = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/game-challenges/{challenge.Id}/accept");
        accept.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, opponent.Id));
        var accepted = await _client.SendAsync(accept);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var acceptedChallenge = (await accepted.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal("standard", (await verificationDb.Games.SingleAsync(item => item.Id == acceptedChallenge.GameId)).Variant);
    }

    [Fact]
    public async Task DirectChallenge_RejectsAnOpponentAlreadyInAnActiveGameWithoutSideEffects()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"challenge-available-challenger-{Guid.NewGuid():N}@local.test", "Desafiante disponible", now);
        var busyOpponent = UserAccount.Create($"challenge-available-opponent-{Guid.NewGuid():N}@local.test", "Rival ocupado", now);
        var activeRival = UserAccount.Create($"challenge-available-rival-{Guid.NewGuid():N}@local.test", "Partida activa", now);
        var pendingOpponent = UserAccount.Create($"challenge-accept-opponent-{Guid.NewGuid():N}@local.test", "Rival pendiente", now);
        var blockingRival = UserAccount.Create($"challenge-accept-rival-{Guid.NewGuid():N}@local.test", "Rival bloqueante", now);
        var activeGame = Game.Create(busyOpponent.Id, activeRival.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(challenger, busyOpponent, activeRival, pendingOpponent, blockingRival); db.Games.Add(activeGame);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-challenges") { Content = JsonContent.Create(new CreateGameChallengeRequest(busyOpponent.Id, "5+3")) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(request)).StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Empty(await verificationDb.GameChallenges.Where(item => item.ChallengerUserId == challenger.Id && item.OpponentUserId == busyOpponent.Id).ToArrayAsync());
        Assert.Empty(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == busyOpponent.Id && item.Type == "game.challenge_requested").ToArrayAsync());
        Assert.Contains(await verificationDb.AuditEvents.Where(item => item.ActorUserId == challenger.Id && item.Route == "/api/v1/game-challenges").ToArrayAsync(), item => item.Method == "POST" && item.StatusCode == StatusCodes.Status409Conflict);

        using var createPending = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-challenges") { Content = JsonContent.Create(new CreateGameChallengeRequest(pendingOpponent.Id, "5+3")) };
        createPending.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
        var created = await _client.SendAsync(createPending);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var pendingChallenge = (await created.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        using (var blockAcceptance = _factory.Services.CreateScope())
        {
            var db = blockAcceptance.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Games.Add(Game.Create(pendingOpponent.Id, blockingRival.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now));
            await db.SaveChangesAsync();
        }
        using var accept = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/game-challenges/{pendingChallenge.Id}/accept");
        accept.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, pendingOpponent.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(accept)).StatusCode);
        Assert.Equal(GameChallengeStatus.Pending, (await verificationDb.GameChallenges.SingleAsync(item => item.Id == pendingChallenge.Id)).Status);
        Assert.Empty(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == challenger.Id && item.Type == "game.challenge_accepted").ToArrayAsync());
    }

    [Fact]
    public async Task DirectChallenge_CancellationIsPrivateAuthorizedAndIdempotent()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"challenge-cancel-challenger-{Guid.NewGuid():N}@local.test", "Desafiante", now);
        var opponent = UserAccount.Create($"challenge-cancel-opponent-{Guid.NewGuid():N}@local.test", "Invitado", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(challenger, opponent);
            await db.SaveChangesAsync();
        }

        GameChallengeDto challenge;
        using (var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-challenges") { Content = JsonContent.Create(new CreateGameChallengeRequest(opponent.Id, "5+3")) })
        {
            create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
            var response = await _client.SendAsync(create);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            challenge = (await response.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        }
        using (var forbidden = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/game-challenges/{challenge.Id}/cancel"))
        {
            forbidden.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, opponent.Id));
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(forbidden)).StatusCode);
        }

        async Task<GameChallengeDto> CancelAsync()
        {
            using var cancel = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/game-challenges/{challenge.Id}/cancel");
            cancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
            var response = await _client.SendAsync(cancel);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        }

        Assert.Equal("Cancelled", (await CancelAsync()).Status);
        Assert.Equal("Cancelled", (await CancelAsync()).Status);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(Chess.Domain.Games.GameChallengeStatus.Cancelled, (await verificationDb.GameChallenges.SingleAsync(item => item.Id == challenge.Id)).Status);
        var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == challenger.Id).ToArrayAsync();
        Assert.Equal(2, audits.Count(item => item.Method == "POST" && item.Route == $"/api/v1/game-challenges/{challenge.Id}/cancel" && item.StatusCode == StatusCodes.Status200OK));
    }

    [Fact]
    public async Task Studies_DefaultToAuthenticatedAccessWhileTheirExplicitPublicCatalogRemainsAnonymous()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(new Uri("/api/v1/studies/mine", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsJsonAsync(new Uri("/api/v1/studies", UriKind.Relative), new SaveStudyRequest("Sin sesión", "No debe persistir.", "Private", "Active"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync(new Uri("/api/v1/studies/public", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task PublicStudyDiscovery_SearchesPublishedContentAndPaginatesWithoutExposingPrivateStudies()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"study-discovery-{suffix}@local.test", "Autora de estudio", now);
        var matching = Study.Create(owner.Id, "Defensa Siciliana", "Ideas para negras", StudyVisibility.Public, PublicationStatus.Active, now);
        var byChapter = Study.Create(owner.Id, "Repertorio", "", StudyVisibility.Public, PublicationStatus.Active, now.AddMinutes(-1));
        var privateStudy = Study.Create(owner.Id, "Privado Siciliana", "No debe verse", StudyVisibility.Private, PublicationStatus.Active, now);
        var chapter = StudyChapter.Create(byChapter.Id, "Táctica Siciliana", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", "*", "white", 0);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner); db.Studies.AddRange(matching, byChapter, privateStudy); db.StudyChapters.Add(chapter);
            await db.SaveChangesAsync();
        }

        var response = await _client.GetAsync("/api/v1/studies/public/discover?search=Siciliana&page=1&pageSize=1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PublicStudyPageDto>();
        Assert.NotNull(page); Assert.Equal(1, page!.Page); Assert.Equal(1, page.PageSize); Assert.True(page.TotalCount >= 2);
        Assert.Single(page.Items); Assert.DoesNotContain(page.Items, item => item.Id == privateStudy.Id);

        var chapterSearch = await _client.GetFromJsonAsync<PublicStudyPageDto>("/api/v1/studies/public/discover?search=Táctica&page=1&pageSize=12");
        Assert.Contains(chapterSearch!.Items, item => item.Id == byChapter.Id);
        Assert.DoesNotContain(chapterSearch.Items, item => item.Id == privateStudy.Id);
    }

    [Fact]
    public async Task Matchmaking_RequiresAuthentication()
    {
        var response = await _client.PostAsJsonAsync(new Uri("/api/v1/game-matchmaking", UriKind.Relative), new { timeControl = "10+0" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GameClock_RecoversAnExpiredDurableGameAfterAHostDowntime()
    {
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"clock-recovery-white-{Guid.NewGuid():N}@local.test", "Blancas reloj", now);
        var black = UserAccount.Create($"clock-recovery-black-{Guid.NewGuid():N}@local.test", "Negras reloj", now);
        var game = Game.Create(white.Id, black.Id, "standard", "1+0", 1_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now.AddSeconds(-5));
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            db.Games.Add(game);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{game.Id}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var recovered = (await response.Content.ReadFromJsonAsync<GameDto>())!;
        Assert.Equal("Finished", recovered.Status);
        Assert.Equal("0-1", recovered.Result);
        Assert.Equal(0, recovered.WhiteTimeMs);
        using var verification = _factory.Services.CreateScope();
        Assert.Equal(GameStatus.Finished, (await verification.ServiceProvider.GetRequiredService<ChessDbContext>().Games.SingleAsync(item => item.Id == game.Id)).Status);
    }

    [Fact]
    public async Task MatchmakingCancellation_IsIdempotentForTheQueuedPlayer()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"matchmaking-cancel-{Guid.NewGuid():N}@local.test", "Jugador cancela búsqueda", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(player);
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.Player, player.Id);
        using (var join = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-matchmaking") { Content = JsonContent.Create(new JoinMatchmakingRequest("5+3")) })
        {
            join.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Created, (await _client.SendAsync(join)).StatusCode);
        }

        async Task<MatchmakingTicketDto> CancelAsync()
        {
            using var cancel = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-matchmaking/cancel");
            cancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(cancel);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<MatchmakingTicketDto>())!;
        }

        var first = await CancelAsync();
        var replay = await CancelAsync();
        Assert.Equal("Cancelled", first.Status);
        Assert.Equal(first.Id, replay.Id);
        Assert.Equal("Cancelled", replay.Status);
    }

    [Fact]
    public async Task MatchmakingMine_DoesNotReopenAResolvedGameAfterThePlayerCancelsIt()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"matchmaking-return-{Guid.NewGuid():N}@local.test", "Jugador que vuelve", now);
        var opponent = UserAccount.Create($"matchmaking-return-rival-{Guid.NewGuid():N}@local.test", "Rival de partida anulada", now);
        var game = Game.Create(player.Id, opponent.Id, "standard", "10+0", 600_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        game.CancelBeforeFirstMove(now.AddSeconds(1));
        var ticket = GameMatchmakingTicket.Create(player.Id, "10+0", "standard", now, now.AddMinutes(5));
        ticket.Match(game.Id, now.AddMilliseconds(100));

        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(player, opponent);
            db.Games.Add(game);
            db.GameMatchmakingTickets.Add(ticket);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/game-matchmaking/mine");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Matchmaking_UsesRatingWindowAndRejectsAPlayerWithAnActiveGame()
    {
        var now = DateTimeOffset.UtcNow;
        var lowRated = UserAccount.Create($"matchmaking-low-{Guid.NewGuid():N}@local.test", "Rango inicial", now);
        var highRated = UserAccount.Create($"matchmaking-high-{Guid.NewGuid():N}@local.test", "Rango alto", now);
        var compatible = UserAccount.Create($"matchmaking-compatible-{Guid.NewGuid():N}@local.test", "Rango compatible", now);
        var busy = UserAccount.Create($"matchmaking-busy-{Guid.NewGuid():N}@local.test", "Jugador ocupado", now);
        var busyOpponent = UserAccount.Create($"matchmaking-busy-opponent-{Guid.NewGuid():N}@local.test", "Rival ocupado", now);
        var highRating = PlayerRating.Create(highRated.Id, now);
        for (var attempt = 0; attempt < 5; attempt++) highRating.ApplyResult(3000, 1m, now.AddSeconds(attempt + 1));
        Assert.True(highRating.Rating - PlayerRating.InitialRating > 100);
        var activeGame = Game.Create(busy.Id, busyOpponent.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(lowRated, highRated, compatible, busy, busyOpponent);
            db.PlayerRatings.Add(highRating);
            db.Games.Add(activeGame);
            await db.SaveChangesAsync();
        }

        async Task<(HttpStatusCode Status, MatchmakingTicketDto? Ticket)> JoinAsync(Guid userId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-matchmaking") { Content = JsonContent.Create(new JoinMatchmakingRequest("5+3")) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, userId));
            var response = await _client.SendAsync(request);
            return (response.StatusCode, response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<MatchmakingTicketDto>() : null);
        }

        var low = await JoinAsync(lowRated.Id);
        var high = await JoinAsync(highRated.Id);
        Assert.Equal(HttpStatusCode.Created, low.Status); Assert.Equal("Queued", low.Ticket!.Status);
        Assert.Equal(HttpStatusCode.Created, high.Status); Assert.Equal("Queued", high.Ticket!.Status); Assert.Null(high.Ticket.GameId);

        var compatibleResult = await JoinAsync(compatible.Id);
        Assert.Equal(HttpStatusCode.Created, compatibleResult.Status); Assert.Equal("Matched", compatibleResult.Ticket!.Status); Assert.NotNull(compatibleResult.Ticket.GameId);

        var busyResult = await JoinAsync(busy.Id);
        Assert.Equal(HttpStatusCode.Conflict, busyResult.Status);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var highTicket = await verificationDb.GameMatchmakingTickets.SingleAsync(item => item.UserId == highRated.Id);
        Assert.Equal(GameMatchmakingTicketStatus.Queued, highTicket.Status);
        Assert.Empty(await verificationDb.GameMatchmakingTickets.Where(item => item.UserId == busy.Id).ToArrayAsync());
        var matchNotification = Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == lowRated.Id && item.Type == "game.matchmaking_matched").ToArrayAsync());
        Assert.Equal($"/jugar/partidas/{compatibleResult.Ticket.GameId}", matchNotification.TargetPath);
        Assert.Single(await verificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == matchNotification.Id).ToArrayAsync());
    }

    [Fact]
    public async Task Matchmaking_ExpandsTheEligibleEloRangeForAWaitingTicket()
    {
        var now = DateTimeOffset.UtcNow;
        var waitingPlayer = UserAccount.Create($"matchmaking-waiting-{Guid.NewGuid():N}@local.test", "Jugador en espera", now);
        var joiningPlayer = UserAccount.Create($"matchmaking-joining-{Guid.NewGuid():N}@local.test", "Jugador que ingresa", now);
        var waitingRating = PlayerRating.Create(waitingPlayer.Id, now);
        var attempt = 0;
        while (waitingRating.Rating - PlayerRating.InitialRating <= 100)
            // A first Glicko-2 win against a 3000-rated player can legitimately jump
            // more than this scenario's three-minute matchmaking window. Use the
            // baseline opponent so this fixture remains inside the intended expanded
            // range (101–250) and tests queue-time expansion, not rating arithmetic.
            waitingRating.ApplyResult(PlayerRating.InitialRating, 1m, now.AddSeconds(++attempt));
        Assert.InRange(waitingRating.Rating - PlayerRating.InitialRating, 101, 250);
        var waitingTicket = GameMatchmakingTicket.Create(waitingPlayer.Id, "7+4", now.AddMinutes(-3), now.AddMinutes(2));

        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(waitingPlayer, joiningPlayer);
            db.PlayerRatings.Add(waitingRating);
            db.GameMatchmakingTickets.Add(waitingTicket);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/game-matchmaking") { Content = JsonContent.Create(new JoinMatchmakingRequest("7+4")) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, joiningPlayer.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<MatchmakingTicketDto>())!;
        Assert.Equal("Matched", result.Status);
        Assert.NotNull(result.GameId);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.All(await verificationDb.GameMatchmakingTickets.Where(item => item.UserId == waitingPlayer.Id || item.UserId == joiningPlayer.Id).ToArrayAsync(), ticket =>
        {
            Assert.Equal(GameMatchmakingTicketStatus.Matched, ticket.Status);
            Assert.Equal(result.GameId, ticket.GameId);
        });
    }

    [Fact]
    public async Task PlayerRole_IsForbiddenFromBackofficeEvenWithAValidSession()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/academies");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player));
        request.Headers.Add("X-Correlation-Id", "api-authorization_20261106");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var problem = JsonDocument.Parse(body);
        Assert.Equal("identity.access_denied", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal("api-authorization_20261106", problem.RootElement.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task PolicyDeniedAuthenticatedWrite_IsAuditedWithoutPersistingRequestContent()
    {
        var actor = UserAccount.Create($"denied-write-{Guid.NewGuid():N}@local.test", "Jugador denegado", DateTimeOffset.UtcNow);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(actor);
            await db.SaveChangesAsync();
        }

        const string route = "/api/v1/admin/academies";
        using var request = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"DENIED-{Guid.NewGuid():N}", "No debe crearse", "El cuerpo no se debe auditar", null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actor.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var verification = _factory.Services.CreateScope();
        var audit = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().AuditEvents.AsNoTracking()
            .SingleAsync(item => item.ActorUserId == actor.Id && item.Route == route && item.Method == "POST");
        Assert.Equal(StatusCodes.Status403Forbidden, audit.StatusCode);
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), audit.CorrelationId);
        Assert.DoesNotContain("cuerpo", audit.Route, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PolicyDeniedAuthenticatedRead_IsAuditedWithoutPersistingQueryContent()
    {
        var actor = UserAccount.Create($"denied-read-{Guid.NewGuid():N}@local.test", "Jugador lectura denegada", DateTimeOffset.UtcNow);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(actor);
            await db.SaveChangesAsync();
        }

        const string route = "/api/v1/admin/summary";
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{route}?private=must-not-be-audited");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actor.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var verification = _factory.Services.CreateScope();
        var audit = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().AuditEvents.AsNoTracking()
            .SingleAsync(item => item.ActorUserId == actor.Id && item.Route == route && item.Method == "GET");
        Assert.Equal(StatusCodes.Status403Forbidden, audit.StatusCode);
        Assert.DoesNotContain("private", audit.Route, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ForeignAcademyRead_IsRecordedAsAProtectedScopeDenial()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"audit-owner-{Guid.NewGuid():N}@local.test", "Propietaria auditada", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        var outsider = UserAccount.Create($"audit-outsider-{Guid.NewGuid():N}@local.test", "Propietaria ajena auditada", now);
        outsider.AddRole(SystemRole.AcademyOwner, now);
        var academy = Academy.Create($"AUDIT-{Guid.NewGuid():N}", "Academia protegida", null, owner.Id, null, null, null, null, null, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, outsider);
            db.Academies.Add(academy);
            await db.SaveChangesAsync();
        }

        var route = $"/api/v1/admin/academies/{academy.Id}";
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, outsider.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var verification = _factory.Services.CreateScope();
        var audit = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().AuditEvents.AsNoTracking()
            .SingleAsync(item => item.ActorUserId == outsider.Id && item.Route == route && item.Method == "GET");
        Assert.Equal(StatusCodes.Status404NotFound, audit.StatusCode);
    }

    [Fact]
    public async Task UnauthenticatedWrite_IsRejectedWithoutCreatingAnUnattributableAuditEvent()
    {
        const string route = "/api/v1/admin/academies";
        using var request = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"ANON-{Guid.NewGuid():N}", "No debe crearse", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var verification = _factory.Services.CreateScope();
        Assert.Empty(await verification.ServiceProvider.GetRequiredService<ChessDbContext>().AuditEvents.AsNoTracking()
            .Where(item => item.Route == route && item.Method == "POST" && item.StatusCode == StatusCodes.Status401Unauthorized).ToArrayAsync());
    }

    [Fact]
    public async Task AdministratorCanAssignAnotherUsersRolesAndTheWriteIsAudited()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"admin-role-{Guid.NewGuid():N}@local.test", "Administrador de roles", now);
        administrator.AddRole(Chess.Domain.Identity.SystemRole.Administrator, now);
        var target = UserAccount.Create($"target-role-{Guid.NewGuid():N}@local.test", "Docente asignado", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, target);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{target.Id}/roles")
        {
            Content = JsonContent.Create(new UpdateUserRolesRequest(["Teacher"]))
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Administrator, administrator.Id));
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<AdminUserDto>();
        Assert.NotNull(updated);
        Assert.Contains("Teacher", updated!.Roles);
        Assert.Contains("Player", updated.Roles);

        using var staleTokenRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/mine");
        staleTokenRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, target.Id));
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(staleTokenRequest)).StatusCode);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Method == "PUT" && item.Route == $"/api/v1/admin/users/{target.Id}/roles" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task AcademyOwner_IsIsolatedFromAnotherOwnersAcademy()
    {
        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();
        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"ISO-{Guid.NewGuid():N}", "Academia A", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA));
        var created = await _client.SendAsync(create);
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var academy = await created.Content.ReadFromJsonAsync<AcademyDto>();
        Assert.NotNull(academy);

        using var ownerRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy!.Id}");
        ownerRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(ownerRead)).StatusCode);

        using var foreignRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}");
        foreignRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignRead)).StatusCode);

        using var foreignList = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/academies");
        foreignList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB));
        var list = await _client.SendAsync(foreignList);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Empty(await list.Content.ReadFromJsonAsync<AcademyDto[]>() ?? []);
    }

    [Fact]
    public async Task AcademyAdministration_SuppressesHistoricalUnsafeWebsiteUrls()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = Guid.NewGuid();
        var academy = Academy.Create($"WEBSITE-{Guid.NewGuid():N}", "Academia sitio histórico", null, owner, null, "https://academy.example.test", null, null, null, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Academies.Add(academy);
            await db.SaveChangesAsync();
            db.Entry(academy).Property(nameof(Academy.WebsiteUrl)).CurrentValue = "javascript:alert(1)";
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.AcademyOwner, owner);
        using var detailRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}");
        detailRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var detailResponse = await _client.SendAsync(detailRequest);
        Assert.True(detailResponse.IsSuccessStatusCode, await detailResponse.Content.ReadAsStringAsync());
        Assert.Null((await detailResponse.Content.ReadFromJsonAsync<AcademyDetailDto>())!.WebsiteUrl);

        using var listRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/academies");
        listRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var listResponse = await _client.SendAsync(listRequest);
        Assert.True(listResponse.IsSuccessStatusCode, await listResponse.Content.ReadAsStringAsync());
        Assert.Null(Assert.Single((await listResponse.Content.ReadFromJsonAsync<AcademyDto[]>()) ?? [], item => item.Id == academy.Id).WebsiteUrl);
    }

    [Fact]
    public async Task AcademyAdministration_ListAndDetailProjectTheReadOnlyAcademyOwner()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"academy-owner-{Guid.NewGuid():N}@local.test", "Propietario de academia", now, "owner-academy");
        var academy = Academy.Create($"OWNER-{Guid.NewGuid():N}", "Academia con propietario", null, owner.Id, null, null, null, null, null, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner);
            db.Academies.Add(academy);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
        var response = await _client.SendAsync(request);

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var detail = await response.Content.ReadFromJsonAsync<AcademyDetailDto>();
        Assert.NotNull(detail);
        Assert.NotNull(detail!.Owner);
        Assert.Equal(owner.Id, detail.Owner!.Id);
        Assert.Equal("Propietario de academia", detail.Owner.DisplayName);
        Assert.Equal("owner-academy", detail.Owner.UserName);

        using var listRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/academies");
        listRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
        var listResponse = await _client.SendAsync(listRequest);
        Assert.True(listResponse.IsSuccessStatusCode, await listResponse.Content.ReadAsStringAsync());
        var listed = Assert.Single((await listResponse.Content.ReadFromJsonAsync<AcademyDto[]>()) ?? [], item => item.Id == academy.Id);
        Assert.NotNull(listed.Owner);
        Assert.Equal(owner.Id, listed.Owner!.Id);
        Assert.Equal("Propietario de academia", listed.Owner.DisplayName);
        Assert.Equal("owner-academy", listed.Owner.UserName);
    }

    [Fact]
    public async Task AcademyProfileUpdate_RejectsAStaleVersionWithoutLosingTheFirstUpdate()
    {
        var owner = Guid.NewGuid();
        var token = CreateToken(SystemRole.AcademyOwner, owner);
        using (var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"VERSION-{Guid.NewGuid():N}", "Academia inicial", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        })
        {
            create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(create);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var academy = await response.Content.ReadFromJsonAsync<AcademyDto>();
            Assert.NotNull(academy);

            async Task<AcademyDetailDto> ReadAsync()
            {
                using var read = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy!.Id}");
                read.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var readResponse = await _client.SendAsync(read);
                Assert.True(readResponse.IsSuccessStatusCode, await readResponse.Content.ReadAsStringAsync());
                return (await readResponse.Content.ReadFromJsonAsync<AcademyDetailDto>())!;
            }

            var firstRead = await ReadAsync();
            var staleRead = await ReadAsync();
            Assert.True(firstRead.Revision > 0);
            Assert.Equal(firstRead.Revision, staleRead.Revision);
            UpdateAcademyRequest RequestFor(string name, long revision) => new(name, null, null, null, null, null, null, null, null, null, null, null, null, null, null, revision);

            using (var firstUpdate = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}") { Content = JsonContent.Create(RequestFor("Academia actualizada", firstRead.Revision)) })
            {
                firstUpdate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var firstResponse = await _client.SendAsync(firstUpdate);
                Assert.True(firstResponse.IsSuccessStatusCode, await firstResponse.Content.ReadAsStringAsync());
                var saved = await firstResponse.Content.ReadFromJsonAsync<AcademyDetailDto>();
                Assert.NotNull(saved); Assert.Equal("Academia actualizada", saved!.Name); Assert.True(saved.Revision > firstRead.Revision);
            }

            using (var staleUpdate = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}") { Content = JsonContent.Create(RequestFor("Actualización perdida", staleRead.Revision)) })
            {
                staleUpdate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var staleResponse = await _client.SendAsync(staleUpdate);
                Assert.Equal(HttpStatusCode.Conflict, staleResponse.StatusCode);
                Assert.Contains("academy.concurrent_update", await staleResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);
            }

            var final = await ReadAsync();
            Assert.Equal("Academia actualizada", final.Name);
            using var auditScope = _factory.Services.CreateScope();
            var audit = await auditScope.ServiceProvider.GetRequiredService<ChessDbContext>().AuditEvents.AsNoTracking().Where(item => item.ActorUserId == owner && item.Route == $"/api/v1/admin/academies/{academy.Id}").ToArrayAsync();
            Assert.Contains(audit, item => item.Method == "PUT" && item.StatusCode == StatusCodes.Status200OK);
            Assert.Contains(audit, item => item.Method == "PUT" && item.StatusCode == StatusCodes.Status409Conflict);
        }
    }

    [Fact]
    public async Task AcademyPublication_IsRevisionProtectedAndKeepsTheProfileAvailableToItsOwner()
    {
        var owner = Guid.NewGuid();
        var token = CreateToken(SystemRole.AcademyOwner, owner);
        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"PUBLICATION-{Guid.NewGuid():N}", "Academia publicable", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var academy = await (await _client.SendAsync(create)).Content.ReadFromJsonAsync<AcademyDto>();
        Assert.NotNull(academy);

        using var read = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy!.Id}");
        read.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var detail = await (await _client.SendAsync(read)).Content.ReadFromJsonAsync<AcademyDetailDto>();
        Assert.NotNull(detail); Assert.True(detail!.IsActive);

        using var withdraw = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/publication") { Content = JsonContent.Create(new UpdateAcademyPublicationRequest(false, detail.Revision)) };
        withdraw.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var withdrawnResponse = await _client.SendAsync(withdraw);
        Assert.Equal(HttpStatusCode.OK, withdrawnResponse.StatusCode);
        var withdrawn = await withdrawnResponse.Content.ReadFromJsonAsync<AcademyDetailDto>();
        Assert.NotNull(withdrawn); Assert.False(withdrawn!.IsActive); Assert.True(withdrawn.Revision > detail.Revision);

        using var stale = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/publication") { Content = JsonContent.Create(new UpdateAcademyPublicationRequest(true, detail.Revision)) };
        stale.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(stale)).StatusCode);

        using var ownerList = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/academies");
        ownerList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var ownerListResponse = await _client.SendAsync(ownerList);
        Assert.Contains(await ownerListResponse.Content.ReadFromJsonAsync<AcademyDto[]>() ?? [], item => item.Id == academy.Id && !item.IsActive);
    }

    [Fact]
    public async Task AcademyMediaUpload_PreservesTheExistingLogoWhenOnlyTheBannerIsReplaced()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"academy-media-owner-{Guid.NewGuid():N}@local.test", "Propietario de medios", now);
        var academy = Academy.Create($"MEDIA-{Guid.NewGuid():N}", "Academia de medios", null, owner.Id, null, null, null, null, null, now);
        academy.SetMedia($"/uploads/academies/{academy.Id:N}/logo.jpg", $"/uploads/academies/{academy.Id:N}/banner.jpg", now);
        string? mediaDirectory = null;
        try
        {
            using (var setup = _factory.Services.CreateScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.Users.Add(owner);
                db.Academies.Add(academy);
                await db.SaveChangesAsync();
                var environment = setup.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
                mediaDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "academy-media", academy.Id.ToString("N"));
            }

            using var form = new MultipartFormDataContent();
            var banner = new ByteArrayContent([137, 80, 78, 71, 13, 10, 26, 10]);
            banner.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            form.Add(banner, "banner", "banner.png");
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/media") { Content = form };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, owner.Id));

            var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var updated = await response.Content.ReadFromJsonAsync<AcademyDetailDto>();
            Assert.NotNull(updated);
            Assert.Equal($"/uploads/academies/{academy.Id:N}/logo.jpg", updated!.LogoPath);
            Assert.NotNull(updated.BannerPath);
            Assert.StartsWith($"/uploads/academies/{academy.Id:N}/banner-", updated.BannerPath);
            Assert.EndsWith(".png", updated.BannerPath, StringComparison.Ordinal);
            using var verification = _factory.Services.CreateScope();
            var persisted = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().Academies.SingleAsync(item => item.Id == academy.Id);
            Assert.Equal(updated.LogoPath, persisted.LogoPath);
            Assert.Equal(updated.BannerPath, persisted.BannerPath);
            Assert.False(System.IO.File.Exists(Path.Combine(mediaDirectory!, "banner.jpg")));
            Assert.True(System.IO.File.Exists(Path.Combine(mediaDirectory!, Path.GetFileName(updated.BannerPath!))));
        }
        finally
        {
            if (mediaDirectory is not null && Directory.Exists(mediaDirectory)) Directory.Delete(mediaDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task AcademyMediaDelete_RemovesOnlyTheSelectedManagedFileForItsOwner()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"academy-media-delete-{Guid.NewGuid():N}@local.test", "Propietario de eliminación", now);
        var academy = Academy.Create($"MEDIA-DELETE-{Guid.NewGuid():N}", "Academia de eliminación", null, owner.Id, null, null, null, null, null, now);
        academy.SetMedia($"/uploads/academies/{academy.Id:N}/logo.jpg", $"/uploads/academies/{academy.Id:N}/banner.jpg", now);
        string? mediaDirectory = null;
        try
        {
            using (var setup = _factory.Services.CreateScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.Users.Add(owner); db.Academies.Add(academy); await db.SaveChangesAsync();
                var environment = setup.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
                mediaDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "academy-media", academy.Id.ToString("N"));
                Directory.CreateDirectory(mediaDirectory);
                await System.IO.File.WriteAllBytesAsync(Path.Combine(mediaDirectory, "logo.jpg"), [255, 216, 255, 224]);
                await System.IO.File.WriteAllBytesAsync(Path.Combine(mediaDirectory, "banner.jpg"), [255, 216, 255, 224]);
            }

            using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/academies/{academy.Id}/media/logo");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, owner.Id));
            var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var updated = await response.Content.ReadFromJsonAsync<AcademyDetailDto>();
            Assert.NotNull(updated); Assert.Null(updated!.LogoPath); Assert.Equal($"/uploads/academies/{academy.Id:N}/banner.jpg", updated.BannerPath);
            Assert.False(System.IO.File.Exists(Path.Combine(mediaDirectory!, "logo.jpg")));
            Assert.True(System.IO.File.Exists(Path.Combine(mediaDirectory!, "banner.jpg")));
        }
        finally
        {
            if (mediaDirectory is not null && Directory.Exists(mediaDirectory)) Directory.Delete(mediaDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task AcademyMediaUpload_SucceedsWhenObsoleteBannerCleanupIsTemporarilyUnavailable()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"academy-media-cleanup-{Guid.NewGuid():N}@local.test", "Propietario de media resiliente", now);
        var academy = Academy.Create($"MEDIA-CLEANUP-{Guid.NewGuid():N}", "Academia media resiliente", null, owner.Id, null, null, null, null, null, now);
        academy.SetMedia(null, $"/uploads/academies/{academy.Id:N}/banner.jpg", now);
        string? mediaDirectory = null;
        try
        {
            using (var setup = _factory.Services.CreateScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.Users.Add(owner);
                db.Academies.Add(academy);
                await db.SaveChangesAsync();
                var environment = setup.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
                mediaDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "academy-media", academy.Id.ToString("N"));
                Directory.CreateDirectory(mediaDirectory);
                await System.IO.File.WriteAllBytesAsync(Path.Combine(mediaDirectory, "banner.jpg"), [137, 80, 78, 71, 13, 10, 26, 10]);
            }

            var obsoleteBanner = Path.Combine(mediaDirectory!, "banner.jpg");
            await using (new FileStream(obsoleteBanner, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                using var form = new MultipartFormDataContent();
                var banner = new ByteArrayContent([255, 216, 255, 224]);
                banner.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                form.Add(banner, "banner", "banner.jpg");
                using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/media") { Content = form };
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, owner.Id));

                var response = await _client.SendAsync(request);

                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var updated = await response.Content.ReadFromJsonAsync<AcademyDetailDto>();
                Assert.NotNull(updated?.BannerPath);
                Assert.NotEqual($"/uploads/academies/{academy.Id:N}/banner.jpg", updated!.BannerPath);
                Assert.True(System.IO.File.Exists(Path.Combine(mediaDirectory!, Path.GetFileName(updated.BannerPath!))));
                using var verification = _factory.Services.CreateScope();
                var persisted = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().Academies.SingleAsync(item => item.Id == academy.Id);
                Assert.Equal(updated.BannerPath, persisted.BannerPath);
            }
        }
        finally
        {
            if (mediaDirectory is not null && Directory.Exists(mediaDirectory)) Directory.Delete(mediaDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task AcademyMediaUpload_RejectsAForeignOwnerWithoutWritingFilesOrChangingPaths()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"academy-media-owner-{Guid.NewGuid():N}@local.test", "Propietario de medios", now);
        var foreignOwner = UserAccount.Create($"academy-media-foreign-{Guid.NewGuid():N}@local.test", "Propietario ajeno", now);
        var academy = Academy.Create($"MEDIA-ISO-{Guid.NewGuid():N}", "Academia de medios aislada", null, owner.Id, null, null, null, null, null, now);
        academy.SetMedia($"/uploads/academies/{academy.Id:N}/logo.jpg", $"/uploads/academies/{academy.Id:N}/banner.jpg", now);
        string? mediaDirectory = null;
        try
        {
            using (var setup = _factory.Services.CreateScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.Users.AddRange(owner, foreignOwner);
                db.Academies.Add(academy);
                await db.SaveChangesAsync();
                var environment = setup.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
                mediaDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "academy-media", academy.Id.ToString("N"));
            }

            using var form = new MultipartFormDataContent();
            var logo = new ByteArrayContent([137, 80, 78, 71, 13, 10, 26, 10]);
            logo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            form.Add(logo, "logo", "logo.png");
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/media") { Content = form };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, foreignOwner.Id));

            var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.False(Directory.Exists(mediaDirectory));
            using var verification = _factory.Services.CreateScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var persisted = await verificationDb.Academies.SingleAsync(item => item.Id == academy.Id);
            Assert.Equal($"/uploads/academies/{academy.Id:N}/logo.jpg", persisted.LogoPath);
            Assert.Equal($"/uploads/academies/{academy.Id:N}/banner.jpg", persisted.BannerPath);
            Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == foreignOwner.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == $"/api/v1/admin/academies/{academy.Id}/media" && item.StatusCode == StatusCodes.Status404NotFound);
        }
        finally
        {
            if (mediaDirectory is not null && Directory.Exists(mediaDirectory)) Directory.Delete(mediaDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task AcademyMediaUpload_RejectsAnInvalidSecondFileBeforeWritingTheFirst()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"academy-media-validation-{Guid.NewGuid():N}@local.test", "Propietario de validación", now);
        var academy = Academy.Create($"MEDIA-VALID-{Guid.NewGuid():N}", "Academia de validación", null, owner.Id, null, null, null, null, null, now);
        academy.SetMedia($"/uploads/academies/{academy.Id:N}/logo.jpg", $"/uploads/academies/{academy.Id:N}/banner.jpg", now);
        string? mediaDirectory = null;
        try
        {
            using (var setup = _factory.Services.CreateScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.Users.Add(owner);
                db.Academies.Add(academy);
                await db.SaveChangesAsync();
                var environment = setup.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
                mediaDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "academy-media", academy.Id.ToString("N"));
            }

            using var form = new MultipartFormDataContent();
            var logo = new ByteArrayContent([137, 80, 78, 71, 13, 10, 26, 10]);
            logo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            form.Add(logo, "logo", "logo.png");
            var invalidBanner = new ByteArrayContent("not-an-image"u8.ToArray());
            invalidBanner.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            form.Add(invalidBanner, "banner", "banner.png");
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/media") { Content = form };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, owner.Id));

            var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.False(Directory.Exists(mediaDirectory));
            using var verification = _factory.Services.CreateScope();
            var persisted = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().Academies.SingleAsync(item => item.Id == academy.Id);
            Assert.Equal($"/uploads/academies/{academy.Id:N}/logo.jpg", persisted.LogoPath);
            Assert.Equal($"/uploads/academies/{academy.Id:N}/banner.jpg", persisted.BannerPath);
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == owner.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == $"/api/v1/admin/academies/{academy.Id}/media" && item.StatusCode == StatusCodes.Status400BadRequest);
        }
        finally
        {
            if (mediaDirectory is not null && Directory.Exists(mediaDirectory)) Directory.Delete(mediaDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task Administrator_CanOperateAcademiesOwnedByAnotherUserWithoutWeakeningOwnerIsolation()
    {
        var owner = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"academy-admin-{Guid.NewGuid():N}@local.test", "Administradora global", now);
        administrator.AddRole(SystemRole.Administrator, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            await db.SaveChangesAsync();
        }

        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"ADMIN-SCOPE-{Guid.NewGuid():N}", "Academia administrada", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner));
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = await academyResponse.Content.ReadFromJsonAsync<AcademyDto>();
        Assert.NotNull(academy);

        var administratorToken = CreateToken(SystemRole.Administrator, administrator.Id);
        using var list = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/academies");
        list.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
        var listResponse = await _client.SendAsync(list);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Contains(await listResponse.Content.ReadFromJsonAsync<AcademyDto[]>() ?? [], item => item.Id == academy!.Id);

        using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy!.Id}/courses")
        {
            Content = JsonContent.Create(new CreateCourseRequest("ADMIN-GLOBAL", "Curso administrado", "Creado por la administradora global."))
        };
        createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
        var courseResponse = await _client.SendAsync(createCourse);
        Assert.Equal(HttpStatusCode.OK, courseResponse.StatusCode);
        Assert.Equal(academy.Id, (await courseResponse.Content.ReadFromJsonAsync<CourseDto>())!.AcademyId);
    }

    [Fact]
    public async Task AcademyOwner_CannotReadOrCreateCoursesInAnotherOwnersAcademy()
    {
        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();
        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"COURSE-ISO-{Guid.NewGuid():N}", "Academia de cursos", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA));
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = await academyResponse.Content.ReadFromJsonAsync<AcademyDto>();
        Assert.NotNull(academy);

        using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy!.Id}/courses")
        {
            Content = JsonContent.Create(new CreateCourseRequest("CURSO-ISO", "Curso protegido", "Solo el propietario puede administrarlo."))
        };
        createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA));
        var courseResponse = await _client.SendAsync(createCourse);
        Assert.True(courseResponse.IsSuccessStatusCode, await courseResponse.Content.ReadAsStringAsync());
        var course = await courseResponse.Content.ReadFromJsonAsync<CourseDto>();
        Assert.NotNull(course);

        using var foreignList = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/courses");
        foreignList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignList)).StatusCode);

        using var foreignContent = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/courses/{course!.Id}/content");
        foreignContent.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignContent)).StatusCode);

        using var foreignCreate = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses")
        {
            Content = JsonContent.Create(new CreateCourseRequest("INTRUSO-ISO", "Curso intruso", null))
        };
        foreignCreate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignCreate)).StatusCode);
    }

    [Fact]
    public async Task AcademyOwner_CanPublishOrWithdrawOwnCourse_WithoutGrantingForeignAccess()
    {
        var owner = Guid.NewGuid();
        var foreignOwner = Guid.NewGuid();
        var ownerToken = CreateToken(SystemRole.AcademyOwner, owner);
        using var academyRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies") { Content = JsonContent.Create(new CreateAcademyRequest($"COURSE-PUBLICATION-{Guid.NewGuid():N}", "Academia de publicación de curso", null, null, null, null, null, null, null, null, null, null, null, null, null, null)) };
        academyRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var academy = await (await _client.SendAsync(academyRequest)).Content.ReadFromJsonAsync<AcademyDto>();
        Assert.NotNull(academy);

        using var courseRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy!.Id}/courses") { Content = JsonContent.Create(new CreateCourseRequest("PUBLICABLE", "Curso publicable", "Curso de prueba")) };
        courseRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var course = await (await _client.SendAsync(courseRequest)).Content.ReadFromJsonAsync<CourseDto>();
        Assert.NotNull(course); Assert.True(course!.IsActive);

        using var withdraw = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/publication") { Content = JsonContent.Create(new UpdateCoursePublicationRequest(false)) };
        withdraw.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var withdrawn = await (await _client.SendAsync(withdraw)).Content.ReadFromJsonAsync<CourseDto>();
        Assert.NotNull(withdrawn); Assert.False(withdrawn!.IsActive);

        using var ownerList = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/courses");
        ownerList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        Assert.Contains(await (await _client.SendAsync(ownerList)).Content.ReadFromJsonAsync<CourseDto[]>() ?? [], item => item.Id == course.Id && !item.IsActive);

        using var foreignAttempt = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/publication") { Content = JsonContent.Create(new UpdateCoursePublicationRequest(true)) };
        foreignAttempt.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, foreignOwner));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignAttempt)).StatusCode);
    }

    [Fact]
    public async Task AcademyOwner_ClosesAndCancelsOffering_WhichBlocksNewEnrollmentAndClassroomScheduling()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"offering-status-owner-{Guid.NewGuid():N}@local.test", "Propietario de oferta", now);
        var academy = Academy.Create($"OFFER-STATUS-{Guid.NewGuid():N}", "Academia de oferta", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, "OFFER-STATUS", "Curso de oferta", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta operativa", null, now.AddDays(1), now.AddDays(30), 0m, 2, 5, "Sábados");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }
        var token = CreateToken(SystemRole.AcademyOwner, owner.Id);
        using var close = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/status") { Content = JsonContent.Create(new UpdateCourseOfferingStatusRequest("Closed")) };
        close.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var closed = await (await _client.SendAsync(close)).Content.ReadFromJsonAsync<CourseOfferingDto>();
        Assert.NotNull(closed); Assert.Equal("Closed", closed!.Status); Assert.False(closed.IsPublic);

        using var enrollment = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/enrollments") { Content = JsonContent.Create(new CreateEnrollmentRequest(Guid.NewGuid())) };
        enrollment.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(enrollment)).StatusCode);
        using var session = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions") { Content = JsonContent.Create(new CreateClassroomSessionRequest(now.AddDays(2), now.AddDays(2).AddHours(1))) };
        session.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(session)).StatusCode);

        using var cancel = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/status") { Content = JsonContent.Create(new UpdateCourseOfferingStatusRequest("Cancelled")) };
        cancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var cancelled = await (await _client.SendAsync(cancel)).Content.ReadFromJsonAsync<CourseOfferingDto>();
        Assert.NotNull(cancelled); Assert.Equal("Cancelled", cancelled!.Status); Assert.False(cancelled.IsPublic);
    }

    [Fact]
    public async Task AcademyOwner_ManagesEnrollmentLifecycle_AndReleasedSeatsCanBeReused()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"enrollment-owner-{Guid.NewGuid():N}@local.test", "Responsable de matrículas", now);
        var firstStudent = UserAccount.Create($"enrollment-first-{Guid.NewGuid():N}@local.test", "Alumno inicial", now);
        var replacementStudent = UserAccount.Create($"enrollment-replacement-{Guid.NewGuid():N}@local.test", "Alumno de reemplazo", now);
        var academy = Academy.Create($"ENROLL-{Guid.NewGuid():N}", "Academia de matrículas", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, "ENROLL-COURSE", "Curso de matrículas", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Grupo con cupo", null, now.AddDays(1), now.AddDays(30), 0m, 2, 1, null);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, firstStudent, replacementStudent); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }
        var token = CreateToken(SystemRole.AcademyOwner, owner.Id);
        async Task<EnrollmentDto> CreateAsync(Guid studentId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/enrollments") { Content = JsonContent.Create(new CreateEnrollmentRequest(studentId)) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<EnrollmentDto>())!;
        }
        async Task<EnrollmentDto> TransitionAsync(Guid enrollmentId, string status)
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/enrollments/{enrollmentId}/status") { Content = JsonContent.Create(new UpdateEnrollmentStatusRequest(status)) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<EnrollmentDto>())!;
        }

        var enrollment = await CreateAsync(firstStudent.Id);
        Assert.Equal("Suspended", (await TransitionAsync(enrollment.Id, "Suspended")).Status);
        Assert.Equal("Active", (await TransitionAsync(enrollment.Id, "Active")).Status);
        Assert.Equal("Completed", (await TransitionAsync(enrollment.Id, "Completed")).Status);
        var replacement = await CreateAsync(replacementStudent.Id);
        Assert.Equal("Active", replacement.Status);
    }

    [Fact]
    public async Task AcademyOwner_AssignsAcademyScopedTeacher_AndTeacherRole()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"academy-owner-{suffix}@local.test", $"Propietario {suffix}", now);
        var ownerId = owner.Id;
        owner.AddRole(SystemRole.AcademyOwner, now);
        var generalUser = UserAccount.Create($"academy-teacher-{suffix}@local.test", $"Docente local {suffix}", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, generalUser);
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.AcademyOwner, ownerId);
        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies") { Content = JsonContent.Create(new CreateAcademyRequest(null, "Academia con docentes propios", null, null, null, null, null, null, null, null, null, null, null, null, null, null)) };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = (await academyResponse.Content.ReadFromJsonAsync<AcademyDto>())!;

        using var search = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/teacher-candidates?search={suffix}");
        search.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var searchResponse = await _client.SendAsync(search);
        Assert.True(searchResponse.IsSuccessStatusCode, await searchResponse.Content.ReadAsStringAsync());
        Assert.Contains((await searchResponse.Content.ReadFromJsonAsync<AcademyTeacherCandidateDto[]>())!, item => item.Id == generalUser.Id);

        using var add = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/teachers") { Content = JsonContent.Create(new AddAcademyTeacherRequest(generalUser.Id)) };
        add.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var addResponse = await _client.SendAsync(add);
        Assert.True(addResponse.IsSuccessStatusCode, await addResponse.Content.ReadAsStringAsync());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.True(await db.UserRoles.AnyAsync(role => role.UserId == generalUser.Id && role.Role == SystemRole.Teacher));
        }

        using var list = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/teachers");
        list.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var listResponse = await _client.SendAsync(list);
        var teachers = (await listResponse.Content.ReadFromJsonAsync<AcademyTeacherDto[]>())!;
        Assert.Contains(teachers, item => item.Id == generalUser.Id && !item.IsOwner);
        Assert.Contains(teachers, item => item.Id == ownerId && item.IsOwner);

        using var remove = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/academies/{academy.Id}/teachers/{generalUser.Id}");
        remove.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(remove)).StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            // El rol representa la capacidad docente de la cuenta. Retirar el
            // alcance de una academia no debe revocar una capacidad que puede
            // estar siendo usada por otra academia o asignada por administración.
            Assert.True(await db.UserRoles.AnyAsync(role => role.UserId == generalUser.Id && role.Role == SystemRole.Teacher));
            Assert.False((await db.AcademyMemberships.SingleAsync(item => item.AcademyId == academy.Id && item.UserId == generalUser.Id)).IsTeacher);
        }
    }

    [Fact]
    public async Task LegacyAcademyScopedTeacher_CanOperateOwnSession_WithoutGlobalTeacherRole()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"legacy-owner-{Guid.NewGuid():N}@local.test", "Propietario histórico", now);
        var teacher = UserAccount.Create($"legacy-teacher-{Guid.NewGuid():N}@local.test", "Docente histórico", now);
        teacher.AddRole(SystemRole.Player, now);
        var academy = Academy.Create($"LEGACY-TEACH-{Guid.NewGuid():N}", "Academia histórica", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"LEGACY-C-{Guid.NewGuid():N}", "Curso histórico", null, now);
        var membership = AcademyMembership.Join(academy.Id, teacher.Id, now);
        membership.AssignTeacher(now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Grupo histórico", null, now.AddDays(-1), now.AddDays(7), 0m, 1, 10, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, teacher);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.AcademyMemberships.Add(membership);
            db.CourseOfferings.Add(offering);
            db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
            Assert.False(await db.UserRoles.AnyAsync(role => role.UserId == teacher.Id && role.Role == SystemRole.Teacher));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/board");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, teacher.Id));
        using var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AcademyOwner_CanEditCourseAndUnstartedOffering_ButTermsLockAfterEnrollment()
    {
        var ownerId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"offering-teacher-{Guid.NewGuid():N}@local.test", "Docente de oferta", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"offering-student-{Guid.NewGuid():N}@local.test", "Alumno de oferta", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(teacher, student);
            await db.SaveChangesAsync();
        }

        var ownerToken = CreateToken(SystemRole.AcademyOwner, ownerId);
        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies") { Content = JsonContent.Create(new CreateAcademyRequest($"EDIT-{Guid.NewGuid():N}", "Academia editable", null, null, null, null, null, null, null, null, null, null, null, null, null, null)) };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = await academyResponse.Content.ReadFromJsonAsync<AcademyDto>();
        Assert.NotNull(academy);

        using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy!.Id}/courses") { Content = JsonContent.Create(new CreateCourseRequest("EDIT-ONE", "Curso inicial", "Primera descripción")) };
        createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var courseResponse = await _client.SendAsync(createCourse);
        Assert.True(courseResponse.IsSuccessStatusCode, await courseResponse.Content.ReadAsStringAsync());
        var course = await courseResponse.Content.ReadFromJsonAsync<CourseDto>();
        Assert.NotNull(course);
        Assert.Equal("000001", course!.Code);

        using var invalidCodeUpdate = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}") { Content = JsonContent.Create(new UpdateCourseRequest("EDIT-TWO", "Curso alterado", "Descripción alterada")) };
        invalidCodeUpdate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(invalidCodeUpdate)).StatusCode);

        using var updateCourse = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}") { Content = JsonContent.Create(new UpdateCourseRequest(course.Code, "Curso actualizado", "Descripción actualizada")) };
        updateCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var courseUpdateResponse = await _client.SendAsync(updateCourse);
        Assert.Equal(HttpStatusCode.OK, courseUpdateResponse.StatusCode);
        var updatedCourse = await courseUpdateResponse.Content.ReadFromJsonAsync<CourseDto>();
        Assert.Equal(course.Code, updatedCourse!.Code);
        Assert.Equal("Curso actualizado", updatedCourse.Name);

        var startsAt = now.AddDays(2);
        using var createOffering = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/offerings") { Content = JsonContent.Create(new CreateCourseOfferingRequest(teacher.Id, "Oferta inicial", "Primera oferta", startsAt, startsAt.AddDays(30), 25m, 4, 10, "Sábados", "Subscription", 1, "Months")) };
        createOffering.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var offeringResponse = await _client.SendAsync(createOffering);
        Assert.True(offeringResponse.IsSuccessStatusCode, await offeringResponse.Content.ReadAsStringAsync());
        var offering = await offeringResponse.Content.ReadFromJsonAsync<CourseOfferingDto>();
        Assert.NotNull(offering);
        Assert.Equal("Subscription", offering.PaymentMode);
        Assert.Equal(1, offering.PaymentFrequency);
        Assert.Equal("Months", offering.PaymentFrequencyUnit);

        using var updateOffering = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering!.Id}") { Content = JsonContent.Create(new UpdateCourseOfferingRequest(teacher.Id, "Oferta actualizada", "Descripción actualizada", startsAt.AddDays(1), startsAt.AddDays(31), 30m, 5, 12, "Domingos", "Subscription", 2, "Months")) };
        updateOffering.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var offeringUpdateResponse = await _client.SendAsync(updateOffering);
        Assert.Equal(HttpStatusCode.OK, offeringUpdateResponse.StatusCode);
        var updatedOffering = await offeringUpdateResponse.Content.ReadFromJsonAsync<CourseOfferingDto>();
        Assert.Equal("Oferta actualizada", updatedOffering!.Name);
        Assert.Equal("Domingos", updatedOffering.Schedule);
        Assert.Equal(5, updatedOffering.SessionCount);
        Assert.Equal("Subscription", updatedOffering.PaymentMode);
        Assert.Equal(2, updatedOffering.PaymentFrequency);

        using var createEnrollment = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/enrollments") { Content = JsonContent.Create(new CreateEnrollmentRequest(student.Id)) };
        createEnrollment.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(createEnrollment)).StatusCode);
        using (var verificationScope = _factory.Services.CreateScope())
        {
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var subscription = await verificationDb.EnrollmentSubscriptions.SingleAsync(item => item.AcademyId == academy.Id && item.StudentUserId == student.Id);
            Assert.Equal(SubscriptionStatus.PendingProvider, subscription.Status);
            Assert.Equal(2, subscription.Frequency);
            Assert.Equal(PaymentFrequencyUnit.Months, subscription.FrequencyUnit);
        }

        using var lockedUpdate = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}") { Content = JsonContent.Create(new UpdateCourseOfferingRequest(teacher.Id, "No debe guardarse", null, startsAt, startsAt.AddDays(20), 1m, 2, 4, null)) };
        lockedUpdate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(lockedUpdate)).StatusCode);
    }

    [Fact]
    public async Task ClassroomRecording_StoresSequentialWebMFragmentsIdempotentlyAndRestrictsOperators()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"recording-owner-{Guid.NewGuid():N}@local.test", "Propietario de captura", now);
        var teacher = UserAccount.Create($"recording-teacher-{Guid.NewGuid():N}@local.test", "Docente de captura", now);
        var outsider = UserAccount.Create($"recording-outsider-{Guid.NewGuid():N}@local.test", "Ajeno a captura", now);
        var foreignOwner = UserAccount.Create($"recording-foreign-owner-{Guid.NewGuid():N}@local.test", "Propietario ajeno de captura", now);
        var foreignTeacher = UserAccount.Create($"recording-foreign-teacher-{Guid.NewGuid():N}@local.test", "Docente ajeno de captura", now);
        teacher.AddRole(SystemRole.Teacher, now);
        foreignTeacher.AddRole(SystemRole.Teacher, now);
        var academy = Academy.Create($"REC-{Guid.NewGuid():N}", "Academia de captura", null, owner.Id, null, null, null, null, null, now);
        var foreignAcademy = Academy.Create($"REC-FOREIGN-{Guid.NewGuid():N}", "Academia ajena de captura", null, foreignOwner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, "REC-COURSE", "Curso de captura", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta de captura", null, now.AddDays(-1), now.AddDays(5), 0m, 2, 10, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddMinutes(-10), now.AddHours(1), "meet.jit.si");
        session.Open();
        var expiredPayload = new byte[] { 0x1A, 0x45, 0xDF, 0xA3 };
        var expiredRecording = ClassroomRecording.Start(session.Id, teacher.Id, now.AddDays(-31), now.AddMinutes(-1));
        expiredRecording.Append(0, expiredPayload.Length);
        expiredRecording.Complete(new string('A', 64), now.AddDays(-30));
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, teacher, outsider, foreignOwner, foreignTeacher);
            db.Academies.AddRange(academy, foreignAcademy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session);
            db.ClassroomRecordings.Add(expiredRecording);
            db.ClassroomRecordingChunks.Add(ClassroomRecordingChunk.Create(expiredRecording.Id, 0, expiredPayload, Convert.ToHexString(SHA256.HashData(expiredPayload)), now.AddDays(-31)));
            await db.SaveChangesAsync();
        }

        var teacherToken = CreateToken(SystemRole.Teacher, teacher.Id);
        using (var expiredDownload = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/classrooms/{session.Id}/recordings/{expiredRecording.Id}/download"))
        {
            expiredDownload.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(expiredDownload)).StatusCode);
        }
        var recordingId = Guid.Empty;
        async Task<HttpResponseMessage> SendFragmentAsync(int sequence, byte[] bytes)
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/fragments/{sequence}") { Content = new ByteArrayContent(bytes) };
            request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("video/webm");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
            return await _client.SendAsync(request);
        }

        using var start = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings");
        start.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
        var startResponse = await _client.SendAsync(start);
        Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);
        var recording = await startResponse.Content.ReadFromJsonAsync<ClassroomRecordingDto>();
        Assert.NotNull(recording);
        recordingId = recording!.Id;
        Assert.Equal(TimeSpan.FromDays(30), recording.ExpiresAtUtc - recording.StartedAtUtc);

        var first = new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 0x11 };
        using (var firstResponse = await SendFragmentAsync(0, first)) Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        using (var replayResponse = await SendFragmentAsync(0, first)) Assert.Equal(HttpStatusCode.OK, replayResponse.StatusCode);
        using (var outOfOrder = await SendFragmentAsync(2, new byte[] { 0x22 })) Assert.Equal(HttpStatusCode.Conflict, outOfOrder.StatusCode);
        var second = new byte[] { 0x22, 0x33, 0x44 };
        using (var secondResponse = await SendFragmentAsync(1, second)) Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        using var complete = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/complete");
        complete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
        var completedResponse = await _client.SendAsync(complete);
        Assert.Equal(HttpStatusCode.OK, completedResponse.StatusCode);
        var completed = await completedResponse.Content.ReadFromJsonAsync<ClassroomRecordingDto>();
        Assert.Equal("Completed", completed!.Status);
        Assert.Equal(2, completed.FragmentCount);
        Assert.Equal(first.Length + second.Length, completed.TotalBytes);
        Assert.NotNull(completed.ManifestChecksum);

        using (var closeClassroom = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/close"))
        {
            closeClassroom.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(closeClassroom)).StatusCode);
        }
        using (var startAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings"))
        {
            startAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(startAfterClose)).StatusCode);
        }

        using var download = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/download");
        download.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
        var downloadResponse = await _client.SendAsync(download);
        Assert.Equal(HttpStatusCode.OK, downloadResponse.StatusCode);
        Assert.Equal(first.Concat(second).ToArray(), await downloadResponse.Content.ReadAsByteArrayAsync());
        Assert.EndsWith(".webm", downloadResponse.Content.Headers.ContentDisposition?.FileNameStar ?? downloadResponse.Content.Headers.ContentDisposition?.FileName?.Trim('"'), StringComparison.OrdinalIgnoreCase);

        using (var ownerDownload = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/download"))
        {
            ownerDownload.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
            using var ownerDownloadResponse = await _client.SendAsync(ownerDownload);
            Assert.Equal(HttpStatusCode.OK, ownerDownloadResponse.StatusCode);
            Assert.Equal(first.Concat(second).ToArray(), await ownerDownloadResponse.Content.ReadAsByteArrayAsync());
        }

        using (var postCompletionCorruption = _factory.Services.CreateScope())
        {
            var corruptionDb = postCompletionCorruption.ServiceProvider.GetRequiredService<ChessDbContext>();
            corruptionDb.ClassroomRecordingChunks.Remove(await corruptionDb.ClassroomRecordingChunks.SingleAsync(item => item.ClassroomRecordingId == recordingId && item.Sequence == 1));
            await corruptionDb.SaveChangesAsync();
        }
        using (var corruptDownload = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/download"))
        {
            corruptDownload.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(corruptDownload)).StatusCode);
        }

        using (var appendAfterComplete = await SendFragmentAsync(2, new byte[] { 0x55 })) Assert.Equal(HttpStatusCode.Conflict, appendAfterComplete.StatusCode);
        using var foreignList = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/classrooms/{session.Id}/recordings");
        foreignList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignList)).StatusCode);

        async Task AssertForeignOperatorDeniedAsync(string token)
        {
            var requests = new HttpRequestMessage[]
            {
                new(HttpMethod.Get, $"/api/v1/classrooms/{session.Id}/recordings"),
                new(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings"),
                new(HttpMethod.Put, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/fragments/2") { Content = new ByteArrayContent(new byte[] { 0x55 }) },
                new(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/complete"),
                new(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/abort"),
                new(HttpMethod.Get, $"/api/v1/classrooms/{session.Id}/recordings/{recordingId}/download")
            };
            foreach (var request in requests)
            {
                using (request)
                {
                    request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    if (request.Content is not null) request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("video/webm");
                    Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(request)).StatusCode);
                }
            }
        }

        await AssertForeignOperatorDeniedAsync(CreateToken(SystemRole.AcademyOwner, foreignOwner.Id));
        await AssertForeignOperatorDeniedAsync(CreateToken(SystemRole.Teacher, foreignTeacher.Id));

        var inconsistent = ClassroomRecording.Start(session.Id, teacher.Id, now, now.AddDays(30));
        inconsistent.Append(0, first.Length);
        using (var corruptSetup = _factory.Services.CreateScope())
        {
            var corruptDb = corruptSetup.ServiceProvider.GetRequiredService<ChessDbContext>();
            corruptDb.ClassroomRecordings.Add(inconsistent);
            corruptDb.ClassroomRecordingChunks.Add(ClassroomRecordingChunk.Create(inconsistent.Id, 1, first, Convert.ToHexString(SHA256.HashData(first)), now));
            await corruptDb.SaveChangesAsync();
        }
        using (var inconsistentComplete = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings/{inconsistent.Id}/complete"))
        {
            inconsistentComplete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", teacherToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(inconsistentComplete)).StatusCode);
        }

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.ClassroomRecordingChunks.Where(item => item.ClassroomRecordingId == recordingId).ToArrayAsync());
        var inconsistentDurable = await verificationDb.ClassroomRecordings.SingleAsync(item => item.Id == inconsistent.Id);
        Assert.Equal(ClassroomRecordingStatus.Recording, inconsistentDurable.Status);
        Assert.Null(inconsistentDurable.ManifestChecksum);
        var recordingRoute = $"/api/v1/classrooms/{session.Id}/recordings";
        var audits = await verificationDb.AuditEvents.Where(item => (item.ActorUserId == teacher.Id || item.ActorUserId == foreignOwner.Id || item.ActorUserId == foreignTeacher.Id) && item.Route.StartsWith(recordingRoute)).ToArrayAsync();
        Assert.Contains(audits, item => item.Method == "POST" && item.StatusCode == StatusCodes.Status200OK);
        Assert.Contains(audits, item => item.Method == "PUT" && item.StatusCode == StatusCodes.Status409Conflict);
        Assert.Contains(audits, item => item.Method == "POST" && item.StatusCode == StatusCodes.Status409Conflict);
        Assert.Equal(8, audits.Count(item => (item.ActorUserId == foreignOwner.Id || item.ActorUserId == foreignTeacher.Id) && item.StatusCode == StatusCodes.Status404NotFound));
    }

    [Fact]
    public async Task ClassroomRecordingRetention_PurgesOnlyExpiredRecordingFragments()
    {
        var now = DateTimeOffset.UtcNow;
        var payload = new byte[] { 0x1A, 0x45, 0xDF, 0xA3 };
        var expired = ClassroomRecording.Start(Guid.NewGuid(), Guid.NewGuid(), now.AddDays(-31), now.AddMinutes(-1));
        expired.Append(0, payload.Length);
        var retained = ClassroomRecording.Start(Guid.NewGuid(), Guid.NewGuid(), now, now.AddDays(30));
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.ClassroomRecordings.AddRange(expired, retained);
            db.ClassroomRecordingChunks.Add(ClassroomRecordingChunk.Create(expired.Id, 0, payload, Convert.ToHexString(SHA256.HashData(payload)), now.AddDays(-31)));
            await db.SaveChangesAsync();
        }

        using (var purgeScope = _factory.Services.CreateScope())
        {
            var removed = await purgeScope.ServiceProvider.GetRequiredService<IClassroomRecordingRetentionService>().PurgeExpiredAsync(CancellationToken.None);
            Assert.True(removed >= 1);
        }

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.DoesNotContain(await verificationDb.ClassroomRecordings.ToArrayAsync(), item => item.Id == expired.Id);
        Assert.DoesNotContain(await verificationDb.ClassroomRecordingChunks.ToArrayAsync(), item => item.ClassroomRecordingId == expired.Id);
        Assert.Contains(await verificationDb.ClassroomRecordings.ToArrayAsync(), item => item.Id == retained.Id);
        var retentionAudit = await verificationDb.ClassroomRecordingRetentionAudits.SingleAsync(item => item.ClassroomRecordingId == expired.Id);
        Assert.Equal(expired.ClassroomSessionId, retentionAudit.ClassroomSessionId);
        Assert.Equal(1, retentionAudit.FragmentCount);
        Assert.Equal(payload.LongLength, retentionAudit.TotalBytes);
        Assert.Equal(expired.ExpiresAtUtc, retentionAudit.ExpiredAtUtc);
        verificationDb.ClassroomRecordings.RemoveRange(await verificationDb.ClassroomRecordings.Where(item => item.Id == retained.Id).ToArrayAsync());
        await verificationDb.SaveChangesAsync();
    }

    [Fact]
    public async Task ClassroomRecordingRetentionWorker_PurgesOnceAtStartup()
    {
        var completed = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<IClassroomRecordingRetentionService>(_ => new StartupRetentionService(completed));
        using var provider = services.BuildServiceProvider();
        var worker = new ClassroomRecordingRetentionWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ClassroomRecordingRetentionWorker>>(),
            Options.Create(new ClassroomRecordingRetentionOptions { RetentionDays = 30, CleanupIntervalHours = 12 }));
        using var stopping = new CancellationTokenSource();

        await worker.StartAsync(stopping.Token);
        Assert.Equal(1, await completed.Task.WaitAsync(TimeSpan.FromSeconds(5)));

        stopping.Cancel();
        await worker.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task SocialFriends_ArePrivateReciprocalIdempotentAndAudited()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"friend-owner-{Guid.NewGuid():N}@local.test", "Dueño de amigos", now);
        var friend = UserAccount.Create($"friend-target-{Guid.NewGuid():N}@local.test", "Amigo disponible", now);
        var blocked = UserAccount.Create($"friend-blocked-{Guid.NewGuid():N}@local.test", "Amigo bloqueado", now);
        var inactive = UserAccount.Create($"friend-inactive-{Guid.NewGuid():N}@local.test", "Amigo inactivo", now);
        inactive.SetActive(false, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, friend, blocked, inactive);
            db.UserChallengeBlocks.Add(UserChallengeBlock.Create(owner.Id, blocked.Id, now));
            db.RefreshSessions.Add(RefreshSession.Create(friend.Id, Guid.NewGuid(), $"friend-online-{Guid.NewGuid():N}", now.AddHours(1), now, "integration-test", "127.0.0.1"));
            await db.SaveChangesAsync();
        }

        var ownerToken = CreateToken(SystemRole.Player, owner.Id);
        using (var candidatesRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/friends/candidates?search=disponible"))
        {
            candidatesRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var candidates = await (await _client.SendAsync(candidatesRequest)).Content.ReadFromJsonAsync<FriendCandidatePageDto>();
            Assert.Contains(candidates!.Items, item => item.UserId == friend.Id && item.DisplayName == friend.DisplayName);
            Assert.DoesNotContain(candidates.Items, item => item.UserId == inactive.Id || item.UserId == blocked.Id);
            Assert.Equal(1, candidates.Page);
            Assert.Equal(10, candidates.PageSize);
        }

        using (var emptyCandidatesRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/friends/candidates"))
        {
            emptyCandidatesRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var response = await _client.SendAsync(emptyCandidatesRequest);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Empty((await response.Content.ReadFromJsonAsync<FriendCandidatePageDto>())!.Items);
        }
        using (var oneCharacterCandidatesRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/friends/candidates?search=a"))
        {
            oneCharacterCandidatesRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(oneCharacterCandidatesRequest)).StatusCode);
        }

        async Task<FriendRequestDto> SendAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/friend-requests") { Content = JsonContent.Create(new AddFriendRequest(friend.Id)) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<FriendRequestDto>())!;
        }

        using (var blockedAdd = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/friend-requests") { Content = JsonContent.Create(new AddFriendRequest(blocked.Id)) })
        {
            blockedAdd.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(blockedAdd)).StatusCode);
        }

        var sent = await SendAsync();
        var replay = await SendAsync();
        Assert.Equal(sent.Id, replay.Id);
        Assert.Equal(owner.Id, sent.RequesterUserId);
        Assert.Equal(friend.Id, sent.RecipientUserId);
        Assert.False(sent.IsIncoming);

        using (var ownListRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/friends"))
        {
            ownListRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var listed = await (await _client.SendAsync(ownListRequest)).Content.ReadFromJsonAsync<FriendDto[]>();
            Assert.Empty(listed!);
        }
        using (var pendingRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/friend-requests"))
        {
            pendingRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, friend.Id));
            var pending = await (await _client.SendAsync(pendingRequest)).Content.ReadFromJsonAsync<FriendRequestDto[]>();
            Assert.Single(pending!, item => item.Id == sent.Id && item.IsIncoming);
        }
        using (var acceptRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/session/friend-requests/{sent.Id}/accept"))
        {
            acceptRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, friend.Id));
            var response = await _client.SendAsync(acceptRequest);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var accepted = await response.Content.ReadFromJsonAsync<FriendDto>();
            Assert.Equal(owner.Id, accepted!.UserId);
        }
        using (var targetListRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/friends"))
        {
            targetListRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, friend.Id));
            var targetList = await (await _client.SendAsync(targetListRequest)).Content.ReadFromJsonAsync<FriendDto[]>();
            Assert.Single(targetList!, item => item.UserId == owner.Id);
        }
        using (var selfRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/friend-requests") { Content = JsonContent.Create(new AddFriendRequest(owner.Id)) })
        {
            selfRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(selfRequest)).StatusCode);
        }
        using (var delete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/session/friends/{friend.Id}"))
        {
            delete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(delete)).StatusCode);
        }
        using (var deleteReplay = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/session/friends/{friend.Id}"))
        {
            deleteReplay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(deleteReplay)).StatusCode);
        }

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Empty(await verificationDb.UserFriends.Where(item =>
            (item.UserId == owner.Id && item.FriendUserId == friend.Id)
            || (item.UserId == friend.Id && item.FriendUserId == owner.Id)).ToArrayAsync());
        var audits = await verificationDb.AuditEvents.Where(item => item.ActorUserId == owner.Id).ToArrayAsync();
        Assert.Contains(audits, item => item.Method == "POST" && item.Route == "/api/v1/session/friend-requests" && item.StatusCode == StatusCodes.Status200OK);
        Assert.Contains(audits, item => item.Method == "DELETE" && item.Route == $"/api/v1/session/friends/{friend.Id}" && item.StatusCode == StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task AuthenticatedAvatarUpload_StoresOnlyValidatedManagedMediaAndAuditsTheActor()
    {
        var now = DateTimeOffset.UtcNow;
        var user = UserAccount.Create($"avatar-upload-{Guid.NewGuid():N}@local.test", "Avatar local", now);
        string? directory = null;
        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsync("/api/v1/session/avatar", new MultipartFormDataContent())).StatusCode);
            using (var setup = _factory.Services.CreateScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.Users.Add(user);
                await db.SaveChangesAsync();
                var environment = setup.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
                directory = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads", "avatars", user.Id.ToString("N"));
            }

            using var form = new MultipartFormDataContent();
            var avatarBytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
            var avatar = new ByteArrayContent(avatarBytes);
            avatar.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            form.Add(avatar, "avatar", "avatar.png");
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/avatar") { Content = form };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));

            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var updated = await response.Content.ReadFromJsonAsync<UserSessionDto>();
            Assert.NotNull(updated);
            Assert.NotNull(updated!.AvatarUrl);
            Assert.StartsWith($"/uploads/avatars/{user.Id:N}/avatar-", updated.AvatarUrl);
            Assert.EndsWith(".png", updated.AvatarUrl, StringComparison.Ordinal);
            Assert.True(System.IO.File.Exists(Path.Combine(directory!, Path.GetFileName(updated.AvatarUrl!))));
            Assert.Equal(avatarBytes, await System.IO.File.ReadAllBytesAsync(Path.Combine(directory!, Path.GetFileName(updated.AvatarUrl!))));

            var firstAvatarPath = updated.AvatarUrl;
            var jpegBytes = new byte[] { 255, 216, 255, 224 };
            using (var replacementForm = new MultipartFormDataContent())
            {
                var replacement = new ByteArrayContent(jpegBytes);
                replacement.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                replacementForm.Add(replacement, "avatar", "avatar.jpg");
                using var replacementRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/avatar") { Content = replacementForm };
                replacementRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
                var replacementResponse = await _client.SendAsync(replacementRequest);
                Assert.Equal(HttpStatusCode.OK, replacementResponse.StatusCode);
                updated = await replacementResponse.Content.ReadFromJsonAsync<UserSessionDto>();
            }
            Assert.NotNull(updated);
            Assert.NotEqual(firstAvatarPath, updated!.AvatarUrl);
            Assert.EndsWith(".jpg", updated.AvatarUrl, StringComparison.Ordinal);
            Assert.False(System.IO.File.Exists(Path.Combine(directory!, Path.GetFileName(firstAvatarPath!))));
            Assert.Equal(jpegBytes, await System.IO.File.ReadAllBytesAsync(Path.Combine(directory!, Path.GetFileName(updated.AvatarUrl!))));

            using (var invalidForm = new MultipartFormDataContent())
            {
                var invalidAvatar = new ByteArrayContent(avatarBytes);
                invalidAvatar.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                invalidForm.Add(invalidAvatar, "avatar", "avatar.jpg");
                using var invalidRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/avatar") { Content = invalidForm };
                invalidRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
                Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(invalidRequest)).StatusCode);
            }

            using var verification = _factory.Services.CreateScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(updated.AvatarUrl, (await verificationDb.Users.SingleAsync(item => item.Id == user.Id)).AvatarUrl);
            Assert.Contains(await verificationDb.AuditEvents.Where(item => item.ActorUserId == user.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == "/api/v1/session/avatar" && item.StatusCode == StatusCodes.Status200OK);
            Assert.Contains(await verificationDb.AuditEvents.Where(item => item.ActorUserId == user.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == "/api/v1/session/avatar" && item.StatusCode == StatusCodes.Status400BadRequest);

            using var deletion = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/session/avatar");
            deletion.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            var deleted = await _client.SendAsync(deletion);
            Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
            var sessionWithoutAvatar = await deleted.Content.ReadFromJsonAsync<UserSessionDto>();
            Assert.NotNull(sessionWithoutAvatar);
            Assert.Null(sessionWithoutAvatar!.AvatarUrl);
            Assert.False(System.IO.File.Exists(Path.Combine(directory!, Path.GetFileName(updated.AvatarUrl!))));
            verificationDb.ChangeTracker.Clear();
            Assert.Null((await verificationDb.Users.AsNoTracking().SingleAsync(item => item.Id == user.Id)).AvatarUrl);
            Assert.Contains(await verificationDb.AuditEvents.Where(item => item.ActorUserId == user.Id).ToArrayAsync(), item => item.Method == "DELETE" && item.Route == "/api/v1/session/avatar" && item.StatusCode == StatusCodes.Status200OK);
        }
        finally
        {
            if (directory is not null && Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task AuthenticatedAvatarUpload_SucceedsWhenObsoleteAvatarCleanupIsTemporarilyUnavailable()
    {
        var now = DateTimeOffset.UtcNow;
        var user = UserAccount.Create($"avatar-cleanup-{Guid.NewGuid():N}@local.test", "Avatar resiliente", now);
        string? directory = null;
        try
        {
            using (var setup = _factory.Services.CreateScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.Users.Add(user);
                await db.SaveChangesAsync();
                var environment = setup.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
                directory = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads", "avatars", user.Id.ToString("N"));
            }

            async Task<UserSessionDto> UploadAsync(string fileName, string contentType, byte[] content)
            {
                using var form = new MultipartFormDataContent();
                var avatar = new ByteArrayContent(content);
                avatar.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
                form.Add(avatar, "avatar", fileName);
                using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/avatar") { Content = form };
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
                var response = await _client.SendAsync(request);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                return (await response.Content.ReadFromJsonAsync<UserSessionDto>())!;
            }

            var first = await UploadAsync("avatar.png", "image/png", [137, 80, 78, 71, 13, 10, 26, 10]);
            var firstFile = Path.Combine(directory!, Path.GetFileName(first.AvatarUrl!));
            await using (new FileStream(firstFile, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var replacement = await UploadAsync("avatar.jpg", "image/jpeg", [255, 216, 255, 224]);
                Assert.NotEqual(first.AvatarUrl, replacement.AvatarUrl);
                Assert.True(System.IO.File.Exists(Path.Combine(directory!, Path.GetFileName(replacement.AvatarUrl!))));
                using var verification = _factory.Services.CreateScope();
                var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.Equal(replacement.AvatarUrl, (await db.Users.SingleAsync(item => item.Id == user.Id)).AvatarUrl);
            }
        }
        finally
        {
            if (directory is not null && Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task AcademyOwner_CanCreateReorderRenameAndDeleteCourseModulesWithinTheCourseContext()
    {
        var ownerId = Guid.NewGuid();
        var token = CreateToken(SystemRole.AcademyOwner, ownerId);
        var suffix = Guid.NewGuid().ToString("N");
        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"MOD-{suffix}", "Academia módulos", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = (await academyResponse.Content.ReadFromJsonAsync<AcademyDto>())!;

        using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses")
        {
            Content = JsonContent.Create(new CreateCourseRequest($"CUR-{suffix}", "Curso módulos", null))
        };
        createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var courseResponse = await _client.SendAsync(createCourse);
        Assert.True(courseResponse.IsSuccessStatusCode, await courseResponse.Content.ReadAsStringAsync());
        var course = (await courseResponse.Content.ReadFromJsonAsync<CourseDto>())!;
        var modulePath = $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/modules";

        async Task<CourseModuleDto> CreateModuleAsync(string name, int order)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, modulePath) { Content = JsonContent.Create(new CreateCourseModuleRequest(name, order)) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<CourseModuleDto>())!;
        }

        var second = await CreateModuleAsync("Segundo", 2);
        var first = await CreateModuleAsync("Primero", 1);
        using (var listRequest = new HttpRequestMessage(HttpMethod.Get, modulePath))
        {
            listRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var modules = (await (await _client.SendAsync(listRequest)).Content.ReadFromJsonAsync<CourseModuleDto[]>())!;
            Assert.Equal([first.Id, modules.Single(x => x.Name == "Tablero").Id, second.Id], modules.Select(x => x.Id));
            using var reorder = new HttpRequestMessage(HttpMethod.Put, $"{modulePath}/order") { Content = JsonContent.Create(new ReorderCourseModulesRequest([second.Id, first.Id, modules.Single(x => x.Name == "Tablero").Id])) };
            reorder.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var reorderedResponse = await _client.SendAsync(reorder);
            Assert.True(reorderedResponse.IsSuccessStatusCode, await reorderedResponse.Content.ReadAsStringAsync());
            var reordered = (await reorderedResponse.Content.ReadFromJsonAsync<CourseModuleDto[]>())!;
            Assert.Equal([1, 2, 3], reordered.Select(x => x.SortOrder));
            Assert.Equal([second.Id, first.Id, modules.Single(x => x.Name == "Tablero").Id], reordered.Select(x => x.Id));
        }

        using (var rename = new HttpRequestMessage(HttpMethod.Put, $"{modulePath}/{first.Id}") { Content = JsonContent.Create(new UpdateCourseModuleRequest("Fundamentos", 2)) })
        {
            rename.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(rename);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            Assert.Equal("Fundamentos", (await response.Content.ReadFromJsonAsync<CourseModuleDto>())!.Name);
        }
        using (var delete = new HttpRequestMessage(HttpMethod.Delete, $"{modulePath}/{first.Id}"))
        {
            delete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(delete)).StatusCode);
        }
        using (var listRequest = new HttpRequestMessage(HttpMethod.Get, modulePath))
        {
            listRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var modules = (await (await _client.SendAsync(listRequest)).Content.ReadFromJsonAsync<CourseModuleDto[]>())!;
            Assert.Equal([1, 2], modules.Select(x => x.SortOrder));
            Assert.DoesNotContain(modules, x => x.Id == first.Id);
        }
    }

    [Fact]
    public async Task AcademyOwner_CanCreateReorderRenameAndDeleteCourseCategoriesWithinTheModuleContext()
    {
        var ownerId = Guid.NewGuid();
        var token = CreateToken(SystemRole.AcademyOwner, ownerId);
        var suffix = Guid.NewGuid().ToString("N");
        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"CAT-{suffix}", "Academia categorías", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = (await academyResponse.Content.ReadFromJsonAsync<AcademyDto>())!;

        using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses")
        {
            Content = JsonContent.Create(new CreateCourseRequest($"CUR-{suffix}", "Curso categorías", null))
        };
        createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var courseResponse = await _client.SendAsync(createCourse);
        Assert.True(courseResponse.IsSuccessStatusCode, await courseResponse.Content.ReadAsStringAsync());
        var course = (await courseResponse.Content.ReadFromJsonAsync<CourseDto>())!;
        var contentPath = $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/content";

        async Task<CourseContentModuleDto[]> ReadContentAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, contentPath);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<CourseContentModuleDto[]>())!;
        }

        var initialModule = Assert.Single(await ReadContentAsync());
        var initialCategory = Assert.Single(initialModule.Categories);
        var categoryPath = $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/modules/{initialModule.Id}/categories";

        async Task<CourseCategoryDto> CreateCategoryAsync(string name, string description, int order)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, categoryPath) { Content = JsonContent.Create(new CreateCourseCategoryRequest(name, description, order)) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<CourseCategoryDto>())!;
        }

        var second = await CreateCategoryAsync("Segunda", "Segunda categoría", 2);
        var defaultActivity = Assert.Single(second.Activities);
        Assert.Equal("Actividad", defaultActivity.Name);
        Assert.Equal("Hoja", Assert.Single(defaultActivity.Sheets).Name);
        var first = await CreateCategoryAsync("Primera", "Primera categoría", 1);
        var categories = Assert.Single(await ReadContentAsync()).Categories;
        Assert.Equal([first.Id, initialCategory.Id, second.Id], categories.Select(x => x.Id));
        Assert.Equal([1, 2, 3], categories.Select(x => x.SortOrder));

        using (var reorder = new HttpRequestMessage(HttpMethod.Put, $"{categoryPath}/order") { Content = JsonContent.Create(new ReorderCourseCategoriesRequest([second.Id, first.Id, initialCategory.Id])) })
        {
            reorder.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(reorder);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var reordered = (await response.Content.ReadFromJsonAsync<CourseCategoryDto[]>())!;
            Assert.Equal([second.Id, first.Id, initialCategory.Id], reordered.Select(x => x.Id));
            Assert.Equal([1, 2, 3], reordered.Select(x => x.SortOrder));
        }

        using (var rename = new HttpRequestMessage(HttpMethod.Put, $"{categoryPath}/{first.Id}") { Content = JsonContent.Create(new UpdateCourseCategoryRequest("Fundamentos", "Descripción actualizada", 2)) })
        {
            rename.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(rename);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var renamed = (await response.Content.ReadFromJsonAsync<CourseCategoryDto>())!;
            Assert.Equal("Fundamentos", renamed.Name);
            Assert.Equal("Descripción actualizada", renamed.Description);
        }

        using (var invalid = new HttpRequestMessage(HttpMethod.Post, categoryPath) { Content = JsonContent.Create(new CreateCourseCategoryRequest(" ", null, 1)) })
        {
            invalid.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(invalid)).StatusCode);
        }

        using (var delete = new HttpRequestMessage(HttpMethod.Delete, $"{categoryPath}/{first.Id}"))
        {
            delete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(delete)).StatusCode);
        }
        categories = Assert.Single(await ReadContentAsync()).Categories;
        Assert.Equal([second.Id, initialCategory.Id], categories.Select(x => x.Id));
        Assert.Equal([1, 2], categories.Select(x => x.SortOrder));
        Assert.DoesNotContain(categories, x => x.Id == first.Id);
    }

    [Fact]
    public async Task AcademyOwner_CanUseTheExactLegacyActivityCatalogAndManageItsOrder()
    {
        var ownerId = Guid.NewGuid();
        var token = CreateToken(SystemRole.AcademyOwner, ownerId);
        var suffix = Guid.NewGuid().ToString("N");
        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"ACT-{suffix}", "Academia actividades", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = (await academyResponse.Content.ReadFromJsonAsync<AcademyDto>())!;

        using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses")
        {
            Content = JsonContent.Create(new CreateCourseRequest($"ACT-{suffix}", "Curso actividades", null))
        };
        createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var courseResponse = await _client.SendAsync(createCourse);
        Assert.True(courseResponse.IsSuccessStatusCode, await courseResponse.Content.ReadAsStringAsync());
        var course = (await courseResponse.Content.ReadFromJsonAsync<CourseDto>())!;
        var contentPath = $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/content";

        async Task<CourseContentModuleDto> ReadContentAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, contentPath);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return Assert.Single((await response.Content.ReadFromJsonAsync<CourseContentModuleDto[]>())!);
        }

        var module = await ReadContentAsync();
        var category = Assert.Single(module.Categories);
        var board = Assert.Single(category.Activities);
        Assert.Equal("board", board.ActivityType);
        var activityPath = $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/modules/{module.Id}/categories/{category.Id}/activities";
        var created = new List<CourseActivityDto> { board };
        foreach (var type in new[] { "video", "lesson", "test", "resource", "homework", "forum" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, activityPath)
            {
                Content = JsonContent.Create(new CreateCourseActivityRequest(type, $"Actividad {type}", type.ToUpperInvariant(), 10, null, created.Count + 1))
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var activity = (await response.Content.ReadFromJsonAsync<CourseActivityDto>())!;
            Assert.Equal(type, activity.ActivityType);
            Assert.Equal("Hoja", Assert.Single(activity.Sheets).Name);
            created.Add(activity);
        }

        using (var invalid = new HttpRequestMessage(HttpMethod.Post, activityPath)
        {
            Content = JsonContent.Create(new CreateCourseActivityRequest("No válida", null, "Puzzle", 10, null, 8))
        })
        {
            invalid.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(invalid)).StatusCode);
        }

        var reversedIds = created.Select(item => item.Id).Reverse().ToArray();
        using (var reorder = new HttpRequestMessage(HttpMethod.Put, $"{activityPath}/order")
        {
            Content = JsonContent.Create(new ReorderCourseActivitiesRequest(reversedIds))
        })
        {
            reorder.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(reorder);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var activities = (await response.Content.ReadFromJsonAsync<CourseActivityDto[]>())!;
            Assert.Equal(reversedIds, activities.Select(item => item.Id));
            Assert.Equal(Enumerable.Range(1, 7), activities.Select(item => item.SortOrder));
        }

        using (var delete = new HttpRequestMessage(HttpMethod.Delete, $"{activityPath}/{created[3].Id}"))
        {
            delete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(delete)).StatusCode);
        }
        var persisted = Assert.Single((await ReadContentAsync()).Categories).Activities;
        Assert.Equal(6, persisted.Count);
        Assert.Equal(Enumerable.Range(1, 6), persisted.Select(item => item.SortOrder));
        Assert.DoesNotContain(persisted, item => item.Id == created[3].Id);
    }

    [Fact]
    public async Task AcademyOwner_CanAuthorLegacySheetQuestionsAndStudentResultsAreScoredDurably()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"sheet-owner-{Guid.NewGuid():N}@local.test", "Docente hojas", now);
        owner.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"sheet-student-{Guid.NewGuid():N}@local.test", "Alumno hojas", now);
        var timedStudent = UserAccount.Create($"sheet-timed-{Guid.NewGuid():N}@local.test", "Alumno con tiempo", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student, timedStudent);
            await db.SaveChangesAsync();
        }
        var ownerToken = CreateToken(SystemRole.AcademyOwner, owner.Id);
        var studentToken = CreateToken(SystemRole.General, student.Id);
        var timedStudentToken = CreateToken(SystemRole.General, timedStudent.Id);
        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies") { Content = JsonContent.Create(new CreateAcademyRequest($"SHEET-{Guid.NewGuid():N}", "Academia evaluable", null, null, null, null, null, null, null, null, null, null, null, null, null, null)) };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = (await academyResponse.Content.ReadFromJsonAsync<AcademyDto>())!;
        using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses") { Content = JsonContent.Create(new CreateCourseRequest($"SHEET-{Guid.NewGuid():N}", "Curso evaluable", null)) };
        createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var courseResponse = await _client.SendAsync(createCourse);
        Assert.True(courseResponse.IsSuccessStatusCode, await courseResponse.Content.ReadAsStringAsync());
        var course = (await courseResponse.Content.ReadFromJsonAsync<CourseDto>())!;
        var contentPath = $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/content";
        using var contentRequest = new HttpRequestMessage(HttpMethod.Get, contentPath);
        contentRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var contentResponse = await _client.SendAsync(contentRequest);
        var module = Assert.Single((await contentResponse.Content.ReadFromJsonAsync<CourseContentModuleDto[]>())!);
        var category = Assert.Single(module.Categories);
        var activity = Assert.Single(category.Activities);
        var sheet = Assert.Single(activity.Sheets);
        var activityPath = $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/modules/{module.Id}/categories/{category.Id}/activities/{activity.Id}";
        using (var updateActivity = new HttpRequestMessage(HttpMethod.Put, activityPath) { Content = JsonContent.Create(new UpdateCourseActivityRequest("Cuestionario", null, "test", 10, 1, 1)) })
        {
            updateActivity.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.True((await _client.SendAsync(updateActivity)).IsSuccessStatusCode);
        }
        var sheetPath = $"{activityPath}/sheets/{sheet.Id}";
        using (var updateSheet = new HttpRequestMessage(HttpMethod.Put, sheetPath) { Content = JsonContent.Create(new UpdateCourseSheetRequest("Pregunta 1", "Marca ambas", "Selecciona las piezas mayores", 20m, 1, "SeleccionMultiple")) })
        {
            updateSheet.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.True((await _client.SendAsync(updateSheet)).IsSuccessStatusCode);
        }
        var createdOptions = new List<CourseSheetOptionDto>();
        foreach (var option in new[] { ("Dama", true), ("Torre", true), ("Peón", false) })
        {
            using var createOption = new HttpRequestMessage(HttpMethod.Post, $"{sheetPath}/options") { Content = JsonContent.Create(new CreateCourseSheetOptionRequest(option.Item1, null, option.Item2, createdOptions.Count + 1)) };
            createOption.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var response = await _client.SendAsync(createOption);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            createdOptions.Add((await response.Content.ReadFromJsonAsync<CourseSheetOptionDto>())!);
        }
        var reversed = createdOptions.Select(x => x.Id).Reverse().ToArray();
        using (var reorder = new HttpRequestMessage(HttpMethod.Put, $"{sheetPath}/options/order") { Content = JsonContent.Create(new ReorderCourseSheetOptionsRequest(reversed)) })
        {
            reorder.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var response = await _client.SendAsync(reorder);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            Assert.Equal(reversed, (await response.Content.ReadFromJsonAsync<CourseSheetOptionDto[]>())!.Select(x => x.Id));
        }
        var begins = now.AddDays(1);
        using var createOffering = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/offerings") { Content = JsonContent.Create(new CreateCourseOfferingRequest(owner.Id, "Grupo evaluable", null, begins, begins.AddDays(30), 0m, 1, 10, "Prueba")) };
        createOffering.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var offeringResponse = await _client.SendAsync(createOffering);
        Assert.True(offeringResponse.IsSuccessStatusCode, await offeringResponse.Content.ReadAsStringAsync());
        var offering = (await offeringResponse.Content.ReadFromJsonAsync<CourseOfferingDto>())!;
        Guid teacherSessionId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var teacherSession = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, begins, begins.AddHours(1), "meet.jit.si");
            teacherSession.Open();
            db.ClassroomSessions.Add(teacherSession);
            await db.SaveChangesAsync();
            teacherSessionId = teacherSession.Id;
        }
        using var enroll = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/enrollments") { Content = JsonContent.Create(new CreateEnrollmentRequest(student.Id)) };
        enroll.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
        var enrollmentResponse = await _client.SendAsync(enroll);
        Assert.True(enrollmentResponse.IsSuccessStatusCode);
        var enrollment = (await enrollmentResponse.Content.ReadFromJsonAsync<EnrollmentDto>())!;
        using (var mine = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/mine"))
        {
            mine.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", studentToken);
            var response = await _client.SendAsync(mine);
            var studentActivity = Assert.Single(Assert.Single(Assert.Single(Assert.Single((await response.Content.ReadFromJsonAsync<StudentEnrollmentDto[]>())!).Content).Categories).Activities);
            Assert.Equal("Pending", studentActivity.EvaluationStatus);
            var studentSheet = Assert.Single(studentActivity.Sheets);
            Assert.Equal("SeleccionMultiple", studentSheet.QuestionType);
            Assert.Equal(10, studentSheet.TimeLimitMinutes);
            Assert.All(studentSheet.Options!, option => Assert.False(option.IsCorrect));
        }
        using (var beforeStart = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/responses") { Content = JsonContent.Create(new SubmitCourseSheetResponseRequest(createdOptions.Where(x => x.IsCorrect).Select(x => x.Id).ToArray(), 5, enrollment.Id)) })
        {
            beforeStart.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", studentToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(beforeStart)).StatusCode);
        }
        using (var start = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/enrollments/{enrollment.Id}/activities/{activity.Id}/evaluation/start"))
        {
            start.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", studentToken);
            var response = await _client.SendAsync(start);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var attempt = (await response.Content.ReadFromJsonAsync<CourseActivityAttemptDto>())!;
            Assert.Equal("InProgress", attempt.Status);
            Assert.NotNull(attempt.StartedAtUtc);
            Assert.Equal(attempt.StartedAtUtc!.Value.AddMinutes(10), attempt.ExpiresAtUtc);
            Assert.Null(attempt.FinishedAtUtc);
        }
        using (var submit = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/responses") { Content = JsonContent.Create(new SubmitCourseSheetResponseRequest(createdOptions.Where(x => x.IsCorrect).Select(x => x.Id).ToArray(), 30, enrollment.Id)) })
        {
            submit.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", studentToken);
            var response = await _client.SendAsync(submit);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var result = (await response.Content.ReadFromJsonAsync<CourseSheetResultDto>())!;
            Assert.True(result.IsCorrect);
            Assert.Equal(20m, result.Score);
            Assert.Equal(enrollment.Id, result.EnrollmentId);
        }
        using (var duplicateSubmit = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/responses") { Content = JsonContent.Create(new SubmitCourseSheetResponseRequest(createdOptions.Where(x => x.IsCorrect).Select(x => x.Id).ToArray(), 31, enrollment.Id)) })
        {
            duplicateSubmit.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", studentToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(duplicateSubmit)).StatusCode);
        }
        using (var finish = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/enrollments/{enrollment.Id}/activities/{activity.Id}/evaluation/finish"))
        {
            finish.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", studentToken);
            var response = await _client.SendAsync(finish);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var attempt = (await response.Content.ReadFromJsonAsync<CourseActivityAttemptDto>())!;
            Assert.Equal("Finished", attempt.Status);
            Assert.NotNull(attempt.FinishedAtUtc);
        }
        using (var afterFinish = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/responses") { Content = JsonContent.Create(new SubmitCourseSheetResponseRequest(createdOptions.Where(x => x.IsCorrect).Select(x => x.Id).ToArray(), 32, enrollment.Id)) })
        {
            afterFinish.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", studentToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(afterFinish)).StatusCode);
        }
        EnrollmentDto timedEnrollment;
        using (var enrollTimed = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/enrollments") { Content = JsonContent.Create(new CreateEnrollmentRequest(timedStudent.Id)) })
        {
            enrollTimed.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var response = await _client.SendAsync(enrollTimed);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            timedEnrollment = (await response.Content.ReadFromJsonAsync<EnrollmentDto>())!;
        }
        using (var startTimed = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/enrollments/{timedEnrollment.Id}/activities/{activity.Id}/evaluation/start"))
        {
            startTimed.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", timedStudentToken);
            var response = await _client.SendAsync(startTimed);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var attempt = (await response.Content.ReadFromJsonAsync<CourseActivityAttemptDto>())!;
            Assert.Equal(attempt.StartedAtUtc!.Value.AddMinutes(10), attempt.ExpiresAtUtc);
        }
        DateTimeOffset forcedDeadline;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var timedAttempt = await db.CourseActivityAttempts.SingleAsync(x => x.EnrollmentId == timedEnrollment.Id && x.CourseActivityId == activity.Id);
            forcedDeadline = timedAttempt.StartedAtUtc!.Value.AddMilliseconds(1);
            db.Entry(timedAttempt).Property(x => x.ExpiresAtUtc).CurrentValue = forcedDeadline;
            await db.SaveChangesAsync();
        }
        await Task.Delay(10);
        using (var expiredSubmit = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/responses") { Content = JsonContent.Create(new SubmitCourseSheetResponseRequest(createdOptions.Where(x => x.IsCorrect).Select(x => x.Id).ToArray(), 1, timedEnrollment.Id)) })
        {
            expiredSubmit.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", timedStudentToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(expiredSubmit)).StatusCode);
        }
        using (var timedMine = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/mine"))
        {
            timedMine.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", timedStudentToken);
            var response = await _client.SendAsync(timedMine);
            var timedActivity = Assert.Single(Assert.Single(Assert.Single(Assert.Single((await response.Content.ReadFromJsonAsync<StudentEnrollmentDto[]>())!).Content).Categories).Activities);
            Assert.Equal("Finished", timedActivity.EvaluationStatus);
            Assert.Equal(forcedDeadline, timedActivity.EvaluationExpiresAtUtc);
            Assert.Equal(forcedDeadline, timedActivity.EvaluationFinishedAtUtc);
        }
        using (var bypassResponse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/complete"))
        {
            bypassResponse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", studentToken);
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(bypassResponse)).StatusCode);
        }
        using (var results = new HttpRequestMessage(HttpMethod.Get, $"{sheetPath}/results"))
        {
            results.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var response = await _client.SendAsync(results);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var result = Assert.Single((await response.Content.ReadFromJsonAsync<CourseSheetResultDto[]>())!);
            Assert.Equal(student.Id, result.StudentUserId);
            Assert.Equal(enrollment.Id, result.EnrollmentId);
            Assert.Equal(2, result.SelectedOptionIds.Count);
        }
        using (var teacherResults = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/teaching/sessions/{teacherSessionId}/evaluations/{activity.Id}/results"))
        {
            teacherResults.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, owner.Id));
            var response = await _client.SendAsync(teacherResults);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            var report = (await response.Content.ReadFromJsonAsync<TeacherEvaluationResultsDto>())!;
            Assert.Equal(activity.Id, report.CourseActivityId);
            Assert.Equal("Cuestionario", report.ActivityName);
            Assert.Equal(2, report.Students.Count);
            Assert.NotNull(report.Summary);
            Assert.Equal(2, report.Summary!.RegisteredStudents);
            Assert.Equal(1, report.Summary.SubmittedStudents);
            Assert.Equal(1, report.Summary.CompletedStudents);
            Assert.Equal(20m, report.Summary.AverageScore);
            Assert.Equal(20m, report.Summary.HighestScore);
            Assert.Equal(20m, report.Summary.LowestScore);
            var evaluated = Assert.Single(report.Students, x => x.EnrollmentId == enrollment.Id);
            Assert.Equal(student.Id, evaluated.StudentUserId);
            Assert.Equal("Finished", evaluated.Status);
            Assert.Equal(20m, evaluated.Score);
            Assert.Equal(20m, evaluated.MaximumScore);
            Assert.Equal(1, evaluated.AnsweredQuestions);
            var question = Assert.Single(evaluated.Questions);
            Assert.Equal("Pregunta 1", question.QuestionName);
            Assert.Equal(30, question.ElapsedSeconds);
            Assert.True(question.IsCorrect);
            Assert.Contains("Dama", question.SelectedAnswers);
            Assert.Contains("Torre", question.SelectedAnswers);
            var pending = Assert.Single(report.Students, x => x.EnrollmentId == timedEnrollment.Id);
            Assert.Equal(0, pending.AnsweredQuestions);
            Assert.Single(pending.Questions);
        }
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await db.CourseSheetResults.Where(x => x.CourseSheetId == sheet.Id && x.StudentUserId == student.Id).ToListAsync());
            Assert.Equal(2, await db.CourseSheetResponses.CountAsync());
            Assert.True(await db.LearningContentProgresses.AnyAsync(x => x.CourseSheetId == sheet.Id && x.StudentUserId == student.Id));
            var evaluation = Assert.Single(await db.CourseActivityAttempts.Where(x => x.EnrollmentId == enrollment.Id && x.CourseActivityId == activity.Id).ToListAsync());
            Assert.Equal(CourseActivityAttemptStatus.Finished, evaluation.Status);
            Assert.NotNull(evaluation.StartedAtUtc);
            Assert.NotNull(evaluation.FinishedAtUtc);
            Assert.Equal([sheet.Id], evaluation.SelectedQuestionIds());
            Assert.Equal(sheet.Id.ToString("D"), evaluation.QuestionSequence);
        }
    }

    [Fact]
    public async Task AcademyOwner_CannotMutateNestedCourseSheetsOutsideTheirOwnCourseHierarchy()
    {
        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();

        async Task<(AcademyDto Academy, CourseDto Course, CourseContentModuleDto Module)> CreateOwnedCourseAsync(Guid ownerId, string label)
        {
            using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
            {
                Content = JsonContent.Create(new CreateAcademyRequest($"SHEET-{label}-{Guid.NewGuid():N}", $"Academia {label}", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
            };
            createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerId));
            var academyResponse = await _client.SendAsync(createAcademy);
            Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
            var academy = await academyResponse.Content.ReadFromJsonAsync<AcademyDto>();
            Assert.NotNull(academy);

            using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy!.Id}/courses")
            {
                Content = JsonContent.Create(new CreateCourseRequest($"SHEET-{label}", $"Curso {label}", null))
            };
            createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerId));
            var courseResponse = await _client.SendAsync(createCourse);
            Assert.True(courseResponse.IsSuccessStatusCode, await courseResponse.Content.ReadAsStringAsync());
            var course = await courseResponse.Content.ReadFromJsonAsync<CourseDto>();
            Assert.NotNull(course);

            using var contentRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{academy.Id}/courses/{course!.Id}/content");
            contentRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerId));
            var contentResponse = await _client.SendAsync(contentRequest);
            Assert.True(contentResponse.IsSuccessStatusCode, await contentResponse.Content.ReadAsStringAsync());
            var module = Assert.Single(await contentResponse.Content.ReadFromJsonAsync<IReadOnlyCollection<CourseContentModuleDto>>() ?? []);
            return (academy, course, module);
        }

        var source = await CreateOwnedCourseAsync(ownerA, "A");
        var foreign = await CreateOwnedCourseAsync(ownerB, "B");
        var sourceCategory = Assert.Single(source.Module.Categories);
        var sourceActivity = Assert.Single(sourceCategory.Activities);
        var sourceSheet = Assert.Single(sourceActivity.Sheets);
        var foreignToken = CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB);
        var foreignModulePath = $"/api/v1/admin/academies/{foreign.Academy.Id}/courses/{source.Course.Id}/modules";
        var foreignCategoryPath = $"/api/v1/admin/academies/{foreign.Academy.Id}/courses/{foreign.Course.Id}/modules/{source.Module.Id}/categories/{sourceCategory.Id}";
        var foreignPath = $"/api/v1/admin/academies/{foreign.Academy.Id}/courses/{foreign.Course.Id}/modules/{source.Module.Id}/categories/{sourceCategory.Id}/activities/{sourceActivity.Id}";

        using var createModule = new HttpRequestMessage(HttpMethod.Post, foreignModulePath)
        {
            Content = JsonContent.Create(new CreateCourseModuleRequest("Módulo intruso", 99))
        };
        createModule.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", foreignToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(createModule)).StatusCode);

        using var updateModule = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{foreign.Academy.Id}/courses/{foreign.Course.Id}/modules/{source.Module.Id}")
        {
            Content = JsonContent.Create(new UpdateCourseModuleRequest("Módulo alterado", 99))
        };
        updateModule.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", foreignToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(updateModule)).StatusCode);

        using var updateCategory = new HttpRequestMessage(HttpMethod.Put, foreignCategoryPath)
        {
            Content = JsonContent.Create(new UpdateCourseCategoryRequest("Categoría alterada", "No debe persistirse", 99))
        };
        updateCategory.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", foreignToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(updateCategory)).StatusCode);

        using var updateActivity = new HttpRequestMessage(HttpMethod.Put, foreignPath)
        {
            Content = JsonContent.Create(new UpdateCourseActivityRequest("Actividad alterada", "No debe persistirse", "Board", 45, 3, 99))
        };
        updateActivity.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", foreignToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(updateActivity)).StatusCode);

        using var createCategory = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{foreign.Academy.Id}/courses/{foreign.Course.Id}/modules/{source.Module.Id}/categories")
        {
            Content = JsonContent.Create(new CreateCourseCategoryRequest("Categoría intrusa", null, 99))
        };
        createCategory.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", foreignToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(createCategory)).StatusCode);

        using var update = new HttpRequestMessage(HttpMethod.Put, $"{foreignPath}/sheets/{sourceSheet.Id}")
        {
            Content = JsonContent.Create(new UpdateCourseSheetRequest("Ficha alterada", "No debe persistirse", "intrusión", 99m, 99))
        };
        update.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", foreignToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(update)).StatusCode);

        using var create = new HttpRequestMessage(HttpMethod.Post, $"{foreignPath}/sheets")
        {
            Content = JsonContent.Create(new CreateCourseSheetRequest("Ficha intrusa", null, null, 0m, 2))
        };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", foreignToken);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(create)).StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var verificationDb = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == ownerB).ToArrayAsync();
            Assert.Contains(audits, item => item.Method == "POST" && item.Route == foreignModulePath && item.StatusCode == StatusCodes.Status404NotFound);
            Assert.Contains(audits, item => item.Method == "PUT" && item.Route == $"/api/v1/admin/academies/{foreign.Academy.Id}/courses/{foreign.Course.Id}/modules/{source.Module.Id}" && item.StatusCode == StatusCodes.Status404NotFound);
            Assert.Contains(audits, item => item.Method == "PUT" && item.Route == foreignCategoryPath && item.StatusCode == StatusCodes.Status404NotFound);
            Assert.Contains(audits, item => item.Method == "PUT" && item.Route == foreignPath && item.StatusCode == StatusCodes.Status404NotFound);
            Assert.Contains(audits, item => item.Method == "POST" && item.Route == $"/api/v1/admin/academies/{foreign.Academy.Id}/courses/{foreign.Course.Id}/modules/{source.Module.Id}/categories" && item.StatusCode == StatusCodes.Status404NotFound);
            Assert.Contains(audits, item => item.Method == "PUT" && item.Route == $"{foreignPath}/sheets/{sourceSheet.Id}" && item.StatusCode == StatusCodes.Status404NotFound);
            Assert.Contains(audits, item => item.Method == "POST" && item.Route == $"{foreignPath}/sheets" && item.StatusCode == StatusCodes.Status404NotFound);
        }

        using var verify = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/academies/{source.Academy.Id}/courses/{source.Course.Id}/content");
        verify.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA));
        var verifiedContent = await (await _client.SendAsync(verify)).Content.ReadFromJsonAsync<IReadOnlyCollection<CourseContentModuleDto>>();
        var verifiedCategory = Assert.Single(Assert.Single(verifiedContent!).Categories);
        var verifiedActivity = Assert.Single(Assert.Single(Assert.Single(verifiedContent!).Categories).Activities);
        var verifiedSheets = verifiedActivity.Sheets;
        Assert.Equal(source.Module.Name, Assert.Single(verifiedContent!).Name);
        Assert.Equal(sourceCategory.Name, verifiedCategory.Name);
        Assert.Equal(sourceActivity.Name, verifiedActivity.Name);
        Assert.Single(verifiedSheets);
        Assert.Equal(sourceSheet.Name, verifiedSheets.Single().Name);
    }

    [Fact]
    public async Task AcademyOwner_CannotAccessAnotherOwnersOfferingOrClassroom()
    {
        var ownerA = UserAccount.Create($"owner-{Guid.NewGuid():N}@local.test", "Propietario de oferta", DateTimeOffset.UtcNow);
        ownerA.AddRole(Chess.Domain.Identity.SystemRole.Teacher, DateTimeOffset.UtcNow);
        var ownerB = Guid.NewGuid();
        var enrolledStudent = UserAccount.Create($"student-{Guid.NewGuid():N}@local.test", "Alumno matriculado", DateTimeOffset.UtcNow);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(ownerA, enrolledStudent);
            await db.SaveChangesAsync();
        }

        using var createAcademy = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/academies")
        {
            Content = JsonContent.Create(new CreateAcademyRequest($"OFFER-ISO-{Guid.NewGuid():N}", "Academia de ofertas", null, null, null, null, null, null, null, null, null, null, null, null, null, null))
        };
        createAcademy.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA.Id));
        var academyResponse = await _client.SendAsync(createAcademy);
        Assert.True(academyResponse.IsSuccessStatusCode, await academyResponse.Content.ReadAsStringAsync());
        var academy = await academyResponse.Content.ReadFromJsonAsync<AcademyDto>();
        Assert.NotNull(academy);

        using var createCourse = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy!.Id}/courses")
        {
            Content = JsonContent.Create(new CreateCourseRequest("OFERTA-ISO", "Curso de oferta", null))
        };
        createCourse.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA.Id));
        var courseResponse = await _client.SendAsync(createCourse);
        Assert.True(courseResponse.IsSuccessStatusCode, await courseResponse.Content.ReadAsStringAsync());
        var course = await courseResponse.Content.ReadFromJsonAsync<CourseDto>();
        Assert.NotNull(course);

        var begins = DateTimeOffset.UtcNow.AddDays(2);
        using var createOffering = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses/{course!.Id}/offerings")
        {
            Content = JsonContent.Create(new CreateCourseOfferingRequest(ownerA.Id, "Oferta protegida", null, begins, begins.AddDays(30), 0m, 4, 12, "Sábados"))
        };
        createOffering.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA.Id));
        var offeringResponse = await _client.SendAsync(createOffering);
        Assert.True(offeringResponse.IsSuccessStatusCode, await offeringResponse.Content.ReadAsStringAsync());
        var offering = await offeringResponse.Content.ReadFromJsonAsync<CourseOfferingDto>();
        Assert.NotNull(offering);

        using var createSession = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering!.Id}/classroom-sessions")
        {
            Content = JsonContent.Create(new CreateClassroomSessionRequest(begins.AddHours(1), begins.AddHours(2)))
        };
        createSession.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA.Id));
        var sessionResponse = await _client.SendAsync(createSession);
        Assert.True(sessionResponse.IsSuccessStatusCode, await sessionResponse.Content.ReadAsStringAsync());
        var session = await sessionResponse.Content.ReadFromJsonAsync<ClassroomSessionDto>();
        Assert.NotNull(session);

        using var enrollStudent = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/enrollments")
        {
            Content = JsonContent.Create(new CreateEnrollmentRequest(enrolledStudent.Id))
        };
        enrollStudent.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(enrollStudent)).StatusCode);

        var topic = PuzzleTopic.Create($"ISO-REVIEW-T-{Guid.NewGuid():N}", "Tema de aislamiento", null, 0, PublicationStatus.Active, DateTimeOffset.UtcNow);
        var puzzle = Puzzle.Create(topic.Id, $"ISO-REVIEW-P-{Guid.NewGuid():N}", "Ejercicio de aislamiento", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, PublicationStatus.Active, DateTimeOffset.UtcNow);
        var assignment = ClassroomAssignment.Create(session!.Id, puzzle.Id, null, 1);
        var attempt = ClassroomAssignmentAttempt.Create(assignment.Id, enrolledStudent.Id, 1, "e2e4", true, DateTimeOffset.UtcNow);
        using (var setupReview = _factory.Services.CreateScope())
        {
            var db = setupReview.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle); db.ClassroomAssignments.Add(assignment); db.ClassroomAssignmentAttempts.Add(attempt);
            await db.SaveChangesAsync();
        }

        foreach (var path in new[]
        {
            $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/offerings",
            $"/api/v1/admin/academies/{academy.Id}/offerings/{offering!.Id}/enrollments",
            $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions",
            $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session!.Id}/attendance",
            $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/assignments",
            $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/board",
            $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/board/annotations"
        })
        {
            using var foreignRead = new HttpRequestMessage(HttpMethod.Get, path);
            foreignRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB));
            Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignRead)).StatusCode);
        }

        var foreignWrites = new HttpRequestMessage[]
        {
            new(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering!.Id}") { Content = JsonContent.Create(new UpdateCourseOfferingRequest(ownerA.Id, "Oferta secuestrada", "No debe persistir.", begins, begins.AddDays(90), 999m, 99, 999, "Nunca")) },
            new(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering!.Id}/publication") { Content = JsonContent.Create(new UpdateCourseOfferingPublicationRequest(false)) },
            new(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/enrollments") { Content = JsonContent.Create(new CreateEnrollmentRequest(Guid.NewGuid())) },
            new(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions") { Content = JsonContent.Create(new CreateClassroomSessionRequest(begins, begins.AddHours(1))) },
            new(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/close"),
            new(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/cancel"),
            new(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/attendance/{Guid.NewGuid()}"),
            new(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/assignments") { Content = JsonContent.Create(new CreateClassroomAssignmentRequest(Guid.NewGuid(), null, 1)) },
            new(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/board/moves") { Content = JsonContent.Create(new MakeClassroomBoardMoveRequest("e2", "e4", null, 0)) },
            new(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/board/annotations") { Content = JsonContent.Create(new CreateClassroomBoardAnnotationRequest("Square", "e4", null, "yellow", 0)) },
            new(HttpMethod.Delete, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/board/annotations/{Guid.NewGuid()}?expectedRevision=0"),
            new(HttpMethod.Delete, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/board/annotations?expectedRevision=0"),
            new(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/assignments/{assignment.Id}/attempts/{attempt.Id}/feedback") { Content = JsonContent.Create(new UpdateClassroomAssignmentAttemptFeedbackRequest("No debe guardarse", null)) }
        };
        var deniedWriteRoutes = new List<string>();
        foreach (var foreignWrite in foreignWrites)
        {
            using (foreignWrite)
            {
                deniedWriteRoutes.Add(foreignWrite.RequestUri!.OriginalString.Split('?', 2)[0]);
                foreignWrite.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB));
                Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignWrite)).StatusCode);
            }
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var persistedOffering = await db.CourseOfferings.SingleAsync(item => item.Id == offering.Id);
            Assert.Equal("Oferta protegida", persistedOffering.Name);
            Assert.Equal(0m, persistedOffering.Amount);
            Assert.Equal(4, persistedOffering.SessionCount);
            Assert.Equal(12, persistedOffering.Capacity);
            var persisted = await db.ClassroomSessions.SingleAsync(item => item.Id == session.Id);
            Assert.Equal(ClassroomStatus.Scheduled, persisted.Status);
            Assert.Equal(0, persisted.BoardRevision);
            Assert.Equal(0, persisted.AnnotationRevision);
            Assert.Empty(await db.ClassroomAttendances.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            Assert.Single(await db.ClassroomAssignments.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            Assert.Equal(string.Empty, (await db.ClassroomAssignmentAttempts.SingleAsync(item => item.Id == attempt.Id)).TeacherFeedback);
            Assert.Empty(await db.ClassroomBoardAnnotations.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            Assert.Empty(await db.UserNotifications.Where(item => item.RecipientUserId == enrolledStudent.Id && item.Type == "classroom.open").ToArrayAsync());
            Assert.Empty(await db.UserNotifications.Where(item => item.RecipientUserId == enrolledStudent.Id && item.Type == "classroom.review").ToArrayAsync());
            var deniedWrites = await db.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == ownerB && item.StatusCode == StatusCodes.Status404NotFound).ToArrayAsync();
            Assert.All(deniedWriteRoutes, route => Assert.Contains(deniedWrites, item => item.Route == route && item.Method is "POST" or "PUT" or "DELETE"));
        }
    }

    [Fact]
    public async Task ClassroomCreatedByAcademyOwner_IsAssignedToTheOfferingsTeacher()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"owner-session-{Guid.NewGuid():N}@local.test", "Propietario de aula", now);
        owner.AddRole(Chess.Domain.Identity.SystemRole.AcademyOwner, now);
        var teacher = UserAccount.Create($"teacher-session-{Guid.NewGuid():N}@local.test", "Docente asignado", now);
        teacher.AddRole(Chess.Domain.Identity.SystemRole.Teacher, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, teacher);
            await db.SaveChangesAsync();
        }

        async Task<T> SendAsync<T>(HttpMethod method, string path, object body)
        {
            using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, owner.Id));
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<T>())!;
        }

        var academy = await SendAsync<AcademyDto>(HttpMethod.Post, "/api/v1/admin/academies", new CreateAcademyRequest($"SESSION-{Guid.NewGuid():N}", "Academia de sesiones", null, null, null, null, null, null, null, null, null, null, null, null, null, null));
        var course = await SendAsync<CourseDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses", new CreateCourseRequest("SESION-DOCENTE", "Curso docente", null));
        var offering = await SendAsync<CourseOfferingDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/offerings", new CreateCourseOfferingRequest(teacher.Id, "Oferta docente", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 5, "Lunes 18:00"));
        var session = await SendAsync<ClassroomSessionDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions", new CreateClassroomSessionRequest(now.AddHours(1), now.AddHours(2)));
        var secondCourse = await SendAsync<CourseDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses", new CreateCourseRequest("SESION2", "Segundo curso docente", null));
        var secondOffering = await SendAsync<CourseOfferingDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses/{secondCourse.Id}/offerings", new CreateCourseOfferingRequest(teacher.Id, "Oferta docente cruzada", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 5, "Miércoles 18:00"));
        var ownerCourse = await SendAsync<CourseDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses", new CreateCourseRequest("SESION-PROP", "Curso dictado por propietario", null));
        var ownerOffering = await SendAsync<CourseOfferingDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses/{ownerCourse.Id}/offerings", new CreateCourseOfferingRequest(owner.Id, "Oferta del propietario", null, now.AddDays(-1), now.AddDays(1), 0m, 1, 5, "Viernes 18:00"));
        using var conflictingSession = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{secondOffering.Id}/classroom-sessions")
        {
            Content = JsonContent.Create(new CreateClassroomSessionRequest(now.AddHours(1).AddMinutes(30), now.AddHours(2).AddMinutes(30)))
        };
        conflictingSession.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, owner.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(conflictingSession)).StatusCode);

        using var teacherSessions = new HttpRequestMessage(HttpMethod.Get, "/api/v1/teaching/mine");
        teacherSessions.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        var listed = await _client.SendAsync(teacherSessions);
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        Assert.Contains(await listed.Content.ReadFromJsonAsync<TeacherClassroomSessionDto[]>() ?? [], item => item.Id == session.Id && item.OfferingName == "Oferta docente");

        using var teacherGroups = new HttpRequestMessage(HttpMethod.Get, "/api/v1/teaching/groups");
        teacherGroups.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        var grouped = await _client.SendAsync(teacherGroups);
        Assert.Equal(HttpStatusCode.OK, grouped.StatusCode);
        var assignedGroups = await grouped.Content.ReadFromJsonAsync<TeacherCourseGroupDto[]>() ?? [];
        Assert.Contains(assignedGroups, item => item.OfferingId == offering.Id && item.Sessions.Any(current => current.Id == session.Id));
        Assert.Contains(assignedGroups, item => item.OfferingId == secondOffering.Id && item.Sessions.Count == 0);

        using var ownerGroups = new HttpRequestMessage(HttpMethod.Get, "/api/v1/teaching/groups");
        ownerGroups.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, owner.Id));
        var ownerGrouped = await _client.SendAsync(ownerGroups);
        Assert.Equal(HttpStatusCode.OK, ownerGrouped.StatusCode);
        Assert.Contains(await ownerGrouped.Content.ReadFromJsonAsync<TeacherCourseGroupDto[]>() ?? [], item => item.OfferingId == ownerOffering.Id && item.CourseName == "Curso dictado por propietario");
    }

    [Fact]
    public async Task ClassroomMeetingProjections_HideAHistoricalUrlThatWasNotIssuedByTheConfiguredProvider()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"meeting-owner-{Guid.NewGuid():N}@local.test", "Propietario de aula", now);
        owner.AddRole(Chess.Domain.Identity.SystemRole.AcademyOwner, now);
        owner.AddRole(Chess.Domain.Identity.SystemRole.Teacher, now);
        var student = UserAccount.Create($"meeting-student-{Guid.NewGuid():N}@local.test", "Alumno de aula", now);
        student.AddRole(Chess.Domain.Identity.SystemRole.Student, now);
        var academy = Academy.Create($"MEETING-{Guid.NewGuid():N}", "Academia de salas", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"MEETING-C-{Guid.NewGuid():N}", "Curso de salas", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta de salas", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 8, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, 2, now);
        var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddHours(1), now.AddHours(2), "jitsi2.lexonlms.com");
        session.Open();
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
            db.Entry(session).Property(nameof(ClassroomSession.MeetingUrl)).CurrentValue = "https://untrusted.example.test/XT.Lexon.Session.C_aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa_S_bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
            await db.SaveChangesAsync();
        }

        async Task<T> GetAsync<T>(string path, Chess.Domain.Identity.SystemRole role, Guid userId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<T>())!;
        }

        var admin = await GetAsync<ClassroomSessionDto[]>($"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions", Chess.Domain.Identity.SystemRole.AcademyOwner, owner.Id);
        var teacher = await GetAsync<TeacherClassroomSessionDto[]>("/api/v1/teaching/mine", Chess.Domain.Identity.SystemRole.Teacher, owner.Id);
        var learning = await GetAsync<StudentEnrollmentDto[]>("/api/v1/learning/mine", Chess.Domain.Identity.SystemRole.Student, student.Id);

        Assert.Equal(string.Empty, Assert.Single(admin, item => item.Id == session.Id).MeetingUrl);
        Assert.Equal(string.Empty, Assert.Single(teacher, item => item.Id == session.Id).MeetingUrl);
        Assert.Equal(string.Empty, Assert.Single(Assert.Single(learning).Sessions, item => item.Id == session.Id).MeetingUrl);
    }

    [Fact]
    public async Task AcademyOwner_CannotPromoteAnArbitraryPlayerByAssigningThemAsTeacher()
    {
        var now = DateTimeOffset.UtcNow;
        var ownerId = Guid.NewGuid();
        var player = UserAccount.Create($"offering-player-{Guid.NewGuid():N}@local.test", "Jugador sin docencia", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(player);
            await db.SaveChangesAsync();
        }

        async Task<T> SendAsync<T>(HttpMethod method, string path, object body)
        {
            using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, ownerId));
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<T>())!;
        }

        var academy = await SendAsync<AcademyDto>(HttpMethod.Post, "/api/v1/admin/academies", new CreateAcademyRequest($"TEACHER-ROLE-{Guid.NewGuid():N}", "Academia de roles", null, null, null, null, null, null, null, null, null, null, null, null, null, null));
        var course = await SendAsync<CourseDto>(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses", new CreateCourseRequest("TEACHER-ROLE", "Curso de roles", null));
        using (var createOffering = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/offerings") { Content = JsonContent.Create(new CreateCourseOfferingRequest(player.Id, "Oferta restringida", null, now.AddDays(1), now.AddDays(2), 0m, 1, 10, null)) })
        {
            createOffering.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, ownerId));
            Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(createOffering)).StatusCode);
        }

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.DoesNotContain(await verificationDb.UserRoles.Where(item => item.UserId == player.Id).ToArrayAsync(), item => item.Role == SystemRole.Teacher);
        Assert.Empty(await verificationDb.CourseOfferings.Where(item => item.CourseId == course.Id).ToArrayAsync());
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == ownerId).ToArrayAsync(), item => item.Method == "POST" && item.Route == $"/api/v1/admin/academies/{academy.Id}/courses/{course.Id}/offerings" && item.StatusCode == StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task ClassroomStatusCommands_AreIdempotentAndOpenNotifiesStudentsOnlyOnce()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"classroom-idempotent-owner-{Guid.NewGuid():N}@local.test", "Propietario", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        owner.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"classroom-idempotent-student-{Guid.NewGuid():N}@local.test", "Estudiante", now);
        var exhaustedStudent = UserAccount.Create($"classroom-idempotent-exhausted-{Guid.NewGuid():N}@local.test", "Estudiante sin sesiones", now);
        var academy = Academy.Create($"IDEMP-{Guid.NewGuid():N}", "Academia idempotente", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"IDEMP-C-{Guid.NewGuid():N}", "Curso idempotente", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta idempotente", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 5, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, 2, now);
        var exhaustedEnrollment = Enrollment.Create(academy.Id, offering.Id, exhaustedStudent.Id, 0m, 2, now);
        exhaustedEnrollment.ConsumeSession();
        exhaustedEnrollment.ConsumeSession();
        var openable = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(5), now.AddHours(1), "meet.jit.si");
        var cancellable = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddHours(2), now.AddHours(3), "meet.jit.si");
        var teacherManaged = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddHours(4), now.AddHours(5), "meet.jit.si");
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student, exhaustedStudent); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.AddRange(enrollment, exhaustedEnrollment); db.ClassroomSessions.AddRange(openable, cancellable, teacherManaged);
            await db.SaveChangesAsync();
        }
        _factory.Services.GetRequiredService<RecordingNotificationPublisher>().Reset();
        var ownerToken = CreateToken(SystemRole.AcademyOwner, owner.Id);
        async Task<ClassroomSessionDto> AdminCommandAsync(Guid sessionId, string command)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{sessionId}/{command}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<ClassroomSessionDto>())!;
        }
        async Task<TeacherClassroomSessionDto> TeacherCommandAsync(Guid sessionId, string command)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{sessionId}/{command}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, owner.Id));
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<TeacherClassroomSessionDto>())!;
        }

        using (var removedOwnerOpenRoute = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{openable.Id}/open"))
        {
            removedOwnerOpenRoute.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ownerToken);
            Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(removedOwnerOpenRoute)).StatusCode);
        }
        Assert.Equal("Open", (await TeacherCommandAsync(openable.Id, "open")).Status);
        Assert.Equal("Open", (await TeacherCommandAsync(openable.Id, "open")).Status);
        Assert.Equal("Closed", (await TeacherCommandAsync(openable.Id, "close")).Status);
        Assert.Equal("Closed", (await TeacherCommandAsync(openable.Id, "close")).Status);
        Assert.Equal("Cancelled", (await AdminCommandAsync(cancellable.Id, "cancel")).Status);
        Assert.Equal("Cancelled", (await AdminCommandAsync(cancellable.Id, "cancel")).Status);
        Assert.Equal("Open", (await TeacherCommandAsync(teacherManaged.Id, "open")).Status);
        Assert.Equal("Open", (await TeacherCommandAsync(teacherManaged.Id, "open")).Status);
        Assert.Equal("Closed", (await TeacherCommandAsync(teacherManaged.Id, "close")).Status);
        Assert.Equal("Closed", (await TeacherCommandAsync(teacherManaged.Id, "close")).Status);

        Guid[] notificationIds;
        using (var verification = _factory.Services.CreateScope())
        {
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var classroomNotifications = await verificationDb.UserNotifications.Where(item => item.RecipientUserId == student.Id && item.Type == "classroom.open").ToArrayAsync();
            Assert.Equal(2, classroomNotifications.Length);
            Assert.All(classroomNotifications, notification =>
            {
                Assert.Equal("Marca tu asistencia", notification.Title);
                Assert.Equal("El docente ya inició la sesión. Confirma tu asistencia para ingresar al aula.", notification.Body);
                Assert.Equal($"/academias/aula/{enrollment.Id}", notification.TargetPath);
            });
            Assert.Empty(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == exhaustedStudent.Id && item.Type == "classroom.open").ToArrayAsync());
            Assert.Equal(2, await verificationDb.NotificationOutboxMessages.CountAsync(item => item.RecipientUserId == student.Id));
            Assert.Empty(await verificationDb.NotificationOutboxMessages.Where(item => item.RecipientUserId == exhaustedStudent.Id).ToArrayAsync());
            notificationIds = classroomNotifications.Select(item => item.Id).ToArray();
        }
        using (var dispatch = _factory.Services.CreateScope())
            Assert.True(await dispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>().DispatchBatchAsync(CancellationToken.None) >= 2);
        var delivered = _factory.Services.GetRequiredService<RecordingNotificationPublisher>().Messages.Where(item => notificationIds.Contains(item.Notification.Id)).ToArray();
        Assert.Equal(2, delivered.Length);
        Assert.All(delivered, item =>
        {
            Assert.Equal(student.Id, item.RecipientUserId);
            Assert.Equal($"/academias/aula/{enrollment.Id}", item.Notification.TargetPath);
        });

        using var auditVerification = _factory.Services.CreateScope();
        var auditDb = auditVerification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var statusAudit = await auditDb.AuditEvents.Where(item => item.ActorUserId == owner.Id).ToArrayAsync();
        Assert.Equal(2, statusAudit.Count(item => item.Route.EndsWith($"/{openable.Id}/open", StringComparison.Ordinal) && item.StatusCode == StatusCodes.Status200OK));
        Assert.Equal(2, statusAudit.Count(item => item.Route.EndsWith($"/{openable.Id}/close", StringComparison.Ordinal) && item.StatusCode == StatusCodes.Status200OK));
        Assert.Equal(2, statusAudit.Count(item => item.Route.EndsWith($"/{cancellable.Id}/cancel", StringComparison.Ordinal) && item.StatusCode == StatusCodes.Status200OK));
        Assert.Equal(2, statusAudit.Count(item => item.Route.EndsWith($"/{teacherManaged.Id}/open", StringComparison.Ordinal) && item.StatusCode == StatusCodes.Status200OK));
        Assert.Equal(2, statusAudit.Count(item => item.Route.EndsWith($"/{teacherManaged.Id}/close", StringComparison.Ordinal) && item.StatusCode == StatusCodes.Status200OK));
    }

    [Fact]
    public async Task AcademyOwner_SchedulesRecurringClassrooms_OnlyWithinTheOfferingPeriod()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"recurring-owner-{Guid.NewGuid():N}@local.test", "Responsable de agenda", now);
        var academy = Academy.Create($"RECUR-{Guid.NewGuid():N}", "Academia recurrente", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, "RECUR-COURSE", "Curso recurrente", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta recurrente", null, now.AddDays(1), now.AddDays(30), 0m, 3, 10, null);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }
        var token = CreateToken(SystemRole.AcademyOwner, owner.Id);
        using var recurring = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/recurring") { Content = JsonContent.Create(new CreateRecurringClassroomSessionsRequest(now.AddDays(2), now.AddDays(2).AddHours(1), 7, 3)) };
        recurring.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(recurring);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var sessions = await response.Content.ReadFromJsonAsync<ClassroomSessionDto[]>() ?? [];
        Assert.Equal(3, sessions.Length);
        Assert.Equal(now.AddDays(16), sessions[^1].StartsAtUtc);

        using var overCapacity = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions") { Content = JsonContent.Create(new CreateClassroomSessionRequest(now.AddDays(20), now.AddDays(20).AddHours(1))) };
        overCapacity.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(overCapacity)).StatusCode);

        using var cancel = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{sessions[0].Id}/cancel");
        cancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(cancel)).StatusCode);
        using var replacement = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions") { Content = JsonContent.Create(new CreateClassroomSessionRequest(now.AddDays(20), now.AddDays(20).AddHours(1))) };
        replacement.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(replacement)).StatusCode);

        using var outside = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions") { Content = JsonContent.Create(new CreateClassroomSessionRequest(now.AddDays(30), now.AddDays(30).AddHours(1))) };
        outside.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(outside)).StatusCode);

        var secondOffering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Serie fuera de vigencia", null, now.AddDays(1), now.AddDays(30), 0m, 4, 10, null);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.CourseOfferings.Add(secondOffering);
            await db.SaveChangesAsync();
        }
        using var overflowingSeries = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{secondOffering.Id}/classroom-sessions/recurring") { Content = JsonContent.Create(new CreateRecurringClassroomSessionsRequest(now.AddDays(25), now.AddDays(25).AddHours(1), 7, 2)) };
        overflowingSeries.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(overflowingSeries)).StatusCode);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.False(await db.ClassroomSessions.AnyAsync(item => item.OfferingId == secondOffering.Id));
        }
    }

    [Fact]
    public async Task ClassroomAccess_ExplainsInactiveAndExhaustedEnrollments_AndDoesNotConsumeFreeCourses()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"access-owner-{Guid.NewGuid():N}@local.test", "Docente acceso", now);
        var student = UserAccount.Create($"access-student-{Guid.NewGuid():N}@local.test", "Alumno acceso", now);
        var academy = Academy.Create($"ACCESS-{Guid.NewGuid():N}", "Academia acceso", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"ACCESS-{Guid.NewGuid():N}", "Curso acceso", null, now);
        var freeOffering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Curso gratuito", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 10, null);
        var exhaustedOffering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Curso agotado", null, now.AddDays(-1), now.AddDays(1), 10m, 1, 10, null);
        var pendingOffering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Curso pendiente", null, now.AddDays(-1), now.AddDays(1), 10m, 1, 10, null);
        var freeEnrollment = Enrollment.Create(academy.Id, freeOffering.Id, student.Id, 0m, 2, now);
        var exhaustedEnrollment = Enrollment.Create(academy.Id, exhaustedOffering.Id, student.Id, 10m, 1, now);
        exhaustedEnrollment.Activate(1);
        exhaustedEnrollment.ConsumeSession();
        var pendingEnrollment = Enrollment.Create(academy.Id, pendingOffering.Id, student.Id, 10m, 1, now);
        var freeSession = ClassroomSession.Create(academy.Id, freeOffering.Id, owner.Id, now.AddMinutes(-5), now.AddMinutes(55), "meet.jit.si");
        var exhaustedSession = ClassroomSession.Create(academy.Id, exhaustedOffering.Id, owner.Id, now.AddMinutes(-5), now.AddMinutes(55), "meet.jit.si");
        var pendingSession = ClassroomSession.Create(academy.Id, pendingOffering.Id, owner.Id, now.AddMinutes(-5), now.AddMinutes(55), "meet.jit.si");
        freeSession.Open(); exhaustedSession.Open(); pendingSession.Open();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.AddRange(freeOffering, exhaustedOffering, pendingOffering);
            db.Enrollments.AddRange(freeEnrollment, exhaustedEnrollment, pendingEnrollment);
            db.ClassroomSessions.AddRange(freeSession, exhaustedSession, pendingSession);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> JoinAsync(Guid sessionId)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{sessionId}/attendance/join");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            return await _client.SendAsync(request);
        }

        using var freeResponse = await JoinAsync(freeSession.Id);
        Assert.Equal(HttpStatusCode.OK, freeResponse.StatusCode);
        using var exhaustedResponse = await JoinAsync(exhaustedSession.Id);
        Assert.Equal(HttpStatusCode.Conflict, exhaustedResponse.StatusCode);
        Assert.Equal("enrollment.no_available_sessions", (await exhaustedResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        using var pendingResponse = await JoinAsync(pendingSession.Id);
        Assert.Equal(HttpStatusCode.Conflict, pendingResponse.StatusCode);
        Assert.Equal("learning.enrollment_not_active", (await pendingResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(2, (await verificationDb.Enrollments.SingleAsync(item => item.Id == freeEnrollment.Id)).AvailableSessions);
        Assert.Single(await verificationDb.ClassroomAttendances.Where(item => item.ClassroomSessionId == freeSession.Id && item.StudentUserId == student.Id).ToArrayAsync());
        Assert.Empty(await verificationDb.ClassroomAttendances.Where(item => item.ClassroomSessionId == exhaustedSession.Id || item.ClassroomSessionId == pendingSession.Id).ToArrayAsync());
    }

    [Fact]
    public async Task ClassroomAttendance_DependsOnTeacherOpening_NotOnScheduledTime()
    {
        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"open-anytime-teacher-{Guid.NewGuid():N}@local.test", "Docente horario libre", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"open-anytime-student-{Guid.NewGuid():N}@local.test", "Alumno horario libre", now);
        var academy = Academy.Create($"OPEN-ANYTIME-{Guid.NewGuid():N}", "Academia horario libre", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"OPEN-ANYTIME-{Guid.NewGuid():N}", "Curso horario libre", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Grupo horario libre", null, now.AddDays(-1), now.AddDays(2), 0m, 1, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, 1, now);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddDays(1), now.AddDays(1).AddHours(1), "meet.jit.si");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(teacher, student);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> JoinAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/attendance/join");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            return await _client.SendAsync(request);
        }

        using (var beforeOpen = await JoinAsync())
        {
            Assert.Equal(HttpStatusCode.Conflict, beforeOpen.StatusCode);
            Assert.Equal("attendance.classroom_not_open", (await beforeOpen.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        }

        using (var openRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/open"))
        {
            openRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            using var openResponse = await _client.SendAsync(openRequest);
            Assert.Equal(HttpStatusCode.OK, openResponse.StatusCode);
        }

        using var afterOpen = await JoinAsync();
        Assert.Equal(HttpStatusCode.OK, afterOpen.StatusCode);
        var attendance = (await afterOpen.Content.ReadFromJsonAsync<ClassroomAttendanceDto>())!;
        Assert.True(attendance.IsNewRegistration);
    }

    [Fact]
    public async Task TeacherStartingAClosedClassroom_CreatesANewExecutionAndPreservesHistory()
    {
        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"restart-classroom-teacher-{Guid.NewGuid():N}@local.test", "Docente nueva clase", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var academy = Academy.Create($"RESTART-CLASS-{Guid.NewGuid():N}", "Academia nueva clase", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"RESTART-CLASS-{Guid.NewGuid():N}", "Curso nueva clase", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Grupo nueva clase", null, now.AddDays(-1), now.AddDays(2), 0m, 2, 10, null);
        var closedSession = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddHours(-2), now.AddHours(-1), "meet.jit.si");
        closedSession.Open();
        closedSession.Close();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(teacher);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.ClassroomSessions.Add(closedSession);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{closedSession.Id}/open");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
        using var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var started = (await response.Content.ReadFromJsonAsync<TeacherClassroomSessionDto>())!;
        Assert.NotEqual(closedSession.Id, started.Id);
        Assert.Equal(ClassroomStatus.Open.ToString(), started.Status);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(ClassroomStatus.Closed, (await verificationDb.ClassroomSessions.SingleAsync(item => item.Id == closedSession.Id)).Status);
        Assert.Equal(ClassroomStatus.Open, (await verificationDb.ClassroomSessions.SingleAsync(item => item.Id == started.Id)).Status);
    }

    [Fact]
    public async Task PaidClassroomAttendance_ReplaysReturnOneAttendanceAndConsumeOneSession()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"paid-attendance-owner-{Guid.NewGuid():N}@local.test", "Docente", now);
        var student = UserAccount.Create($"paid-attendance-student-{Guid.NewGuid():N}@local.test", "Alumno", now);
        var academy = Academy.Create($"PAID-ATT-{Guid.NewGuid():N}", "Academia asistencia pagada", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PAID-ATT-{Guid.NewGuid():N}", "Curso pagado", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Grupo pagado", null, now.AddDays(-1), now.AddDays(1), 10m, 2, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 10m, 2, now);
        enrollment.Activate(2);
        var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-6), now.AddMinutes(54), "meet.jit.si");
        session.Open();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
        }

        async Task<ClassroomAttendanceDto> JoinAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/attendance/join");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<ClassroomAttendanceDto>())!;
        }

        var first = await JoinAsync();
        var replay = await JoinAsync();

        Assert.Equal(first.Id, replay.Id);
        Assert.True(first.IsNewRegistration);
        Assert.False(replay.IsNewRegistration);
        Assert.Equal(6, first.ArrivalMinutes);
        Assert.Equal(first.ArrivalMinutes, replay.ArrivalMinutes);
        Assert.Equal("Late", first.ArrivalStatus);
        Assert.Equal(first.ArrivalStatus, replay.ArrivalStatus);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.ClassroomAttendances.Where(item => item.ClassroomSessionId == session.Id && item.StudentUserId == student.Id).ToArrayAsync());
        Assert.Equal(1, (await verificationDb.Enrollments.SingleAsync(item => item.Id == enrollment.Id)).AvailableSessions);
    }

    [Fact]
    public async Task TeacherChat_AllowsMessagesWhileTheLegacyClassroomIsScheduled()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var teacher = UserAccount.Create($"scheduled-chat-{suffix}@local.test", "Docente programado", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var academy = Academy.Create($"SCHEDULED-CHAT-{suffix}", "Academia programada", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SCHEDULED-CHAT-C-{suffix}", "Curso programado", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Grupo programado", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 10, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddHours(1), now.AddHours(2), "meet.jit.si");
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(teacher);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/messages")
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("  Mensaje antes de iniciar.  "))
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = await response.Content.ReadFromJsonAsync<ClassroomMessageDto>();
        Assert.NotNull(message);
        Assert.Equal("Mensaje antes de iniciar.", message!.Body);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(ClassroomStatus.Scheduled, (await verificationDb.ClassroomSessions.SingleAsync(item => item.Id == session.Id)).Status);
        Assert.Single(await verificationDb.ClassroomMessages.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
    }

    [Fact]
    public async Task ClassroomChat_PersistsPublishesAndRejectsAnUnenrolledUser()
    {
        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"teacher-{Guid.NewGuid():N}@local.test", "Docente realtime", now);
        teacher.AddRole(Chess.Domain.Identity.SystemRole.Teacher, now);
        var foreignTeacher = UserAccount.Create($"foreign-teacher-{Guid.NewGuid():N}@local.test", "Docente ajeno", now);
        foreignTeacher.AddRole(Chess.Domain.Identity.SystemRole.Teacher, now);
        var student = UserAccount.Create($"student-{Guid.NewGuid():N}@local.test", "Alumno realtime", now);
        var foreignStudent = UserAccount.Create($"foreign-student-{Guid.NewGuid():N}@local.test", "Alumno ajeno", now);
        var academy = Academy.Create($"RT-{Guid.NewGuid():N}", "Academia realtime", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, "RT-CHAT", "Chat de aula", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta realtime", null, now.AddDays(-1), now.AddDays(30), 0m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, 3, now);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddHours(-1), now.AddHours(1), "meet.jit.si");
        var topic = PuzzleTopic.Create($"RT-TOPIC-{Guid.NewGuid():N}", "Tema de aula", null, 0, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"RT-PUZZLE-{Guid.NewGuid():N}", "Ejercicio de aula", null, 0, null, "e2e4", "e2e4", "e2e4", "e2e4", "Training", null, PublicationStatus.Active, now);
        var assignment = ClassroomAssignment.Create(session.Id, puzzle.Id, null, 2);
        session.Open();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(teacher, foreignTeacher, student, foreignStudent);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.ClassroomSessions.Add(session);
            db.PuzzleTopics.Add(topic);
            db.Puzzles.Add(puzzle);
            db.ClassroomAssignments.Add(assignment);
            await db.SaveChangesAsync();
        }
        var published = _factory.Services.GetRequiredService<RecordingClassroomRealtimePublisher>();
        published.Reset();

        var studentCommandId = Guid.NewGuid();
        using var studentSend = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/messages")
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("  Hola, docente.  ", studentCommandId))
        };
        studentSend.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        var sent = await _client.SendAsync(studentSend);
        Assert.True(sent.IsSuccessStatusCode, await sent.Content.ReadAsStringAsync());
        var message = await sent.Content.ReadFromJsonAsync<ClassroomMessageDto>();
        Assert.NotNull(message);
        Assert.Equal("Hola, docente.", message!.Body);
        Assert.True(published.Messages.TryDequeue(out var publishedMessage));
        Assert.Equal(message.Id, publishedMessage.Id);
        Assert.Equal(student.Id, publishedMessage.SenderUserId);

        using var studentReplay = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/messages")
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("  Hola, docente.  ", studentCommandId))
        };
        studentReplay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        var replay = await _client.SendAsync(studentReplay);
        Assert.True(replay.IsSuccessStatusCode, await replay.Content.ReadAsStringAsync());
        Assert.Equal(message.Id, (await replay.Content.ReadFromJsonAsync<ClassroomMessageDto>())!.Id);
        Assert.False(published.Messages.TryDequeue(out _));

        using var teacherList = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/messages");
        teacherList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        var listed = await _client.SendAsync(teacherList);
        Assert.True(listed.IsSuccessStatusCode, await listed.Content.ReadAsStringAsync());
        Assert.Contains(await listed.Content.ReadFromJsonAsync<ClassroomMessageDto[]>() ?? [], item => item.Id == message.Id && item.SenderName == "Alumno realtime");

        using var teacherSend = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/messages")
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("  Hola, alumno.  "))
        };
        teacherSend.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        var teacherSent = await _client.SendAsync(teacherSend);
        Assert.True(teacherSent.IsSuccessStatusCode, await teacherSent.Content.ReadAsStringAsync());
        var teacherMessage = await teacherSent.Content.ReadFromJsonAsync<ClassroomMessageDto>();
        Assert.NotNull(teacherMessage);
        Assert.Equal("Hola, alumno.", teacherMessage!.Body);
        Assert.Equal(teacher.Id, teacherMessage.SenderUserId);
        Assert.True(published.Messages.TryDequeue(out var publishedTeacherMessage));
        Assert.Equal(teacherMessage.Id, publishedTeacherMessage.Id);

        using var outsiderRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/messages");
        outsiderRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(outsiderRead)).StatusCode);

        using var foreignTeacherRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/messages");
        foreignTeacherRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, foreignTeacher.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignTeacherRead)).StatusCode);

        var foreignRequests = new HttpRequestMessage[]
        {
            new(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/board"),
            new(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/board/annotations"),
            new(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/students"),
            new(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/attendance"),
            new(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/assignments"),
            new(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/available-puzzles?difficulty=Normal"),
            new(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/open"),
            new(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/close"),
            new(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/synchronize"),
            new(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/attendance/{student.Id}"),
            new(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/moves") { Content = JsonContent.Create(new MakeClassroomBoardMoveRequest("e2", "e4", null, 0)) },
            new(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/annotations") { Content = JsonContent.Create(new CreateClassroomBoardAnnotationRequest("Square", "e4", null, "yellow", 0)) },
            new(HttpMethod.Delete, $"/api/v1/teaching/sessions/{session.Id}/board/annotations/{Guid.NewGuid()}?expectedRevision=0"),
            new(HttpMethod.Delete, $"/api/v1/teaching/sessions/{session.Id}/board/annotations?expectedRevision=0"),
            new(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/messages") { Content = JsonContent.Create(new SendClassroomMessageRequest("No debe persistir")) },
            new(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/assignments") { Content = JsonContent.Create(new CreateClassroomAssignmentRequest(Guid.NewGuid(), null, 1)) },
            new(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/assignments/{assignment.Id}/attempts"),
            new(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/assignments/{assignment.Id}/attempts/{Guid.NewGuid()}/feedback") { Content = JsonContent.Create(new UpdateClassroomAssignmentAttemptFeedbackRequest("No debe persistir", null)) }
        };
        foreach (var foreignRequest in foreignRequests)
        {
            using (foreignRequest)
            {
                foreignRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, foreignTeacher.Id));
                var response = await _client.SendAsync(foreignRequest);
                Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{foreignRequest.RequestUri}: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
            }
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(ClassroomStatus.Open, (await db.ClassroomSessions.SingleAsync(item => item.Id == session.Id)).Status);
            Assert.Empty(await db.ClassroomAttendances.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            Assert.Single(await db.ClassroomAssignments.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            Assert.Equal(2, await db.ClassroomMessages.CountAsync(item => item.ClassroomSessionId == session.Id));
        }

        var foreignStudentRequests = new HttpRequestMessage[]
        {
            new(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board"),
            new(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board/annotations"),
            new(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/attendance/join"),
            new(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/attendance/leave"),
            new(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/messages"),
            new(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/messages") { Content = JsonContent.Create(new SendClassroomMessageRequest("No debe persistir")) },
            new(HttpMethod.Post, $"/api/v1/learning/assignments/{assignment.Id}/attempts") { Content = JsonContent.Create(new SubmitClassroomAssignmentAttemptRequest("e2e4")) },
            new(HttpMethod.Post, $"/api/v1/learning/assignments/{assignment.Id}/progress/moves") { Content = JsonContent.Create(new SaveClassroomAssignmentProgressMoveRequest("e2", "e4", null, 0)) },
            new(HttpMethod.Post, $"/api/v1/learning/assignments/{assignment.Id}/progress/reset")
        };
        foreach (var foreignRequest in foreignStudentRequests)
        {
            using (foreignRequest)
            {
                foreignRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, foreignStudent.Id));
                Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignRequest)).StatusCode);
            }
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Empty(await db.ClassroomAttendances.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            Assert.Empty(await db.ClassroomAssignmentAttempts.Where(item => item.ClassroomAssignmentId == assignment.Id).ToArrayAsync());
            Assert.Empty(await db.ClassroomAssignmentProgresses.Where(item => item.ClassroomAssignmentId == assignment.Id).ToArrayAsync());
            Assert.Equal(2, await db.ClassroomMessages.CountAsync(item => item.ClassroomSessionId == session.Id));
            Assert.Empty(await db.ClassroomBoardAnnotations.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            // AuditWriteFilter intentionally records authenticated writes, while denied reads are covered by their 404 responses above.
            Assert.Contains(await db.AuditEvents.Where(item => item.ActorUserId == teacher.Id).ToArrayAsync(), item => item.Route.EndsWith($"/sessions/{session.Id}/messages", StringComparison.Ordinal) && item.Method == "POST" && item.StatusCode == StatusCodes.Status200OK);
            Assert.Equal(19, await db.AuditEvents.CountAsync(item => item.ActorUserId == foreignTeacher.Id && item.StatusCode == StatusCodes.Status404NotFound));
            Assert.Equal(6, await db.AuditEvents.CountAsync(item => item.ActorUserId == foreignStudent.Id && item.StatusCode == StatusCodes.Status404NotFound));
        }

        using (var joinBeforeClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/attendance/join"))
        {
            joinBeforeClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(joinBeforeClose)).StatusCode);
        }

        using var closeClassroom = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/close");
        closeClassroom.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(closeClassroom)).StatusCode);
        Assert.True(published.StatusChanges.TryDequeue(out var closedStatus));
        Assert.Equal(session.Id, closedStatus.ClassroomSessionId);
        Assert.Equal("Closed", closedStatus.Status);
        Assert.False(published.StatusChanges.TryDequeue(out _));

        using var teacherSendAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/messages")
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("No debe enviarse después del cierre."))
        };
        teacherSendAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(teacherSendAfterClose)).StatusCode);

        using var studentSendAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/messages")
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("No debe enviarse después del cierre."))
        };
        studentSendAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(studentSendAfterClose)).StatusCode);

        using var ownerSendAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/messages")
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("No debe enviarse después del cierre."))
        };
        ownerSendAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, teacher.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(ownerSendAfterClose)).StatusCode);

        using var teacherAttendanceAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/attendance/{student.Id}");
        teacherAttendanceAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(teacherAttendanceAfterClose)).StatusCode);

        using var ownerAttendanceAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/attendance/{student.Id}");
        ownerAttendanceAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, teacher.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(ownerAttendanceAfterClose)).StatusCode);

        using var teacherAssignmentAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/assignments")
        {
            Content = JsonContent.Create(new CreateClassroomAssignmentRequest(puzzle.Id, null, 1))
        };
        teacherAssignmentAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(teacherAssignmentAfterClose)).StatusCode);

        using var ownerAssignmentAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/assignments")
        {
            Content = JsonContent.Create(new CreateClassroomAssignmentRequest(puzzle.Id, null, 1))
        };
        ownerAssignmentAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, teacher.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(ownerAssignmentAfterClose)).StatusCode);

        using var studentAttendanceAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/attendance/join");
        studentAttendanceAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(studentAttendanceAfterClose)).StatusCode);

        using var teacherBoardMoveAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/moves")
        {
            Content = JsonContent.Create(new MakeClassroomBoardMoveRequest("e2", "e4", null, 0))
        };
        teacherBoardMoveAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Teacher, teacher.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(teacherBoardMoveAfterClose)).StatusCode);

        using var studentAttemptAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/assignments/{assignment.Id}/attempts")
        {
            Content = JsonContent.Create(new SubmitClassroomAssignmentAttemptRequest("e2e4"))
        };
        studentAttemptAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(studentAttemptAfterClose)).StatusCode);

        using var studentProgressAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/assignments/{assignment.Id}/progress/moves")
        {
            Content = JsonContent.Create(new SaveClassroomAssignmentProgressMoveRequest("e2", "e4", null, 0))
        };
        studentProgressAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(studentProgressAfterClose)).StatusCode);

        using var studentResetAfterClose = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/assignments/{assignment.Id}/progress/reset");
        studentResetAfterClose.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(studentResetAfterClose)).StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(ClassroomStatus.Closed, (await db.ClassroomSessions.SingleAsync(item => item.Id == session.Id)).Status);
            Assert.Equal(2, await db.ClassroomMessages.CountAsync(item => item.ClassroomSessionId == session.Id));
            var closedAttendance = Assert.Single(await db.ClassroomAttendances.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            Assert.NotNull(closedAttendance.LeftAtUtc);
            Assert.Equal(3, (await db.Enrollments.SingleAsync(item => item.Id == enrollment.Id)).AvailableSessions);
            Assert.Empty(await db.ClassroomAssignmentAttempts.Where(item => item.ClassroomAssignmentId == assignment.Id).ToArrayAsync());
            Assert.Empty(await db.ClassroomAssignmentProgresses.Where(item => item.ClassroomAssignmentId == assignment.Id).ToArrayAsync());
        }
    }


    [Fact]
    public async Task TournamentSpectator_OnlyExposesAGameLinkedToAPublicTournament()
    {
        var now = DateTimeOffset.UtcNow;
        var initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var suffix = Guid.NewGuid().ToString("N");
        var white = UserAccount.Create($"white-{suffix}@local.test", "Espectador Blancas", now);
        var black = UserAccount.Create($"black-{suffix}@local.test", "Espectador Negras", now);
        var publicTournament = Tournament.Create($"PUB-{suffix}", "Torneo público", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 1, 0, 3500, 2, 2, "Public");
        publicTournament.Start();
        publicTournament.Finish();
        var privateTournament = Tournament.Create($"PRI-{suffix}", "Torneo privado", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 1, 0, 3500, 2, 2, "Private");
        var publicRound = TournamentRound.Create(publicTournament.Id, 1, now);
        var privateRound = TournamentRound.Create(privateTournament.Id, 1, now);
        var publicGame = Game.Create(white.Id, black.Id, "standard", "10+0", 600000, initialFen, now);
        var privateGame = Game.Create(white.Id, black.Id, "standard", "10+0", 600000, initialFen, now);
        var unlinkedGame = Game.Create(white.Id, black.Id, "standard", "10+0", 600000, initialFen, now);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            db.Tournaments.AddRange(publicTournament, privateTournament);
            db.TournamentRounds.AddRange(publicRound, privateRound);
            db.Games.AddRange(publicGame, privateGame, unlinkedGame);
            db.TournamentPairings.AddRange(
                TournamentPairing.Create(publicTournament.Id, publicRound.Id, white.Id, black.Id, publicGame.Id, now),
                TournamentPairing.Create(privateTournament.Id, privateRound.Id, white.Id, black.Id, privateGame.Id, now));
            await db.SaveChangesAsync();
        }

        var allowed = await _client.GetAsync($"/api/v1/public/tournaments/{publicTournament.Id}/games/{publicGame.Id}");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        var spectator = await allowed.Content.ReadFromJsonAsync<TournamentSpectatorGameDto>();
        Assert.NotNull(spectator);
        Assert.Equal(publicGame.Id, spectator!.Id);
        Assert.Equal("Espectador Blancas", spectator.WhiteName);
        Assert.Equal("Espectador Negras", spectator.BlackName);

        var privateResponse = await _client.GetAsync($"/api/v1/public/tournaments/{privateTournament.Id}/games/{privateGame.Id}");
        Assert.Equal(HttpStatusCode.NotFound, privateResponse.StatusCode);

        var unlinkedResponse = await _client.GetAsync($"/api/v1/public/tournaments/{publicTournament.Id}/games/{unlinkedGame.Id}");
        Assert.Equal(HttpStatusCode.NotFound, unlinkedResponse.StatusCode);
    }

    [Fact]
    public async Task TournamentRegistration_IsIdempotentKeepsHistoricalCapacityAndReactivatesTheSameParticipant()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var tournament = Tournament.Create($"REG-{suffix}", "Torneo de inscripción", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3500, 2, 2, "Public", minimumGames: 0);
        var first = UserAccount.Create($"registration-first-{suffix}@local.test", "Registration first", now);
        var second = UserAccount.Create($"registration-second-{suffix}@local.test", "Registration second", now);
        var third = UserAccount.Create($"registration-third-{suffix}@local.test", "Registration third", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.Add(tournament); db.Users.AddRange(first, second, third);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> RegisterAsync(UserAccount user)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/registrations/me");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            return await _client.SendAsync(request);
        }

        async Task<TournamentRegistrationStatusDto> RegistrationStatusAsync(UserAccount user)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}/registrations/me");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<TournamentRegistrationStatusDto>())!;
        }

        var eligible = await RegistrationStatusAsync(first);
        Assert.True(eligible.CanRegister);
        Assert.False(eligible.IsRegistered);
        Assert.Equal(PlayerRating.InitialRating, eligible.PlayerRating);

        var firstRegistration = await RegisterAsync(first);
        Assert.Equal(HttpStatusCode.OK, firstRegistration.StatusCode);
        var firstResult = (await firstRegistration.Content.ReadFromJsonAsync<TournamentRegistrationDto>())!;
        Assert.Equal(1, firstResult.RegisteredPlayers);

        var alreadyRegistered = await RegistrationStatusAsync(first);
        Assert.True(alreadyRegistered.IsRegistered);
        Assert.False(alreadyRegistered.CanRegister);
        Assert.Equal("tournament.already_registered", alreadyRegistered.ReasonCode);

        var retry = await RegisterAsync(first);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        var retryResult = (await retry.Content.ReadFromJsonAsync<TournamentRegistrationDto>())!;
        Assert.Equal(firstResult.ParticipantId, retryResult.ParticipantId);
        Assert.Equal(1, retryResult.RegisteredPlayers);

        var secondRegistration = await RegisterAsync(second);
        Assert.Equal(HttpStatusCode.OK, secondRegistration.StatusCode);
        Assert.Equal(2, (await secondRegistration.Content.ReadFromJsonAsync<TournamentRegistrationDto>())!.RegisteredPlayers);

        var full = await RegistrationStatusAsync(third);
        Assert.False(full.CanRegister);
        Assert.Equal("tournament.full", full.ReasonCode);

        Assert.Equal(HttpStatusCode.Conflict, (await RegisterAsync(third)).StatusCode);

        async Task<HttpResponseMessage> WithdrawAsync(UserAccount user)
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/tournaments/{tournament.Id}/registrations/me");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            return await _client.SendAsync(request);
        }

        var withdrawal = await WithdrawAsync(first);
        Assert.Equal(HttpStatusCode.OK, withdrawal.StatusCode);
        Assert.Equal(2, (await withdrawal.Content.ReadFromJsonAsync<TournamentRegistrationDto>())!.RegisteredPlayers);

        var replayedWithdrawal = await WithdrawAsync(first);
        Assert.Equal(HttpStatusCode.OK, replayedWithdrawal.StatusCode);
        Assert.Equal(2, (await replayedWithdrawal.Content.ReadFromJsonAsync<TournamentRegistrationDto>())!.RegisteredPlayers);

        var archived = await RegistrationStatusAsync(first);
        Assert.False(archived.IsRegistered);
        Assert.True(archived.CanRegister);

        Assert.Equal(HttpStatusCode.Conflict, (await RegisterAsync(third)).StatusCode);

        var reactivated = await RegisterAsync(first);
        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
        var reactivatedResult = (await reactivated.Content.ReadFromJsonAsync<TournamentRegistrationDto>())!;
        Assert.Equal(firstResult.ParticipantId, reactivatedResult.ParticipantId);
        Assert.Equal(2, reactivatedResult.RegisteredPlayers);
    }

    [Fact]
    public async Task TournamentRegistration_BlocksAnotherActiveTournamentOnTheSameBusinessDayAndAllowsAnotherDay()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var tournamentDayUtc = new DateTimeOffset(now.UtcDateTime.Date.AddDays(2), TimeSpan.Zero);
        var firstTournament = Tournament.Create($"SAME-DAY-A-{suffix}", "Primer torneo del día", tournamentDayUtc.AddHours(22), tournamentDayUtc.AddHours(23), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3500, 2, 20, "Public", minimumGames: 0);
        var sameDayTournament = Tournament.Create($"SAME-DAY-B-{suffix}", "Segundo torneo del día", tournamentDayUtc.AddDays(1).AddHours(2), tournamentDayUtc.AddDays(1).AddHours(4), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3500, 2, 20, "Public", minimumGames: 0);
        var anotherDayTournament = Tournament.Create($"NEXT-DAY-{suffix}", "Torneo del día siguiente", tournamentDayUtc.AddDays(1).AddHours(6), tournamentDayUtc.AddDays(1).AddHours(10), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3500, 2, 20, "Public", minimumGames: 0);
        var player = UserAccount.Create($"same-day-{suffix}@local.test", "Same day player", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.AddRange(firstTournament, sameDayTournament, anotherDayTournament);
            db.Users.Add(player);
            db.TournamentParticipants.Add(TournamentParticipant.Create(firstTournament.Id, player.Id));
            await db.SaveChangesAsync();
        }

        using var statusRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/tournaments/{sameDayTournament.Id}/registrations/me");
        statusRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var statusResponse = await _client.SendAsync(statusRequest);
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        var status = (await statusResponse.Content.ReadFromJsonAsync<TournamentRegistrationStatusDto>())!;
        Assert.False(status.CanRegister);
        Assert.Equal("tournament.same_day_conflict", status.ReasonCode);
        Assert.Equal(firstTournament.Code, status.ConflictingTournamentCode);
        Assert.Contains(firstTournament.Code, status.ReasonDetail, StringComparison.Ordinal);

        using var blockedRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/tournaments/{sameDayTournament.Id}/registrations/me");
        blockedRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var blockedResponse = await _client.SendAsync(blockedRequest);
        Assert.Equal(HttpStatusCode.Conflict, blockedResponse.StatusCode);
        Assert.Contains("tournament.same_day_conflict", await blockedResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        using var allowedRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/tournaments/{anotherDayTournament.Id}/registrations/me");
        allowedRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(allowedRequest)).StatusCode);
    }

    [Fact]
    public async Task TournamentRegistration_EnforcesTheConfiguredMinimumCompletedGames()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var tournament = Tournament.Create($"MIN-GAMES-{suffix}", "Torneo con experiencia mínima", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3500, 2, 20, "Public", minimumGames: 1);
        var player = UserAccount.Create($"minimum-games-{suffix}@local.test", "Minimum games player", now);
        var opponent = UserAccount.Create($"minimum-games-opponent-{suffix}@local.test", "Minimum games opponent", now);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.Add(tournament);
            db.Users.AddRange(player, opponent);
            await db.SaveChangesAsync();
        }

        using var initialStatusRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}/registrations/me");
        initialStatusRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var initialStatusResponse = await _client.SendAsync(initialStatusRequest);
        var initialStatus = (await initialStatusResponse.Content.ReadFromJsonAsync<TournamentRegistrationStatusDto>())!;
        Assert.False(initialStatus.CanRegister);
        Assert.Equal("tournament.minimum_games_not_met", initialStatus.ReasonCode);
        Assert.Equal(0, initialStatus.CompletedGames);
        Assert.Equal(1, initialStatus.MinimumGames);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var completedGame = Game.Create(player.Id, opponent.Id, "standard", "10+0", 600_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
            completedGame.Resign(opponent.Id, now.AddMinutes(1));
            db.Games.Add(completedGame);
            await db.SaveChangesAsync();
        }

        using var registrationRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/registrations/me");
        registrationRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var registrationResponse = await _client.SendAsync(registrationRequest);
        Assert.Equal(HttpStatusCode.OK, registrationResponse.StatusCode);
    }

    [Fact]
    public async Task TournamentRegistration_AcceptsTheInclusiveEloBoundaryAndExplainsAnOutOfRangeRating()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var tournament = Tournament.Create($"ELO-{suffix}", "Torneo con límite Elo", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 3, PlayerRating.InitialRating, PlayerRating.InitialRating, 2, 20, "Public", minimumGames: 0);
        var boundaryPlayer = UserAccount.Create($"elo-boundary-{suffix}@local.test", "Elo boundary player", now);
        var outOfRangePlayer = UserAccount.Create($"elo-out-{suffix}@local.test", "Elo out player", now);
        var outOfRangeRating = PlayerRating.Create(outOfRangePlayer.Id, now);
        outOfRangeRating.ApplyResult(PlayerRating.InitialRating, 1m, now.AddSeconds(1));
        Assert.True(outOfRangeRating.Rating > PlayerRating.InitialRating);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.Add(tournament);
            db.Users.AddRange(boundaryPlayer, outOfRangePlayer);
            db.PlayerRatings.Add(outOfRangeRating);
            await db.SaveChangesAsync();
        }

        async Task<TournamentRegistrationStatusDto> StatusAsync(Guid userId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}/registrations/me");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, userId));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<TournamentRegistrationStatusDto>())!;
        }

        Assert.True((await StatusAsync(boundaryPlayer.Id)).CanRegister);
        var rejected = await StatusAsync(outOfRangePlayer.Id);
        Assert.False(rejected.CanRegister);
        Assert.Equal("tournament.rating_ineligible", rejected.ReasonCode);
        Assert.Contains(outOfRangeRating.Rating.ToString(System.Globalization.CultureInfo.InvariantCulture), rejected.ReasonDetail, StringComparison.Ordinal);
        Assert.Contains(PlayerRating.InitialRating.ToString(System.Globalization.CultureInfo.InvariantCulture), rejected.ReasonDetail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TournamentRegistration_UsesTheRatingPoolOfTheTournamentPace()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var tournament = Tournament.Create($"RAPID-ELO-{suffix}", "Torneo rapid contextual", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 3, 1450, 1550, 2, 20, "Public", minimumGames: 0);
        var eligible = UserAccount.Create($"rapid-eligible-{suffix}@local.test", "Rapid eligible", now);
        var blocked = UserAccount.Create($"rapid-blocked-{suffix}@local.test", "Rapid blocked", now);
        var eligibleRapid = PlayerRatingContext.Create(eligible.Id, RatingContextPolicy.Rapid, 1500, 120, .06m, now);
        var blockedRapid = PlayerRatingContext.Create(blocked.Id, RatingContextPolicy.Rapid, 1700, 120, .06m, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.Add(tournament);
            db.Users.AddRange(eligible, blocked);
            db.PlayerRatingContexts.AddRange(eligibleRapid, blockedRapid);
            await db.SaveChangesAsync();
        }

        async Task<TournamentRegistrationStatusDto> StatusAsync(UserAccount user)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/tournaments/{tournament.Id}/registrations/me");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<TournamentRegistrationStatusDto>())!;
        }

        var eligibleStatus = await StatusAsync(eligible);
        var blockedStatus = await StatusAsync(blocked);
        Assert.True(eligibleStatus.CanRegister);
        Assert.Equal(1500, eligibleStatus.PlayerRating);
        Assert.False(blockedStatus.CanRegister);
        Assert.Equal(1700, blockedStatus.PlayerRating);
        Assert.Equal("tournament.rating_ineligible", blockedStatus.ReasonCode);
    }

    [Fact]
    public async Task TournamentRating_UsesExactTournamentSecondsAtALegacyPoolBoundary()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"rating-boundary-admin-{suffix}@local.test", "Rating boundary admin", now);
        var white = UserAccount.Create($"rating-boundary-white-{suffix}@local.test", "Rating boundary white", now);
        var black = UserAccount.Create($"rating-boundary-black-{suffix}@local.test", "Rating boundary black", now);
        var tournament = Tournament.Create($"RATING-179-{suffix}", "Torneo frontera 179", now.AddMinutes(-1), now.AddDays(1), "Swiss", "Standard", "Standard", 179, 0, 1, 0, 3500, 2, 2, "Public");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, white, black);
            db.Tournaments.Add(tournament);
            db.TournamentParticipants.AddRange(TournamentParticipant.Create(tournament.Id, white.Id), TournamentParticipant.Create(tournament.Id, black.Id));
            await db.SaveChangesAsync();
        }

        using var start = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/start");
        start.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var startResponse = await _client.SendAsync(start);
        Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);
        var round = (await startResponse.Content.ReadFromJsonAsync<TournamentRoundDto>())!;
        var pairing = Assert.Single(round.Pairings);
        var gameId = Assert.IsType<Guid>(pairing.GameId);

        using (var resumeScope = _factory.Services.CreateScope())
        {
            var resumeDb = resumeScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var tournamentGame = await resumeDb.Games.SingleAsync(item => item.Id == gameId);
            Assert.True(tournamentGame.IsClockPaused);
            tournamentGame.ResumeClock(DateTimeOffset.UtcNow);
            await resumeDb.SaveChangesAsync();
        }

        using var resign = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{gameId}/resign");
        resign.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, pairing.WhiteUserId));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(resign)).StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var playerIds = new[] { white.Id, black.Id };
        Assert.Equal(2, await verificationDb.PlayerRatingContexts.CountAsync(item => playerIds.Contains(item.UserId) && item.TypeCode == RatingContextPolicy.Bullet));
        Assert.Empty(await verificationDb.PlayerRatingContexts.Where(item => playerIds.Contains(item.UserId) && item.TypeCode == RatingContextPolicy.Blitz).ToArrayAsync());
    }

    [Fact]
    public async Task TournamentStart_IsAdministratorOnlyAndCreatesOneIdempotentPublicRound()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"tournament-admin-{suffix}@local.test", "Tournament administrator", now);
        var white = UserAccount.Create($"tournament-round-white-{suffix}@local.test", "Round white", now);
        var black = UserAccount.Create($"tournament-round-black-{suffix}@local.test", "Round black", now);
        var withdrawn = UserAccount.Create($"tournament-round-withdrawn-{suffix}@local.test", "Round withdrawn", now);
        var tournament = Tournament.Create($"ROUND-{suffix}", "Torneo de rondas", now.AddMinutes(-1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 2, 0, 3500, 3, 3, "Public");
        var arena = Tournament.Create($"ARENA-{suffix}", "Arena pendiente", now.AddMinutes(-1), now.AddDays(1), "Arena", "Standard", "Standard", 600, 0, 2, 0, 3500, 2, 2, "Public");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, white, black, withdrawn);
            db.Tournaments.AddRange(tournament, arena);
            db.TournamentParticipants.AddRange(TournamentParticipant.Create(tournament.Id, white.Id), TournamentParticipant.Create(tournament.Id, black.Id));
            var withdrawnRegistration = TournamentParticipant.Create(tournament.Id, withdrawn.Id);
            withdrawnRegistration.Withdraw();
            db.TournamentParticipants.Add(withdrawnRegistration);
            db.TournamentParticipants.AddRange(TournamentParticipant.Create(arena.Id, white.Id), TournamentParticipant.Create(arena.Id, black.Id));
            await db.SaveChangesAsync();
        }

        using var playerStart = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/start");
        playerStart.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(playerStart)).StatusCode);

        using var arenaStart = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{arena.Id}/start");
        arenaStart.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var arenaResponse = await _client.SendAsync(arenaStart);
        Assert.Equal(HttpStatusCode.BadRequest, arenaResponse.StatusCode);
        Assert.Contains("tournament.unsupported_type", await arenaResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        async Task<TournamentRoundDto> StartAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/start");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<TournamentRoundDto>())!;
        }

        var started = await StartAsync();
        var retried = await StartAsync();
        Assert.Equal(started.Id, retried.Id);
        using var pairAgain = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/pair");
        pairAgain.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var pairAgainResponse = await _client.SendAsync(pairAgain);
        Assert.Equal(HttpStatusCode.OK, pairAgainResponse.StatusCode);
        var recoveredCommand = (await pairAgainResponse.Content.ReadFromJsonAsync<TournamentPairingCommandDto>())!;
        Assert.Equal(started.Id, recoveredCommand.Round.Id);
        Assert.False(recoveredCommand.CreatedNewRound);
        Assert.Equal("RondaActivaRecuperada", recoveredCommand.Outcome);
        var pairing = Assert.Single(started.Pairings);
        Assert.NotNull(pairing.GameId);
        Assert.False(pairing.IsCompleted);

        var beforeLobby = await _client.GetFromJsonAsync<TournamentLiveStateDto>($"/api/v1/public/tournaments/{tournament.Id}/live");
        Assert.NotNull(beforeLobby);
        Assert.Empty(beforeLobby!.Games);
        Assert.All(beforeLobby.Players.Where(item => item.UserId == white.Id || item.UserId == black.Id), item => Assert.Equal("Registered", item.Status));

        async Task<TournamentLiveStateDto> HeartbeatAsync(UserAccount player)
        {
            using var heartbeat = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/tournaments/{tournament.Id}/lobby/heartbeat");
            heartbeat.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
            var response = await _client.SendAsync(heartbeat);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<TournamentLiveStateDto>())!;
        }

        var waitingForOpponent = await HeartbeatAsync(white);
        Assert.Empty(waitingForOpponent.Games);
        Assert.Equal("Lobby", waitingForOpponent.Players.Single(item => item.UserId == white.Id).Status);
        Assert.Equal("Registered", waitingForOpponent.Players.Single(item => item.UserId == black.Id).Status);

        var bothReady = await HeartbeatAsync(black);
        Assert.Single(bothReady.Games);
        Assert.Equal("Playing", bothReady.Players.Single(item => item.UserId == white.Id).Status);
        Assert.Equal("Playing", bothReady.Players.Single(item => item.UserId == black.Id).Status);

        var current = await _client.GetAsync($"/api/v1/public/tournaments/{tournament.Id}/rounds/current");
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        Assert.Equal(started.Id, (await current.Content.ReadFromJsonAsync<TournamentRoundDto>())!.Id);
        var standings = await _client.GetFromJsonAsync<TournamentStandingDto[]>($"/api/v1/public/tournaments/{tournament.Id}/standings");
        Assert.NotNull(standings);
        Assert.Equal(2, standings!.Length);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
        Assert.Single(await verificationDb.TournamentPairings.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
        Assert.True(await verificationDb.Games.Where(item => item.Id == pairing.GameId).Select(item => item.IsClockPaused).SingleAsync());
        Assert.Equal(TournamentStatus.Scheduled, await verificationDb.Tournaments.Where(item => item.Id == arena.Id).Select(item => item.Status).SingleAsync());
        Assert.Empty(await verificationDb.TournamentRounds.Where(item => item.TournamentId == arena.Id).ToArrayAsync());
    }

    [Fact]
    public async Task ArenaLobby_StartsSeparatelyMatchesRegisteredPlayersAndSettlesWithoutSwissRounds()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"arena-admin-{suffix}@local.test", "Arena administrator", now);
        var first = UserAccount.Create($"arena-first-{suffix}@local.test", "Arena first", now);
        var second = UserAccount.Create($"arena-second-{suffix}@local.test", "Arena second", now);
        var outsider = UserAccount.Create($"arena-outsider-{suffix}@local.test", "Arena outsider", now);
        const string arenaInitialFen = "4k3/8/8/8/8/8/8/4K3 w - - 0 1";
        var arena = Tournament.Create($"ARENA-{suffix}", "Arena continua", now.AddMinutes(-1), now.AddHours(1), "Arena", "Standard", "Handicap", 600, 0, 5, 0, 3500, 2, 10, "Public", arenaInitialFen);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, first, second, outsider);
            db.Tournaments.Add(arena);
            db.TournamentParticipants.AddRange(TournamentParticipant.Create(arena.Id, first.Id), TournamentParticipant.Create(arena.Id, second.Id));
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, UserAccount user)
        {
            var request = new HttpRequestMessage(method, route);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(user == administrator ? SystemRole.Administrator : SystemRole.Player, user.Id));
            return await _client.SendAsync(request);
        }

        var start = await SendAsync(HttpMethod.Post, $"/api/v1/admin/tournaments/{arena.Id}/arena/start", administrator);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        Assert.Equal("Running", (await start.Content.ReadFromJsonAsync<ArenaTournamentStatusDto>())!.Status);

        var firstWaiting = await SendAsync(HttpMethod.Post, $"/api/v1/tournaments/arena/{arena.Id}/lobby/heartbeat", first);
        Assert.Equal(HttpStatusCode.OK, firstWaiting.StatusCode);
        Assert.Equal("Waiting", (await firstWaiting.Content.ReadFromJsonAsync<ArenaLobbyDto>())!.Status);

        var secondMatched = await SendAsync(HttpMethod.Post, $"/api/v1/tournaments/arena/{arena.Id}/lobby/heartbeat", second);
        Assert.Equal(HttpStatusCode.OK, secondMatched.StatusCode);
        var secondLobby = (await secondMatched.Content.ReadFromJsonAsync<ArenaLobbyDto>())!;
        Assert.Equal("Matched", secondLobby.Status);
        var gameId = Assert.IsType<Guid>(secondLobby.GameId);

        var firstLobby = await SendAsync(HttpMethod.Get, $"/api/v1/tournaments/arena/{arena.Id}/lobby/me", first);
        Assert.Equal(HttpStatusCode.OK, firstLobby.StatusCode);
        Assert.Equal(gameId, (await firstLobby.Content.ReadFromJsonAsync<ArenaLobbyDto>())!.GameId);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Post, $"/api/v1/tournaments/arena/{arena.Id}/lobby/heartbeat", outsider)).StatusCode);

        using (var activeGameScope = _factory.Services.CreateScope())
        {
            var db = activeGameScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(2, await db.ActiveGameParticipants.CountAsync(item => item.GameId == gameId));
        }

        var resign = await SendAsync(HttpMethod.Post, $"/api/v1/games/{gameId}/resign", first);
        Assert.Equal(HttpStatusCode.OK, resign.StatusCode);

        using (var verificationScope = _factory.Services.CreateScope())
        {
            var db = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var participants = await db.TournamentParticipants.Where(item => item.TournamentId == arena.Id).ToArrayAsync();
            Assert.All(participants, participant => Assert.Null(participant.ActiveArenaGameId));
            Assert.Single(await db.TournamentRounds.Where(item => item.TournamentId == arena.Id).ToArrayAsync());
            Assert.Single(await db.TournamentPairings.Where(item => item.TournamentId == arena.Id).ToArrayAsync());
            var persistedGame = await db.Games.SingleAsync(item => item.Id == gameId);
            Assert.Equal("handicap", persistedGame.Variant);
            Assert.Equal(arenaInitialFen, persistedGame.InitialFen);
            Assert.False(persistedGame.IsRated);
            Assert.Equal(TournamentStatus.Running, (await db.Tournaments.SingleAsync(item => item.Id == arena.Id)).Status);
            var notification = Assert.Single(await db.UserNotifications.Where(item => item.RecipientUserId == first.Id && item.Type == "tournament.arena_matched").ToArrayAsync());
            Assert.Equal($"/jugar/partidas/{gameId}", notification.TargetPath);
            Assert.Single(await db.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
            Assert.Equal(0m, participants.Single(item => item.UserId == first.Id).Score);
            Assert.Equal(2m, participants.Single(item => item.UserId == second.Id).Score);
            Assert.Empty(await db.ActiveGameParticipants.Where(item => item.GameId == gameId).ToArrayAsync());
        }

        var firstWaitingAgain = await SendAsync(HttpMethod.Post, $"/api/v1/tournaments/arena/{arena.Id}/lobby/heartbeat", first);
        Assert.Equal("Waiting", (await firstWaitingAgain.Content.ReadFromJsonAsync<ArenaLobbyDto>())!.Status);
        var secondMatchedAgain = await SendAsync(HttpMethod.Post, $"/api/v1/tournaments/arena/{arena.Id}/lobby/heartbeat", second);
        var secondLobbyAgain = (await secondMatchedAgain.Content.ReadFromJsonAsync<ArenaLobbyDto>())!;
        Assert.Equal("Matched", secondLobbyAgain.Status);
        var rematchGameId = Assert.IsType<Guid>(secondLobbyAgain.GameId);
        Assert.NotEqual(gameId, rematchGameId);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Post, $"/api/v1/games/{rematchGameId}/resign", second)).StatusCode);

        using (var verificationScope = _factory.Services.CreateScope())
        {
            var db = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var participants = await db.TournamentParticipants.Where(item => item.TournamentId == arena.Id).ToArrayAsync();
            Assert.All(participants, participant => Assert.Null(participant.ActiveArenaGameId));
            Assert.Equal(2, await db.TournamentRounds.CountAsync(item => item.TournamentId == arena.Id));
            Assert.Equal(2, await db.TournamentPairings.CountAsync(item => item.TournamentId == arena.Id));
            Assert.Equal(2m, participants.Single(item => item.UserId == first.Id).Score);
            Assert.Equal(2m, participants.Single(item => item.UserId == second.Id).Score);
        }

        var finish = await SendAsync(HttpMethod.Post, $"/api/v1/admin/tournaments/{arena.Id}/arena/finish", administrator);
        Assert.Equal(HttpStatusCode.OK, finish.StatusCode);
        Assert.Equal("Finished", (await finish.Content.ReadFromJsonAsync<ArenaTournamentStatusDto>())!.Status);
    }

    [Fact]
    public async Task ArenaGameFinishedAfterTournamentEndReleasesPlayersWithoutAwardingPoints()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var first = UserAccount.Create($"arena-late-first-{suffix}@local.test", "Arena late first", now);
        var second = UserAccount.Create($"arena-late-second-{suffix}@local.test", "Arena late second", now);
        var arena = Tournament.Create($"ARENA-LATE-{suffix}", "Arena fuera de hora", now.AddHours(-2), now.AddMinutes(-1), "Arena", "Standard", "Standard", 600, 0, 5, 0, 3500, 2, 10, "Public");
        arena.Start();
        var round = TournamentRound.Create(arena.Id, 1, now.AddMinutes(-10));
        var game = Game.Create(first.Id, second.Id, "standard", "10+0", 600_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now.AddMinutes(-10), origin: "Arena");
        var firstParticipant = TournamentParticipant.Create(arena.Id, first.Id);
        firstParticipant.EnterArenaLobby(now.AddMinutes(-10));
        firstParticipant.AssignArenaGame(game.Id, now.AddMinutes(-10));
        var secondParticipant = TournamentParticipant.Create(arena.Id, second.Id);
        secondParticipant.EnterArenaLobby(now.AddMinutes(-10));
        secondParticipant.AssignArenaGame(game.Id, now.AddMinutes(-10));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(first, second);
            db.Tournaments.Add(arena);
            db.TournamentRounds.Add(round);
            db.Games.Add(game);
            db.TournamentPairings.Add(TournamentPairing.Create(arena.Id, round.Id, first.Id, second.Id, game.Id, now.AddMinutes(-10)));
            db.TournamentParticipants.AddRange(firstParticipant, secondParticipant);
            await db.SaveChangesAsync();
        }

        using var resign = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/resign");
        resign.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, first.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(resign)).StatusCode);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var participants = await verificationDb.TournamentParticipants.Where(item => item.TournamentId == arena.Id).ToArrayAsync();
        Assert.All(participants, participant =>
        {
            Assert.Equal(0m, participant.Score);
            Assert.Equal(0, participant.Wins);
            Assert.Equal(0, participant.Draws);
            Assert.Equal(0, participant.Losses);
            Assert.Null(participant.ActiveArenaGameId);
        });
        Assert.True((await verificationDb.TournamentPairings.SingleAsync(item => item.GameId == game.Id)).IsCompleted);
        (await verificationDb.Tournaments.SingleAsync(item => item.Id == arena.Id)).Finish();
        await verificationDb.SaveChangesAsync();
    }

    [Fact]
    public async Task ArenaStartUsesHistoricalMinimumButStillRequiresTwoActivePlayers()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"arena-min-admin-{suffix}@local.test", "Arena minimum administrator", now);
        var first = UserAccount.Create($"arena-min-first-{suffix}@local.test", "Arena minimum first", now);
        var second = UserAccount.Create($"arena-min-second-{suffix}@local.test", "Arena minimum second", now);
        var historical = UserAccount.Create($"arena-min-history-{suffix}@local.test", "Arena minimum history", now);
        var arena = Tournament.Create($"ARENA-MIN-{suffix}", "Arena mínimo histórico", now.AddMinutes(-1), now.AddHours(1), "Arena", "Standard", "Standard", 600, 0, 5, 0, 3500, 3, 10, "Public");
        var historicalRegistration = TournamentParticipant.Create(arena.Id, historical.Id);
        historicalRegistration.Withdraw();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, first, second, historical);
            db.Tournaments.Add(arena);
            db.TournamentParticipants.AddRange(TournamentParticipant.Create(arena.Id, first.Id), TournamentParticipant.Create(arena.Id, second.Id), historicalRegistration);
            await db.SaveChangesAsync();
        }

        using var start = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{arena.Id}/arena/start");
        start.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(start)).StatusCode);
    }

    [Fact]
    public async Task ArenaLobbyAvoidsTheLastOpponentWhenAnotherFreshPlayerIsAvailable()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"arena-alt-admin-{suffix}@local.test", "Arena alternative administrator", now);
        var first = UserAccount.Create($"arena-alt-first-{suffix}@local.test", "Arena alternative first", now);
        var previousOpponent = UserAccount.Create($"arena-alt-previous-{suffix}@local.test", "Arena previous opponent", now);
        var alternative = UserAccount.Create($"arena-alt-new-{suffix}@local.test", "Arena alternative opponent", now);
        var arena = Tournament.Create($"ARENA-ALT-{suffix}", "Arena evita último rival", now.AddMinutes(-1), now.AddHours(1), "Arena", "Standard", "Standard", 600, 0, 5, 0, 3500, 2, 10, "Public");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, first, previousOpponent, alternative);
            db.Tournaments.Add(arena);
            db.TournamentParticipants.AddRange(TournamentParticipant.Create(arena.Id, first.Id), TournamentParticipant.Create(arena.Id, previousOpponent.Id), TournamentParticipant.Create(arena.Id, alternative.Id));
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, UserAccount user)
        {
            var request = new HttpRequestMessage(method, route);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(user == administrator ? SystemRole.Administrator : SystemRole.Player, user.Id));
            return await _client.SendAsync(request);
        }

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Post, $"/api/v1/admin/tournaments/{arena.Id}/arena/start", administrator)).StatusCode);
        await SendAsync(HttpMethod.Post, $"/api/v1/tournaments/arena/{arena.Id}/lobby/heartbeat", first);
        var previousMatch = (await (await SendAsync(HttpMethod.Post, $"/api/v1/tournaments/arena/{arena.Id}/lobby/heartbeat", previousOpponent)).Content.ReadFromJsonAsync<ArenaLobbyDto>())!;
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Post, $"/api/v1/games/{previousMatch.GameId}/resign", previousOpponent)).StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var waiting = await db.TournamentParticipants.Where(item => item.TournamentId == arena.Id && (item.UserId == previousOpponent.Id || item.UserId == alternative.Id)).ToArrayAsync();
            foreach (var participant in waiting) participant.EnterArenaLobby(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        var nextMatch = (await (await SendAsync(HttpMethod.Post, $"/api/v1/tournaments/arena/{arena.Id}/lobby/heartbeat", first)).Content.ReadFromJsonAsync<ArenaLobbyDto>())!;
        Assert.Equal("Matched", nextMatch.Status);
        Assert.Equal(alternative.DisplayName, nextMatch.OpponentName);
    }

    [Fact]
    public async Task ExpiredArena_IsClosedAndClearsWaitingLobbyParticipants()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var player = UserAccount.Create($"arena-expiry-player-{suffix}@local.test", "Arena expiry player", now);
        var arena = Tournament.Create($"ARENA-EXP-{suffix}", "Arena vencida", now.AddHours(-2), now.AddHours(-1), "Arena", "Standard", "Standard", 600, 0, 5, 0, 3500, 2, 10, "Public");
        arena.Start();
        var participant = TournamentParticipant.Create(arena.Id, player.Id);
        participant.EnterArenaLobby(now.AddMinutes(-1));

        using (var setupScope = _factory.Services.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(player);
            db.Tournaments.Add(arena);
            db.TournamentParticipants.Add(participant);
            await db.SaveChangesAsync();
        }

        using (var expiryScope = _factory.Services.CreateScope())
        {
            var expiry = expiryScope.ServiceProvider.GetRequiredService<IArenaTournamentService>();
            Assert.True(await expiry.ExpireEndedAsync(CancellationToken.None) >= 1);
        }

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(TournamentStatus.Finished, await verificationDb.Tournaments.Where(item => item.Id == arena.Id).Select(item => item.Status).SingleAsync());
        var persistedParticipant = await verificationDb.TournamentParticipants.SingleAsync(item => item.Id == participant.Id);
        Assert.False(persistedParticipant.IsInArenaLobby);
        Assert.Null(persistedParticipant.ArenaLobbyHeartbeatAtUtc);
    }

    [Fact]
    public async Task ExpiredArena_RemainsRunningWhileAnArenaGameIsActive()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var white = UserAccount.Create($"arena-expiry-white-{suffix}@local.test", "Arena expiry white", now);
        var black = UserAccount.Create($"arena-expiry-black-{suffix}@local.test", "Arena expiry black", now);
        var arena = Tournament.Create($"ARENA-ACTIVE-{suffix}", "Arena vencida con partida", now.AddHours(-2), now.AddHours(-1), "Arena", "Standard", "Standard", 600, 0, 5, 0, 3500, 2, 10, "Public");
        arena.Start();
        var game = Game.Create(white.Id, black.Id, "standard", "10+0", 600_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now.AddMinutes(-2));
        var whiteParticipant = TournamentParticipant.Create(arena.Id, white.Id);
        whiteParticipant.EnterArenaLobby(now.AddMinutes(-2));
        whiteParticipant.AssignArenaGame(game.Id, now.AddMinutes(-2));
        var blackParticipant = TournamentParticipant.Create(arena.Id, black.Id);
        blackParticipant.EnterArenaLobby(now.AddMinutes(-2));
        blackParticipant.AssignArenaGame(game.Id, now.AddMinutes(-2));

        using (var setupScope = _factory.Services.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            db.Tournaments.Add(arena);
            db.Games.Add(game);
            db.TournamentParticipants.AddRange(whiteParticipant, blackParticipant);
            await db.SaveChangesAsync();
        }

        using (var expiryScope = _factory.Services.CreateScope())
        {
            var expiry = expiryScope.ServiceProvider.GetRequiredService<IArenaTournamentService>();
            await expiry.ExpireEndedAsync(CancellationToken.None);
        }

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(TournamentStatus.Running, await verificationDb.Tournaments.Where(item => item.Id == arena.Id).Select(item => item.Status).SingleAsync());
        Assert.Equal(GameStatus.Active, await verificationDb.Games.Where(item => item.Id == game.Id).Select(item => item.Status).SingleAsync());
        Assert.All(await verificationDb.TournamentParticipants.Where(item => item.TournamentId == arena.Id).ToArrayAsync(), participant => Assert.Equal(game.Id, participant.ActiveArenaGameId));
    }

    [Fact]
    public async Task InactiveArenaLobby_IsReportedIdleAndRemovedWithoutEvictingFreshPlayers()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var inactivePlayer = UserAccount.Create($"arena-inactive-{suffix}@local.test", "Arena inactive player", now);
        var freshPlayer = UserAccount.Create($"arena-fresh-{suffix}@local.test", "Arena fresh player", now);
        var arena = Tournament.Create($"ARENA-INACTIVE-{suffix}", "Arena con presencia vencida", now.AddMinutes(-1), now.AddHours(1), "Arena", "Standard", "Standard", 600, 0, 5, 0, 3500, 2, 10, "Public");
        arena.Start();
        var inactive = TournamentParticipant.Create(arena.Id, inactivePlayer.Id);
        inactive.EnterArenaLobby(now.AddMinutes(-2));
        var fresh = TournamentParticipant.Create(arena.Id, freshPlayer.Id);
        fresh.EnterArenaLobby(now.AddSeconds(-5));

        using (var setupScope = _factory.Services.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(inactivePlayer, freshPlayer);
            db.Tournaments.Add(arena);
            db.TournamentParticipants.AddRange(inactive, fresh);
            await db.SaveChangesAsync();
        }

        using (var expiryScope = _factory.Services.CreateScope())
        {
            var service = expiryScope.ServiceProvider.GetRequiredService<IArenaTournamentService>();
            Assert.Equal("Idle", (await service.GetLobbyAsync(arena.Id, inactivePlayer.Id, CancellationToken.None)).Status);
            Assert.True(await service.ExpireInactiveLobbiesAsync(CancellationToken.None) >= 1);
        }

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var participants = await verificationDb.TournamentParticipants.Where(item => item.TournamentId == arena.Id).ToDictionaryAsync(item => item.UserId);
        Assert.False(participants[inactivePlayer.Id].IsInArenaLobby);
        Assert.Null(participants[inactivePlayer.Id].ArenaLobbyHeartbeatAtUtc);
        Assert.True(participants[freshPlayer.Id].IsInArenaLobby);
        Assert.NotNull(participants[freshPlayer.Id].ArenaLobbyHeartbeatAtUtc);
    }

    [Fact]
    public async Task TournamentGame_CheckmatePersistsLegacyPostprocessRatingHistoryAndSpectatorSnapshotEndToEnd()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"tor-gam-admin-{suffix}@local.test", "TOR GAM administrator", now);
        var white = UserAccount.Create($"tor-gam-white-{suffix}@local.test", "TOR GAM white", now);
        var black = UserAccount.Create($"tor-gam-black-{suffix}@local.test", "TOR GAM black", now);
        var outsider = UserAccount.Create($"tor-gam-outsider-{suffix}@local.test", "TOR GAM outsider", now);
        var tournament = Tournament.Create(
            $"TOR-GAM-{suffix}", "TOR GAM recorrido completo", now.AddMinutes(-1), now.AddHours(1),
            "Swiss", "Standard", "Standard", 600, 2, 1, 0, 3500, 2, 8, "Public", minimumGames: 0);

        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, white, black, outsider);
            db.Tournaments.Add(tournament);
            db.TournamentParticipants.AddRange(
                TournamentParticipant.Create(tournament.Id, white.Id),
                TournamentParticipant.Create(tournament.Id, black.Id));
            await db.SaveChangesAsync();
        }

        using var start = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/start");
        start.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var startResponse = await _client.SendAsync(start);
        Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);
        var round = (await startResponse.Content.ReadFromJsonAsync<TournamentRoundDto>())!;
        var pairing = Assert.Single(round.Pairings);
        var gameId = Assert.IsType<Guid>(pairing.GameId);

        using (var clockScope = _factory.Services.CreateScope())
        {
            var db = clockScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            (await db.Games.SingleAsync(item => item.Id == gameId)).ResumeClock(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        using (var reservationScope = _factory.Services.CreateScope())
        {
            var db = reservationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var reservations = await db.ActiveGameParticipants.Where(item => item.GameId == gameId).ToArrayAsync();
            Assert.Equal(2, reservations.Length);
            Assert.Contains(reservations, item => item.UserId == pairing.WhiteUserId);
            Assert.Contains(reservations, item => item.UserId == pairing.BlackUserId);
        }

        using (var competingGame = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games")
        {
            Content = JsonContent.Create(new CreateGameRequest(outsider.Id, "10+2"))
        })
        {
            competingGame.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, pairing.WhiteUserId));
            var busy = await _client.SendAsync(competingGame);
            Assert.Equal(HttpStatusCode.Conflict, busy.StatusCode);
            Assert.Contains("game.player_busy", await busy.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }

        async Task<GameDto> MoveAsync(Guid actorId, Guid commandId, int ply, string from, string to)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{gameId}/moves")
            {
                Content = JsonContent.Create(new MakeGameMoveRequest(commandId, ply, from, to, null))
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actorId));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<GameDto>())!;
        }

        var moves = new[]
        {
            (pairing.WhiteUserId, "e2", "e4"),
            (pairing.BlackUserId!.Value, "e7", "e5"),
            (pairing.WhiteUserId, "d1", "h5"),
            (pairing.BlackUserId.Value, "b8", "c6"),
            (pairing.WhiteUserId, "f1", "c4"),
            (pairing.BlackUserId.Value, "g8", "f6"),
            (pairing.WhiteUserId, "h5", "f7")
        };
        GameDto? final = null;
        Guid finalCommandId = Guid.Empty;
        for (var ply = 0; ply < moves.Length; ply++)
        {
            var move = moves[ply];
            var commandId = Guid.NewGuid();
            if (ply == moves.Length - 1) finalCommandId = commandId;
            final = await MoveAsync(move.Item1, commandId, ply, move.Item2, move.Item3);
        }

        Assert.NotNull(final);
        Assert.Equal("Finished", final!.Status);
        Assert.Equal("1-0", final.Result);
        Assert.Equal("Checkmate", final.TerminationReason);
        Assert.Equal("Tournament", final.Origin);
        Assert.True(final.IsRated);
        Assert.Equal(new GameRatingChangeDto(1500, 1662, 162), final.WhiteRatingChange);
        Assert.Equal(new GameRatingChangeDto(1500, 1338, -162), final.BlackRatingChange);
        Assert.Equal(tournament.Id, final.TournamentId);
        Assert.Equal("10+2", final.TimeControl);
        Assert.Equal(7, final.ExpectedPly);
        Assert.Equal(7, final.Moves.Count);
        Assert.Contains("Qxf7#", final.Pgn, StringComparison.Ordinal);
        Assert.Equal(final.Moves.OrderBy(item => item.Ply).Last().FenAfter, final.CurrentFen);

        var replayedTerminalCommand = await MoveAsync(pairing.WhiteUserId, finalCommandId, 6, "h5", "f7");
        Assert.Equal(final.Revision, replayedTerminalCommand.Revision);
        Assert.Equal(final.Pgn, replayedTerminalCommand.Pgn);

        var spectator = await _client.GetFromJsonAsync<TournamentSpectatorGameDto>($"/api/v1/public/tournaments/{tournament.Id}/games/{gameId}");
        Assert.NotNull(spectator);
        Assert.Equal("Finished", spectator!.Status);
        Assert.Equal("1-0", spectator.Result);
        Assert.Equal(0, spectator.SpectatorDelaySeconds);
        Assert.Equal(7, spectator.ExpectedPly);
        Assert.Equal(7, spectator.Moves.Count);
        Assert.Contains("Qxf7#", spectator.Pgn, StringComparison.Ordinal);
        Assert.Equal(final.CurrentFen, spectator.CurrentFen);

        using var mineRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/games/mine");
        mineRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, pairing.WhiteUserId));
        var mineResponse = await _client.SendAsync(mineRequest);
        Assert.Equal(HttpStatusCode.OK, mineResponse.StatusCode);
        var history = (await mineResponse.Content.ReadFromJsonAsync<GameDto[]>())!;
        Assert.Contains(history, item => item.Id == gameId && item.Status == "Finished" && item.Pgn.Contains("Qxf7#", StringComparison.Ordinal));

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var storedGame = await verificationDb.Games.Include(item => item.Moves).SingleAsync(item => item.Id == gameId);
        Assert.Equal(GameStatus.Finished, storedGame.Status);
        Assert.Equal(7, storedGame.Moves.Count);
        Assert.Equal("1-0", storedGame.Result);
        Assert.Equal("Checkmate", storedGame.TerminationReason);
        var storedPairing = await verificationDb.TournamentPairings.SingleAsync(item => item.Id == pairing.Id);
        Assert.True(storedPairing.IsCompleted);
        Assert.Equal(1m, storedPairing.WhiteScore);
        Assert.Equal(0m, storedPairing.BlackScore);
        var participants = await verificationDb.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToDictionaryAsync(item => item.UserId);
        Assert.Equal(2m, participants[pairing.WhiteUserId].Score);
        Assert.Equal(1, participants[pairing.WhiteUserId].Wins);
        Assert.Equal(0m, participants[pairing.BlackUserId.Value].Score);
        Assert.Equal(1, participants[pairing.BlackUserId.Value].Losses);
        Assert.Equal(2, await verificationDb.RatingChanges.CountAsync(item => item.GameId == gameId));
        var ratings = await verificationDb.PlayerRatingContexts.Where(item => item.TypeCode == "2" && (item.UserId == pairing.WhiteUserId || item.UserId == pairing.BlackUserId.Value)).ToArrayAsync();
        Assert.Equal(2, ratings.Length);
        Assert.All(ratings, item => Assert.Equal(1, item.GamesPlayed));
        Assert.Contains(ratings, item => item.UserId == pairing.WhiteUserId && item.Rating == 1662 && item.RatingDeviation == 290m && item.Volatility == .05999968m);
        Assert.Contains(ratings, item => item.UserId == pairing.BlackUserId.Value && item.Rating == 1338 && item.RatingDeviation == 290m && item.Volatility == .05999968m);
        Assert.Empty(await verificationDb.ActiveGameParticipants.Where(item => item.GameId == gameId).ToArrayAsync());
        Assert.Equal(TournamentRoundStatus.Completed, await verificationDb.TournamentRounds.Where(item => item.Id == round.Id).Select(item => item.Status).SingleAsync());
        Assert.Equal(TournamentStatus.Finished, await verificationDb.Tournaments.Where(item => item.Id == tournament.Id).Select(item => item.Status).SingleAsync());
    }

    [Fact]
    public async Task TournamentGameResult_UsesLegacySwissScoreAutomaticallyAdvancesAndClosesAtTheRoundLimit()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"tournament-settle-admin-{suffix}@local.test", "Tournament settle administrator", now);
        var first = UserAccount.Create($"tournament-settle-first-{suffix}@local.test", "Tournament settle first", now);
        var second = UserAccount.Create($"tournament-settle-second-{suffix}@local.test", "Tournament settle second", now);
        var tournament = Tournament.Create($"SETTLE-{suffix}", "Torneo de liquidación", now.AddMinutes(-1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 2, 0, 3500, 2, 2, "Public");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, first, second);
            db.Tournaments.Add(tournament);
            db.TournamentParticipants.AddRange(TournamentParticipant.Create(tournament.Id, first.Id), TournamentParticipant.Create(tournament.Id, second.Id));
            await db.SaveChangesAsync();
        }

        async Task<TournamentRoundDto> StartOrNextAsync(string suffixPath)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/{suffixPath}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<TournamentRoundDto>())!;
        }

        var firstRound = await StartOrNextAsync("start");
        var firstPairing = Assert.Single(firstRound.Pairings);
        var gameId = Assert.IsType<Guid>(firstPairing.GameId);
        using (var clockScope = _factory.Services.CreateScope())
        {
            var db = clockScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            (await db.Games.SingleAsync(item => item.Id == gameId)).ResumeClock(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }
        using var resign = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{gameId}/resign");
        resign.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, firstPairing.WhiteUserId));
        var resigned = await _client.SendAsync(resign);
        Assert.Equal(HttpStatusCode.OK, resigned.StatusCode);
        Assert.Equal("0-1", (await resigned.Content.ReadFromJsonAsync<GameDto>())!.Result);

        using var replay = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{gameId}");
        replay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, firstPairing.WhiteUserId));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(replay)).StatusCode);

        var standings = await _client.GetFromJsonAsync<TournamentStandingDto[]>($"/api/v1/public/tournaments/{tournament.Id}/standings");
        Assert.NotNull(standings);
        Assert.Contains(standings!, item => item.UserId == firstPairing.BlackUserId && item.Score == 2m && item.Wins == 1);
        Assert.Contains(standings!, item => item.UserId == firstPairing.WhiteUserId && item.Score == 0m && item.Losses == 1);
        Assert.Contains(standings!, item => item.UserId == firstPairing.BlackUserId && item.Buchholz == 0m);
        Assert.Contains(standings!, item => item.UserId == firstPairing.WhiteUserId && item.Buchholz == 4m);

        var automaticallyCreated = await _client.GetFromJsonAsync<TournamentRoundDto>($"/api/v1/public/tournaments/{tournament.Id}/rounds/current");
        Assert.NotNull(automaticallyCreated);
        Assert.Equal(2, automaticallyCreated!.Number);
        var automaticallyCreatedGameId = Assert.IsType<Guid>(Assert.Single(automaticallyCreated.Pairings).GameId);
        using (var reservationScope = _factory.Services.CreateScope())
        {
            var db = reservationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var reservations = await db.ActiveGameParticipants.Where(item => item.GameId == automaticallyCreatedGameId).ToArrayAsync();
            Assert.Equal(2, reservations.Length);
            Assert.Empty(await db.ActiveGameParticipants.Where(item => item.GameId == gameId).ToArrayAsync());
        }
        var secondRound = await StartOrNextAsync("rounds/next");
        Assert.Equal(2, secondRound.Number);
        Assert.Equal(automaticallyCreated.Id, secondRound.Id);
        Assert.Single(secondRound.Pairings);
        var retriedSecondRound = await StartOrNextAsync("rounds/next");
        Assert.Equal(secondRound.Id, retriedSecondRound.Id);
        Assert.Equal(2, retriedSecondRound.Number);

        var secondPairing = Assert.Single(secondRound.Pairings);
        var secondGameId = Assert.IsType<Guid>(secondPairing.GameId);
        using (var clockScope = _factory.Services.CreateScope())
        {
            var db = clockScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            (await db.Games.SingleAsync(item => item.Id == secondGameId)).ResumeClock(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }
        using var secondResign = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{secondGameId}/resign");
        secondResign.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, secondPairing.WhiteUserId));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(secondResign)).StatusCode);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var settled = await verificationDb.TournamentPairings.SingleAsync(item => item.Id == firstPairing.Id);
        Assert.True(settled.IsCompleted);
        Assert.Equal("0-1", settled.Result);
        Assert.Equal(0m, settled.WhiteScore);
        Assert.Equal(1m, settled.BlackScore);
        Assert.Equal(2, await verificationDb.TournamentRounds.CountAsync(item => item.TournamentId == tournament.Id));
        Assert.Equal(TournamentStatus.Finished, await verificationDb.Tournaments.Where(item => item.Id == tournament.Id).Select(item => item.Status).SingleAsync());
    }

    [Fact]
    public async Task SwissOddField_AssignsFairTwoPointByesAndCompletesThePublicHistoryEndToEnd()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"swiss-odd-admin-{suffix}@local.test", "Swiss odd administrator", now);
        var first = UserAccount.Create($"swiss-odd-first-{suffix}@local.test", "Swiss odd first", now);
        var second = UserAccount.Create($"swiss-odd-second-{suffix}@local.test", "Swiss odd second", now);
        var third = UserAccount.Create($"swiss-odd-third-{suffix}@local.test", "Swiss odd third", now);
        var tournament = Tournament.Create($"SWISS-ODD-{suffix}", "Suizo impar completo", now.AddMinutes(-1), now.AddHours(2), "Swiss", "Standard", "Standard", 600, 0, 2, 0, 3500, 3, 3, "Public", minimumGames: 0);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, first, second, third);
            db.Tournaments.Add(tournament);
            db.TournamentParticipants.AddRange(
                TournamentParticipant.Create(tournament.Id, first.Id),
                TournamentParticipant.Create(tournament.Id, second.Id),
                TournamentParticipant.Create(tournament.Id, third.Id));
            await db.SaveChangesAsync();
        }

        async Task<TournamentRoundDto> CurrentAsync() =>
            (await _client.GetFromJsonAsync<TournamentRoundDto>($"/api/v1/public/tournaments/{tournament.Id}/rounds/current"))!;
        async Task ResignWhiteAsync(TournamentPairingDto pairing)
        {
            var gameId = Assert.IsType<Guid>(pairing.GameId);
            using (var clockScope = _factory.Services.CreateScope())
            {
                var db = clockScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                (await db.Games.SingleAsync(item => item.Id == gameId)).ResumeClock(DateTimeOffset.UtcNow);
                await db.SaveChangesAsync();
            }
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{gameId}/resign");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, pairing.WhiteUserId));
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(request)).StatusCode);
        }

        using (var start = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/tournaments/{tournament.Id}/start"))
        {
            start.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(start)).StatusCode);
        }
        var firstRound = await CurrentAsync();
        var firstBye = Assert.Single(firstRound.Pairings, item => item.BlackUserId is null);
        Assert.Equal(2m, firstBye.WhiteScore);
        await ResignWhiteAsync(Assert.Single(firstRound.Pairings, item => item.GameId is not null));

        var secondRound = await CurrentAsync();
        Assert.Equal(2, secondRound.Number);
        var secondBye = Assert.Single(secondRound.Pairings, item => item.BlackUserId is null);
        Assert.NotEqual(firstBye.WhiteUserId, secondBye.WhiteUserId);
        Assert.Equal(2m, secondBye.WhiteScore);
        await ResignWhiteAsync(Assert.Single(secondRound.Pairings, item => item.GameId is not null));

        var detail = await _client.GetFromJsonAsync<PublicTournamentDto>($"/api/v1/public/tournaments/{tournament.Id}");
        Assert.Equal("Finished", detail!.Status);
        var rounds = await _client.GetFromJsonAsync<TournamentRoundDto[]>($"/api/v1/public/tournaments/{tournament.Id}/rounds");
        Assert.Equal(2, rounds!.Length);
        Assert.All(rounds, round => Assert.Equal("Completed", round.Status));
        var standings = await _client.GetFromJsonAsync<TournamentStandingDto[]>($"/api/v1/public/tournaments/{tournament.Id}/standings");
        Assert.Equal(3, standings!.Length);
        Assert.All(standings, standing => Assert.True(standing.Score == decimal.Truncate(standing.Score)));
        var history = await _client.GetFromJsonAsync<PublicTournamentDto[]>("/api/v1/public/tournaments");
        Assert.Contains(history!, item => item.Id == tournament.Id && item.Status == "Finished");
    }

    [Fact]
    public async Task FinishedGame_RematchRequiresOpponentAcceptanceSwapsColorsAndRejectsANonParticipant()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var userNameSuffix = suffix[..12];
        var first = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"rematch-first-{suffix}@local.test", "Rematch first", "Aa123!!", $"rematch-first-{userNameSuffix}", true));
        var second = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"rematch-second-{suffix}@local.test", "Rematch second", "Aa123!!", $"rematch-second-{userNameSuffix}", true));
        var outsider = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest($"rematch-outsider-{suffix}@local.test", "Rematch outsider", "Aa123!!", $"rematch-outsider-{userNameSuffix}", true));
        var firstAuth = (await first.Content.ReadFromJsonAsync<AuthResponse>())!;
        var secondAuth = (await second.Content.ReadFromJsonAsync<AuthResponse>())!;
        var outsiderAuth = (await outsider.Content.ReadFromJsonAsync<AuthResponse>())!;

        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games") { Content = JsonContent.Create(new CreateGameRequest(secondAuth.User.UserId, "5+3")) };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", firstAuth.AccessToken);
        var game = (await (await _client.SendAsync(create)).Content.ReadFromJsonAsync<GameDto>())!;
        using var resign = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/resign");
        resign.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", firstAuth.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(resign)).StatusCode);

        using var forbidden = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/rematch");
        forbidden.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", outsiderAuth.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(forbidden)).StatusCode);

        using var rematchRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/rematch");
        rematchRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", firstAuth.AccessToken);
        var rematchResponse = await _client.SendAsync(rematchRequest);
        Assert.Equal(HttpStatusCode.Accepted, rematchResponse.StatusCode);
        var rematchRequestDto = (await rematchResponse.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        Assert.Equal("Pending", rematchRequestDto.Status);
        Assert.Equal(game.Id, rematchRequestDto.RematchOfGameId);
        Assert.Null(rematchRequestDto.GameId);

        using var retryRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/rematch");
        retryRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", firstAuth.AccessToken);
        var retried = (await (await _client.SendAsync(retryRequest)).Content.ReadFromJsonAsync<GameChallengeDto>())!;
        Assert.Equal(rematchRequestDto.Id, retried.Id);

        using (var notificationScope = _factory.Services.CreateScope())
        {
            var notificationDb = notificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var requested = Assert.Single(await notificationDb.UserNotifications.Where(item => item.RecipientUserId == secondAuth.User.UserId && item.Type == "game.rematch_requested").ToArrayAsync());
            Assert.Equal($"/jugar/partidas/{game.Id}", requested.TargetPath);
            Assert.Single(await notificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == requested.Id).ToArrayAsync());
        }

        using var requesterCannotAccept = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/game-challenges/{rematchRequestDto.Id}/accept");
        requesterCannotAccept.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", firstAuth.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(requesterCannotAccept)).StatusCode);

        using var accept = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/game-challenges/{rematchRequestDto.Id}/accept");
        accept.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", secondAuth.AccessToken);
        var acceptedResponse = await _client.SendAsync(accept);
        Assert.Equal(HttpStatusCode.OK, acceptedResponse.StatusCode);
        var accepted = (await acceptedResponse.Content.ReadFromJsonAsync<GameChallengeDto>())!;
        Assert.Equal("Accepted", accepted.Status);
        var rematchId = Assert.IsType<Guid>(accepted.GameId);

        using (var notificationScope = _factory.Services.CreateScope())
        {
            var notificationDb = notificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var acceptedNotification = Assert.Single(await notificationDb.UserNotifications.Where(item => item.RecipientUserId == firstAuth.User.UserId && item.Type == "game.rematch_accepted").ToArrayAsync());
            Assert.Equal($"/jugar/partidas/{rematchId}", acceptedNotification.TargetPath);
            Assert.Single(await notificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == acceptedNotification.Id).ToArrayAsync());
        }

        using var readRematch = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{rematchId}");
        readRematch.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", firstAuth.AccessToken);
        var rematch = (await (await _client.SendAsync(readRematch)).Content.ReadFromJsonAsync<GameDto>())!;
        Assert.Equal(secondAuth.User.UserId, rematch.WhitePlayerId);
        Assert.Equal(firstAuth.User.UserId, rematch.BlackPlayerId);
        Assert.Equal("5+3", rematch.TimeControl);
        Assert.Equal("Active", rematch.Status);
    }

    [Fact]
    public async Task GameReplay_IsPrivateToParticipantsAndListsOnlyTheActorsSavedGames()
    {
        var white = UserAccount.Create($"replay-white-{Guid.NewGuid():N}@local.test", "Replay white", DateTimeOffset.UtcNow);
        var black = UserAccount.Create($"replay-black-{Guid.NewGuid():N}@local.test", "Replay black", DateTimeOffset.UtcNow);
        var outsider = UserAccount.Create($"replay-outsider-{Guid.NewGuid():N}@local.test", "Replay outsider", DateTimeOffset.UtcNow);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black, outsider);
            await db.SaveChangesAsync();
        }

        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games") { Content = JsonContent.Create(new CreateGameRequest(black.Id, "5+3")) };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
        var created = (await (await _client.SendAsync(create)).Content.ReadFromJsonAsync<GameDto>())!;

        using var move = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{created.Id}/moves") { Content = JsonContent.Create(new MakeGameMoveRequest(Guid.NewGuid(), 0, "e2", "e4", null)) };
        move.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, white.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(move)).StatusCode);

        using var participantReplay = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{created.Id}");
        participantReplay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, black.Id));
        var replay = (await (await _client.SendAsync(participantReplay)).Content.ReadFromJsonAsync<GameDto>())!;
        Assert.Equal(created.InitialFen, replay.InitialFen);
        Assert.Single(replay.Moves);
        Assert.Equal("e4", Assert.Single(replay.Moves).San);

        using var savedGames = new HttpRequestMessage(HttpMethod.Get, "/api/v1/games/mine");
        savedGames.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, black.Id));
        Assert.Contains((await (await _client.SendAsync(savedGames)).Content.ReadFromJsonAsync<GameDto[]>())!, item => item.Id == created.Id);

        using var forbiddenReplay = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{created.Id}");
        forbiddenReplay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(forbiddenReplay)).StatusCode);

        using var outsiderSavedGames = new HttpRequestMessage(HttpMethod.Get, "/api/v1/games/mine");
        outsiderSavedGames.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Empty((await (await _client.SendAsync(outsiderSavedGames)).Content.ReadFromJsonAsync<GameDto[]>())!);
    }

    [Fact]
    public async Task BattleRush_ValidatesServerSideAnswerAndProtectsParticipants()
    {
        var admin = UserAccount.Create($"battle-admin-{Guid.NewGuid():N}@local.test", "Battle admin", DateTimeOffset.UtcNow);
        var challenger = UserAccount.Create($"battle-challenger-{Guid.NewGuid():N}@local.test", "Battle challenger", DateTimeOffset.UtcNow);
        var opponent = UserAccount.Create($"battle-opponent-{Guid.NewGuid():N}@local.test", "Battle opponent", DateTimeOffset.UtcNow);
        var outsider = UserAccount.Create($"battle-outsider-{Guid.NewGuid():N}@local.test", "Battle outsider", DateTimeOffset.UtcNow);
        var topic = PuzzleTopic.Create($"BATTLE-T-{Guid.NewGuid():N}", "Battle", null, 0, PublicationStatus.Active, DateTimeOffset.UtcNow);
        var puzzle = Puzzle.Create(topic.Id, $"BATTLE-P-{Guid.NewGuid():N}", "Respuesta servidor", "Solo el servidor debe calificar.", 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Normal", null, PublicationStatus.Active, DateTimeOffset.UtcNow);
        var otherDifficulty = Puzzle.Create(topic.Id, $"BATTLE-HARD-{Guid.NewGuid():N}", "No debe seleccionarse", null, 1, null, "1. e4", "e2e4", "e2e4", "e2e4", "Normal", null, PublicationStatus.Active, DateTimeOffset.UtcNow, difficulty: BattleRushDifficulty.Hard);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(admin, challenger, opponent, outsider);
            db.UserFriends.Add(UserFriend.Create(challenger.Id, opponent.Id, DateTimeOffset.UtcNow));
            db.PuzzleTopics.Add(topic);
            db.Puzzles.AddRange(puzzle, otherDifficulty);
            await db.SaveChangesAsync();
        }

        var administratorToken = CreateToken(Chess.Domain.Identity.SystemRole.Administrator, admin.Id);
        using var currentConfiguration = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/training/battle-rush/configuration");
        currentConfiguration.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
        var currentResponse = await _client.SendAsync(currentConfiguration);
        var current = currentResponse.StatusCode == HttpStatusCode.NoContent ? null : await currentResponse.Content.ReadFromJsonAsync<BattleRushConfigurationDto>();
        using var saveConfiguration = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/training/battle-rush/configuration") { Content = JsonContent.Create(new SaveBattleRushConfigurationRequest(3, 1, 2, current?.Revision)) };
        saveConfiguration.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
        Assert.True((await _client.SendAsync(saveConfiguration)).IsSuccessStatusCode);

        var battleCommandId = Guid.NewGuid();
        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/training/battle-rush") { Content = JsonContent.Create(new CreateBattleRushRequest(opponent.Id, "Normal", "Friend", battleCommandId)) };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, challenger.Id));
        var created = await _client.SendAsync(create);
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var battle = await created.Content.ReadFromJsonAsync<BattleRushDto>();
        Assert.NotNull(battle);
        Assert.DoesNotContain(battle!.Puzzles, selected => selected.Id == otherDifficulty.Id);

        using var createReplay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/training/battle-rush") { Content = JsonContent.Create(new CreateBattleRushRequest(opponent.Id, "Normal", "Friend", battleCommandId)) };
        createReplay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, challenger.Id));
        var replayedCreation = await _client.SendAsync(createReplay);
        Assert.True(replayedCreation.IsSuccessStatusCode, await replayedCreation.Content.ReadAsStringAsync());
        Assert.Equal(battle.Id, (await replayedCreation.Content.ReadFromJsonAsync<BattleRushDto>())!.Id);

        using var accept = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/battle-rush/{battle.Id}/accept");
        accept.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, opponent.Id));
        Assert.True((await _client.SendAsync(accept)).IsSuccessStatusCode);

        using var retryAccept = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/battle-rush/{battle.Id}/accept");
        retryAccept.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, opponent.Id));
        var acceptedAgain = await _client.SendAsync(retryAccept);
        Assert.True(acceptedAgain.IsSuccessStatusCode);
        Assert.Equal("Running", (await acceptedAgain.Content.ReadFromJsonAsync<BattleRushDto>())!.Status);

        await Task.Delay(TimeSpan.FromSeconds(3.1));

        using var foreignAttempt = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/battle-rush/{battle.Id}/attempts") { Content = JsonContent.Create(new SubmitBattleRushAttemptRequest(puzzle.Id, "e2e4")) };
        foreignAttempt.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(foreignAttempt)).StatusCode);

        using var validAttempt = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/battle-rush/{battle.Id}/attempts") { Content = JsonContent.Create(new SubmitBattleRushAttemptRequest(puzzle.Id, " e2 e4 ")) };
        validAttempt.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, challenger.Id));
        var completed = await _client.SendAsync(validAttempt);
        Assert.True(completed.IsSuccessStatusCode, await completed.Content.ReadAsStringAsync());
        var result = await completed.Content.ReadFromJsonAsync<BattleRushAttemptResultDto>();
        Assert.NotNull(result);
        Assert.True(result!.IsCorrect);
        Assert.Equal("Finished", result.Battle.Status);
        Assert.Equal(challenger.Id, result.Battle.WinnerUserId);
        Assert.Contains(_factory.Services.GetRequiredService<RecordingTrainingRealtimePublisher>().Battles, item => item.Id == battle.Id && item.Status == "Finished");
    }

    [Fact]
    public async Task Administrator_OperatesBattleRushesWithoutDeletingTheirHistory()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"battle-operation-admin-{suffix}@local.test", "Administradora Battle", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var challenger = UserAccount.Create($"battle-operation-challenger-{suffix}@local.test", "Retador Battle", now);
        var opponent = UserAccount.Create($"battle-operation-opponent-{suffix}@local.test", "Rival Battle", now);
        var pending = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 2, 2, now), now);
        var running = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Hard, BattleRushOrigin.Random, BattleRushConfiguration.Create(5, 3, 2, now), now);
        running.Start(opponent.Id, now);
        var finished = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Easy, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 1, 2, now), now);
        finished.Start(opponent.Id, now);
        finished.Finish(now.AddSeconds(1));
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, challenger, opponent);
            db.BattleRushes.AddRange(pending, running, finished);
            await db.SaveChangesAsync();
        }

        using (var playerList = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/training/battle-rush/battles"))
        {
            playerList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(playerList)).StatusCode);
        }

        var administratorToken = CreateToken(SystemRole.Administrator, administrator.Id);
        using (var list = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/training/battle-rush/battles"))
        {
            list.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
            var response = await _client.SendAsync(list);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var battles = await response.Content.ReadFromJsonAsync<AdminBattleRushDto[]>();
            var listed = Assert.Single(battles!, item => item.Id == running.Id);
            Assert.Equal("Retador Battle", listed.ChallengerName);
            Assert.Equal("Rival Battle", listed.OpponentName);
            Assert.Equal("Running", listed.Status);
        }

        async Task<AdminBattleRushDto> CancelAsync(Guid battleId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/training/battle-rush/battles/{battleId}/cancel");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<AdminBattleRushDto>())!;
        }

        Assert.Equal("Cancelled", (await CancelAsync(pending.Id)).Status);
        Assert.Equal("Cancelled", (await CancelAsync(pending.Id)).Status);
        Assert.Equal("Cancelled", (await CancelAsync(running.Id)).Status);
        using (var cancelFinished = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/training/battle-rush/battles/{finished.Id}/cancel"))
        {
            cancelFinished.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
            Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(cancelFinished)).StatusCode);
        }

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(BattleRushStatus.Cancelled, (await verificationDb.BattleRushes.SingleAsync(item => item.Id == pending.Id)).Status);
        Assert.Equal(BattleRushStatus.Cancelled, (await verificationDb.BattleRushes.SingleAsync(item => item.Id == running.Id)).Status);
        Assert.Equal(BattleRushStatus.Finished, (await verificationDb.BattleRushes.SingleAsync(item => item.Id == finished.Id)).Status);
        Assert.Equal(3, await verificationDb.BattleRushes.CountAsync(item => item.Id == pending.Id || item.Id == running.Id || item.Id == finished.Id));
        var route = $"/api/v1/admin/training/battle-rush/battles/{running.Id}/cancel";
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Route == route && item.Method == "POST" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Rush_StartsWithoutAdministrativeBattleConfigurationLikeLegacy()
    {
        using var isolatedFactory = new PublicApiFactory();
        using var client = isolatedFactory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"rush-fallback-player-{Guid.NewGuid():N}@local.test", "Rush fallback player", now);
        var topic = PuzzleTopic.Create($"RUSH-FALLBACK-T-{Guid.NewGuid():N}", "Rush fallback", null, 0, PublicationStatus.Active, now);
        var puzzles = Enumerable.Range(0, 2).Select(index => Puzzle.Create(
            topic.Id,
            $"RUSH-FALLBACK-P-{index}-{Guid.NewGuid():N}",
            $"Rush fallback {index}",
            null,
            index,
            null,
            "1. e4",
            "e2e4",
            "e2e4",
            "e2e4",
            "Normal",
            null,
            PublicationStatus.Active,
            now,
            difficulty: BattleRushDifficulty.Easy)).ToArray();
        using (var scope = isolatedFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Empty(await db.BattleRushConfigurations.AsNoTracking().ToArrayAsync());
            db.Users.Add(player);
            db.PuzzleTopics.Add(topic);
            db.Puzzles.AddRange(puzzles);
            await db.SaveChangesAsync();
        }

        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/training/rush")
        {
            Content = JsonContent.Create(new CreateRushRequest("Easy", Guid.NewGuid(), "Time", 3))
        };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var response = await client.SendAsync(create);

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var rush = await response.Content.ReadFromJsonAsync<RushDto>();
        Assert.NotNull(rush);
        Assert.Equal(3, rush!.DurationMinutes);
        Assert.Equal(2, rush.TargetExercises);
        Assert.Equal(3, rush.MaximumErrors);
        Assert.Equal(2, rush.Puzzles.Count);
    }

    [Fact]
    public async Task Rush_ValidatesServerSideAnswerAndRejectsReplay()
    {
        var now = DateTimeOffset.UtcNow;
        var admin = UserAccount.Create($"rush-admin-{Guid.NewGuid():N}@local.test", "Rush admin", now);
        var player = UserAccount.Create($"rush-player-{Guid.NewGuid():N}@local.test", "Rush player", now);
        var outsider = UserAccount.Create($"rush-outsider-{Guid.NewGuid():N}@local.test", "Rush outsider", now);
        var topic = PuzzleTopic.Create($"RUSH-T-{Guid.NewGuid():N}", "Rush", null, 0, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"RUSH-P-{Guid.NewGuid():N}", "Respuesta Rush", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Normal", null, PublicationStatus.Active, now);
        var secondPuzzle = Puzzle.Create(topic.Id, $"RUSH-P-SECOND-{Guid.NewGuid():N}", "Segunda respuesta Rush", null, 1, null, "1. d4", "d2d4", "d2d4", "d2d4", "Normal", null, PublicationStatus.Active, now);
        var otherDifficulty = Puzzle.Create(topic.Id, $"RUSH-HARD-{Guid.NewGuid():N}", "No debe seleccionarse", null, 1, null, "1. e4", "e2e4", "e2e4", "e2e4", "Normal", null, PublicationStatus.Active, now, difficulty: BattleRushDifficulty.Hard);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(admin, player, outsider); db.PuzzleTopics.Add(topic); db.Puzzles.AddRange(puzzle, secondPuzzle, otherDifficulty);
            await db.SaveChangesAsync();
        }
        var administratorToken = CreateToken(Chess.Domain.Identity.SystemRole.Administrator, admin.Id);
        using var currentConfiguration = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/training/battle-rush/configuration");
        currentConfiguration.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
        var currentResponse = await _client.SendAsync(currentConfiguration);
        var current = currentResponse.StatusCode == HttpStatusCode.NoContent ? null : await currentResponse.Content.ReadFromJsonAsync<BattleRushConfigurationDto>();
        using var saveConfiguration = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/training/battle-rush/configuration") { Content = JsonContent.Create(new SaveBattleRushConfigurationRequest(3, 2, 2, current?.Revision)) };
        saveConfiguration.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", administratorToken);
        Assert.True((await _client.SendAsync(saveConfiguration)).IsSuccessStatusCode);
        var rushCommandId = Guid.NewGuid();
        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/training/rush") { Content = JsonContent.Create(new CreateRushRequest("Normal", rushCommandId)) };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var created = await _client.SendAsync(create);
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var rush = await created.Content.ReadFromJsonAsync<RushDto>();
        Assert.NotNull(rush); Assert.DoesNotContain(rush!.Puzzles, selected => selected.Id == otherDifficulty.Id);
        using var createReplay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/training/rush") { Content = JsonContent.Create(new CreateRushRequest("Normal", rushCommandId)) };
        createReplay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var replayedRush = await _client.SendAsync(createReplay);
        Assert.True(replayedRush.IsSuccessStatusCode, await replayedRush.Content.ReadAsStringAsync());
        Assert.Equal(rush.Id, (await replayedRush.Content.ReadFromJsonAsync<RushDto>())!.Id);
        var selectedPuzzleIds = rush.Puzzles.OrderBy(item => item.SortOrder).Select(item => item.Id).ToArray();
        Assert.Equal(2, selectedPuzzleIds.Length);
        var selectedAnswers = new Dictionary<Guid, string>();
        using (var scope = _factory.Services.CreateScope())
        {
            var selectedPuzzles = await scope.ServiceProvider.GetRequiredService<ChessDbContext>().Puzzles.AsNoTracking().Where(item => selectedPuzzleIds.Contains(item.Id)).ToArrayAsync();
            foreach (var selectedPuzzle in selectedPuzzles)
                selectedAnswers[selectedPuzzle.Id] = string.IsNullOrWhiteSpace(selectedPuzzle.SolutionMoves) ? selectedPuzzle.FinalMove : selectedPuzzle.SolutionMoves;
        }
        using (var outOfSequence = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/rush/{rush.Id}/attempts") { Content = JsonContent.Create(new SubmitRushAttemptRequest(selectedPuzzleIds[1], selectedAnswers[selectedPuzzleIds[1]])) })
        {
            outOfSequence.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
            var outOfSequenceResponse = await _client.SendAsync(outOfSequence);
            Assert.Equal(HttpStatusCode.Conflict, outOfSequenceResponse.StatusCode);
            Assert.Contains("rush.puzzle_out_of_sequence", await outOfSequenceResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
        using var answer = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/rush/{rush.Id}/attempts") { Content = JsonContent.Create(new SubmitRushAttemptRequest(selectedPuzzleIds[0], selectedAnswers[selectedPuzzleIds[0]])) };
        answer.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var submitted = await _client.SendAsync(answer);
        Assert.True(submitted.IsSuccessStatusCode, await submitted.Content.ReadAsStringAsync());
        var result = await submitted.Content.ReadFromJsonAsync<RushAttemptResultDto>();
        Assert.NotNull(result); Assert.True(result!.IsCorrect); Assert.Equal("Running", result.Rush.Status);
        using var finalAnswer = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/rush/{rush.Id}/attempts") { Content = JsonContent.Create(new SubmitRushAttemptRequest(selectedPuzzleIds[1], selectedAnswers[selectedPuzzleIds[1]])) };
        finalAnswer.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var finalResult = await _client.SendAsync(finalAnswer);
        Assert.True(finalResult.IsSuccessStatusCode, await finalResult.Content.ReadAsStringAsync());
        Assert.Equal("Finished", (await finalResult.Content.ReadFromJsonAsync<RushAttemptResultDto>())!.Rush.Status);
        using var recordRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/training/rush/record");
        recordRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var recordResponse = await _client.SendAsync(recordRequest);
        Assert.True(recordResponse.IsSuccessStatusCode, await recordResponse.Content.ReadAsStringAsync());
        var record = await recordResponse.Content.ReadFromJsonAsync<RushRecordDto>();
        Assert.NotNull(record); Assert.Equal(rush.Id, record!.RushId); Assert.Equal(2, record.CorrectAnswers); Assert.Equal(0, record.Errors);
        using var foreignRushes = new HttpRequestMessage(HttpMethod.Get, "/api/v1/training/rush");
        foreignRushes.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, outsider.Id));
        var foreignRushesResponse = await _client.SendAsync(foreignRushes);
        Assert.True(foreignRushesResponse.IsSuccessStatusCode, await foreignRushesResponse.Content.ReadAsStringAsync());
        Assert.Empty(await foreignRushesResponse.Content.ReadFromJsonAsync<RushDto[]>() ?? []);
        using var foreignRecord = new HttpRequestMessage(HttpMethod.Get, "/api/v1/training/rush/record");
        foreignRecord.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, outsider.Id));
        var foreignRecordResponse = await _client.SendAsync(foreignRecord);
        Assert.Equal(HttpStatusCode.NoContent, foreignRecordResponse.StatusCode);
        using var replay = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/rush/{rush.Id}/attempts") { Content = JsonContent.Create(new SubmitRushAttemptRequest(selectedPuzzleIds[0], "e2e4")) };
        replay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var replayResponse = await _client.SendAsync(replay);
        Assert.True(replayResponse.StatusCode == HttpStatusCode.Conflict, await replayResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RushAndBattleSelection_RotateUnseenPuzzlesAndBalanceTopics()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"rotation-admin-{Guid.NewGuid():N}@local.test", "Rotation admin", now);
        var player = UserAccount.Create($"rotation-player-{Guid.NewGuid():N}@local.test", "Rotation player", now);
        var opponent = UserAccount.Create($"rotation-opponent-{Guid.NewGuid():N}@local.test", "Rotation opponent", now);
        var rushTopics = Enumerable.Range(1, 2).Select(index => PuzzleTopic.Create($"ROT-R-T-{index}-{Guid.NewGuid():N}", $"Rush topic {index}", null, index, PublicationStatus.Active, now)).ToArray();
        var battleTopics = Enumerable.Range(1, 2).Select(index => PuzzleTopic.Create($"ROT-B-T-{index}-{Guid.NewGuid():N}", $"Battle topic {index}", null, index, PublicationStatus.Active, now)).ToArray();
        var rushPuzzles = rushTopics.SelectMany((topic, topicIndex) => Enumerable.Range(1, 2).Select(index => Puzzle.Create(topic.Id, $"ROT-R-P-{topicIndex}-{index}-{Guid.NewGuid():N}", $"Rush {topicIndex}-{index}", null, index, null, "1. e4", "e2e4", "e2e4", "e2e4", "Normal", null, PublicationStatus.Active, now))).ToArray();
        var battlePuzzles = battleTopics.SelectMany((topic, topicIndex) => Enumerable.Range(1, 2).Select(index => Puzzle.Create(topic.Id, $"ROT-B-P-{topicIndex}-{index}-{Guid.NewGuid():N}", $"Battle {topicIndex}-{index}", null, index, null, "1. e4", "e2e4", "e2e4", "e2e4", "Battle", null, PublicationStatus.Active, now))).ToArray();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, player, opponent); db.UserFriends.Add(UserFriend.Create(player.Id, opponent.Id, now)); db.PuzzleTopics.AddRange(rushTopics); db.PuzzleTopics.AddRange(battleTopics); db.Puzzles.AddRange(rushPuzzles); db.Puzzles.AddRange(battlePuzzles);
            await db.SaveChangesAsync();
        }
        var adminToken = CreateToken(SystemRole.Administrator, administrator.Id);
        using (var currentRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/training/battle-rush/configuration"))
        {
            currentRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
            var currentResponse = await _client.SendAsync(currentRequest);
            var current = currentResponse.StatusCode == HttpStatusCode.NoContent ? null : await currentResponse.Content.ReadFromJsonAsync<BattleRushConfigurationDto>();
            using var saveRequest = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/training/battle-rush/configuration") { Content = JsonContent.Create(new SaveBattleRushConfigurationRequest(3, 2, 2, current?.Revision)) };
            saveRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
            Assert.True((await _client.SendAsync(saveRequest)).IsSuccessStatusCode);
        }
        async Task<RushDto> CreateRushAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/training/rush") { Content = JsonContent.Create(new CreateRushRequest("Normal")) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
            var response = await _client.SendAsync(request); Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<RushDto>())!;
        }
        async Task<BattleRushDto> CreateBattleAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/training/battle-rush") { Content = JsonContent.Create(new CreateBattleRushRequest(opponent.Id, "Normal", "Friend")) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
            var response = await _client.SendAsync(request); Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<BattleRushDto>())!;
        }
        var firstRush = await CreateRushAsync(); var secondRush = await CreateRushAsync();
        Assert.Empty(firstRush.Puzzles.Select(item => item.Id).Intersect(secondRush.Puzzles.Select(item => item.Id)));
        Assert.Equal(2, firstRush.Puzzles.Select(item => item.TopicName).Distinct().Count());
        var firstBattle = await CreateBattleAsync(); var secondBattle = await CreateBattleAsync();
        Assert.Empty(firstBattle.Puzzles.Select(item => item.Id).Intersect(secondBattle.Puzzles.Select(item => item.Id)));
        Assert.Equal(2, firstBattle.Puzzles.Select(item => item.TopicName).Distinct().Count());
    }

    [Fact]
    public async Task Notifications_ArePrivateAndCannotBeMarkedReadByAnotherUser()
    {
        var now = DateTimeOffset.UtcNow;
        var recipient = UserAccount.Create($"notification-owner-{Guid.NewGuid():N}@local.test", "Notification owner", now);
        var outsider = UserAccount.Create($"notification-outsider-{Guid.NewGuid():N}@local.test", "Notification outsider", now);
        var notification = UserNotification.Create(recipient.Id, "classroom.open", "Aula abierta", "Tu sesión ya está disponible.", "/academias", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(recipient, outsider);
            db.UserNotifications.Add(notification);
            await db.SaveChangesAsync();
        }

        using var foreignList = new HttpRequestMessage(HttpMethod.Get, "/api/v1/notifications");
        foreignList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, outsider.Id));
        var foreignListResponse = await _client.SendAsync(foreignList);
        Assert.True(foreignListResponse.IsSuccessStatusCode, await foreignListResponse.Content.ReadAsStringAsync());
        Assert.Empty(await foreignListResponse.Content.ReadFromJsonAsync<UserNotificationDto[]>() ?? []);

        using var foreignRead = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/notifications/{notification.Id}/read");
        foreignRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignRead)).StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Null((await db.UserNotifications.SingleAsync(item => item.Id == notification.Id)).ReadAtUtc);
        }

        using var ownRead = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/notifications/{notification.Id}/read");
        ownRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, recipient.Id));
        Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(ownRead)).StatusCode);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.NotNull((await verificationDb.UserNotifications.SingleAsync(item => item.Id == notification.Id)).ReadAtUtc);
        var route = $"/api/v1/notifications/{notification.Id}/read";
        var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == route).ToArrayAsync();
        var auditSummary = string.Join("; ", audits.Select(item => $"{item.ActorUserId}:{item.StatusCode}"));
        Assert.True(audits.Any(item => item.ActorUserId == outsider.Id && item.Method == "POST" && item.StatusCode == StatusCodes.Status404NotFound), auditSummary);
        Assert.True(audits.Any(item => item.ActorUserId == recipient.Id && item.Method == "POST" && item.StatusCode == StatusCodes.Status204NoContent), auditSummary);
    }

    [Fact]
    public async Task AcademyOwner_CannotListOrReviewAnotherAcademysPayment()
    {
        var now = DateTimeOffset.UtcNow;
        var ownerA = UserAccount.Create($"payment-owner-a-{Guid.NewGuid():N}@local.test", "Payment owner A", now);
        var ownerB = UserAccount.Create($"payment-owner-b-{Guid.NewGuid():N}@local.test", "Payment owner B", now);
        var student = UserAccount.Create($"payment-student-{Guid.NewGuid():N}@local.test", "Payment student", now);
        var academy = Academy.Create($"PAY-{Guid.NewGuid():N}", "Academia de cobros", null, ownerA.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PAY-C-{Guid.NewGuid():N}", "Curso de cobros", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, ownerA.Id, "Oferta de cobros", null, now.AddDays(1), now.AddDays(30), 100m, 4, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        var payment = EnrollmentPayment.Submit(enrollment.Id, academy.Id, student.Id, enrollment.Amount, "REF-SEGURA-001", null, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(ownerA, ownerB, student);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.EnrollmentPayments.Add(payment);
            await db.SaveChangesAsync();
        }

        using var foreignList = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/payments");
        foreignList.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB.Id));
        var listed = await _client.SendAsync(foreignList);
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        Assert.Empty(await listed.Content.ReadFromJsonAsync<AcademyPaymentDto[]>() ?? []);

        using var foreignReview = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/payments/{payment.Id}/review") { Content = JsonContent.Create(new ReviewEnrollmentPaymentRequest(true, "Intento ajeno")) };
        foreignReview.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerB.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignReview)).StatusCode);

        using var emptyObservation = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/payments/{payment.Id}/review") { Content = JsonContent.Create(new ReviewEnrollmentPaymentRequest(false, null)) };
        emptyObservation.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(emptyObservation)).StatusCode);

        using var ownerReview = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/payments/{payment.Id}/review") { Content = JsonContent.Create(new ReviewEnrollmentPaymentRequest(true, "Pago validado")) };
        ownerReview.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.AcademyOwner, ownerA.Id));
        var approved = await _client.SendAsync(ownerReview);
        Assert.True(approved.IsSuccessStatusCode, await approved.Content.ReadAsStringAsync());
        var approvedPayment = (await approved.Content.ReadFromJsonAsync<AcademyPaymentDto>())!;
        Assert.Equal("Approved", approvedPayment.Status);
        Assert.Equal(ownerA.DisplayName, approvedPayment.ReviewedByName);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(PaymentStatus.Approved, (await verificationDb.EnrollmentPayments.SingleAsync(item => item.Id == payment.Id)).Status);
        Assert.Equal(EnrollmentStatus.Active, (await verificationDb.Enrollments.SingleAsync(item => item.Id == enrollment.Id)).Status);
        var route = $"/api/v1/admin/payments/{payment.Id}/review";
        var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == route).ToArrayAsync();
        var auditSummary = string.Join("; ", audits.Select(item => $"{item.ActorUserId}:{item.Method}:{item.StatusCode}"));
        Assert.True(audits.Any(item => item.ActorUserId == ownerB.Id && item.Method == "PUT" && item.StatusCode == StatusCodes.Status404NotFound), auditSummary);
        Assert.True(audits.Any(item => item.ActorUserId == ownerA.Id && item.Method == "PUT" && item.StatusCode == StatusCodes.Status200OK), auditSummary);
    }

    [Fact]
    public async Task Administrator_CanListAndReviewPaymentsForAnotherAcademy()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"payment-admin-owner-{Guid.NewGuid():N}@local.test", "Payment owner", now);
        var student = UserAccount.Create($"payment-admin-student-{Guid.NewGuid():N}@local.test", "Payment student", now);
        var administrator = UserAccount.Create($"payment-admin-{Guid.NewGuid():N}@local.test", "Payment administrator", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var academy = Academy.Create($"PAY-ADMIN-{Guid.NewGuid():N}", "Academia administrativa", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PAY-ADMIN-C-{Guid.NewGuid():N}", "Curso administrativo", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta administrativa", null, now.AddDays(1), now.AddDays(30), 80m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        var payment = EnrollmentPayment.Submit(enrollment.Id, academy.Id, student.Id, enrollment.Amount, "REF-ADMIN-001", null, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student, administrator);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.EnrollmentPayments.Add(payment);
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.Administrator, administrator.Id);
        using var list = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/payments");
        list.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var listResponse = await _client.SendAsync(list);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Contains(await listResponse.Content.ReadFromJsonAsync<AcademyPaymentDto[]>() ?? [], item => item.Id == payment.Id && item.AcademyId == academy.Id);

        using var review = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/payments/{payment.Id}/review") { Content = JsonContent.Create(new ReviewEnrollmentPaymentRequest(true, "Revisado por administración global")) };
        review.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var reviewResponse = await _client.SendAsync(review);
        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
        Assert.Equal("Approved", (await reviewResponse.Content.ReadFromJsonAsync<AcademyPaymentDto>())!.Status);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(PaymentStatus.Approved, (await verificationDb.EnrollmentPayments.SingleAsync(item => item.Id == payment.Id)).Status);
        Assert.Equal(EnrollmentStatus.Active, (await verificationDb.Enrollments.SingleAsync(item => item.Id == enrollment.Id)).Status);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id && item.Route == $"/api/v1/admin/payments/{payment.Id}/review").ToArrayAsync(), item => item.Method == "PUT" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task NotificationOutbox_PersistsThenPublishesExactlyOnce()
    {
        var recipient = UserAccount.Create($"notification-{Guid.NewGuid():N}@local.test", "Receptor notificación", DateTimeOffset.UtcNow);
        var notification = UserNotification.Create(recipient.Id, "classroom.open", "Aula abierta", "La sesión ya está disponible.", "/academias", DateTimeOffset.UtcNow);
        var outbox = NotificationOutboxMessage.Create(notification, DateTimeOffset.UtcNow);
        _factory.Services.GetRequiredService<RecordingNotificationPublisher>().Reset();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(recipient);
            db.UserNotifications.Add(notification);
            db.NotificationOutboxMessages.Add(outbox);
            await db.SaveChangesAsync();
            var dispatcher = scope.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
            Assert.True(await dispatcher.DispatchBatchAsync(CancellationToken.None) >= 1);
        }
        var published = _factory.Services.GetRequiredService<RecordingNotificationPublisher>().Messages
            .Where(message => message.Notification.Id == notification.Id).ToArray();
        Assert.Single(published);
        Assert.Equal(recipient.Id, published[0].RecipientUserId);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var stored = await verificationDb.NotificationOutboxMessages.SingleAsync(item => item.Id == outbox.Id);
        Assert.NotNull(stored.DeliveredAtUtc);
        Assert.Null(stored.DispatchLeaseId);
        Assert.Equal(0, stored.AttemptCount);
    }

    [Fact]
    public async Task NotificationTargets_SuppressHistoricUnsafePathInHttpAndRealtimeProjection()
    {
        var recipient = UserAccount.Create($"notification-target-{Guid.NewGuid():N}@local.test", "Receptor destino", DateTimeOffset.UtcNow);
        var notification = UserNotification.Create(recipient.Id, "historic.notice", "Aviso histórico", "El valor persistido requiere revisión.", "https://untrusted.example/next", DateTimeOffset.UtcNow);
        var outbox = NotificationOutboxMessage.Create(notification, DateTimeOffset.UtcNow);
        var publisher = _factory.Services.GetRequiredService<RecordingNotificationPublisher>();
        publisher.Reset();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(recipient);
            db.UserNotifications.Add(notification);
            db.NotificationOutboxMessages.Add(outbox);
            await db.SaveChangesAsync();
            Assert.True(await scope.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>().DispatchBatchAsync(CancellationToken.None) >= 1);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/notifications");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, recipient.Id));
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var listed = await response.Content.ReadFromJsonAsync<UserNotificationDto[]>() ?? [];
        Assert.Null(Assert.Single(listed, item => item.Id == notification.Id).TargetPath);
        Assert.Null(Assert.Single(publisher.Messages, message => message.Notification.Id == notification.Id).Notification.TargetPath);
    }

    [Fact]
    public async Task NotificationOutbox_RetriesAfterPublisherFailureWithoutLosingTheMessage()
    {
        var recipient = UserAccount.Create($"notification-retry-{Guid.NewGuid():N}@local.test", "Receptor reintento", DateTimeOffset.UtcNow);
        var notification = UserNotification.Create(recipient.Id, "payment.approved", "Pago aprobado", "Tu matrícula está activa.", "/pagos", DateTimeOffset.UtcNow);
        var outbox = NotificationOutboxMessage.Create(notification, DateTimeOffset.UtcNow);
        var publisher = _factory.Services.GetRequiredService<RecordingNotificationPublisher>();
        publisher.Reset();
        publisher.FailNextPublish(notification.Id);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(recipient);
            db.UserNotifications.Add(notification);
            db.NotificationOutboxMessages.Add(outbox);
            await db.SaveChangesAsync();
            var dispatcher = scope.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
            await dispatcher.DispatchBatchAsync(CancellationToken.None);
            var failed = await db.NotificationOutboxMessages.SingleAsync(item => item.Id == outbox.Id);
            Assert.Null(failed.DeliveredAtUtc);
            Assert.Null(failed.DispatchLeaseId);
            Assert.Equal(1, failed.AttemptCount);
            Assert.Contains("planned", failed.LastError, StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(failed.NextAttemptAtUtc);
            await dispatcher.DispatchBatchAsync(CancellationToken.None);
            await Task.Delay(TimeSpan.FromSeconds(1.1));
            Assert.True(await dispatcher.DispatchBatchAsync(CancellationToken.None) >= 1);
        }
        var published = publisher.Messages.Where(message => message.Notification.Id == notification.Id).ToArray();
        Assert.Single(published);
        Assert.Equal(notification.Id, published[0].Notification.Id);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var stored = await verificationDb.NotificationOutboxMessages.SingleAsync(item => item.Id == outbox.Id);
        Assert.NotNull(stored.DeliveredAtUtc);
        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.LastError);
    }

    [Fact]
    public async Task NotificationOutboxMetrics_ReportSucceededAndFailedPublishesWithoutRecipientData()
    {
        var measurements = new System.Collections.Concurrent.ConcurrentQueue<Dictionary<string, object?>>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == "ChessFace.Notifications" && instrument.Name == "chess.notification.outbox.deliveries") meterListener.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((instrument, _, tags, _) =>
        {
            if (instrument.Name != "chess.notification.outbox.deliveries") return;
            var copiedTags = new Dictionary<string, object?>();
            foreach (var tag in tags) copiedTags[tag.Key] = tag.Value;
            measurements.Enqueue(copiedTags);
        });
        listener.Start();

        var recipient = UserAccount.Create($"notification-metrics-{Guid.NewGuid():N}@local.test", "Receptor métrica", DateTimeOffset.UtcNow);
        var notification = UserNotification.Create(recipient.Id, "classroom.open", "Aula abierta", "La sesión está disponible.", "/academias", DateTimeOffset.UtcNow);
        var outbox = NotificationOutboxMessage.Create(notification, DateTimeOffset.UtcNow);
        var publisher = _factory.Services.GetRequiredService<RecordingNotificationPublisher>();
        publisher.Reset();
        publisher.FailNextPublish(notification.Id);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var pendingFromEarlierScenarios = await db.NotificationOutboxMessages.Where(item => item.DeliveredAtUtc == null).ToListAsync();
            db.NotificationOutboxMessages.RemoveRange(pendingFromEarlierScenarios);
            await db.SaveChangesAsync();
            db.Users.Add(recipient); db.UserNotifications.Add(notification); db.NotificationOutboxMessages.Add(outbox);
            await db.SaveChangesAsync();
            var dispatcher = scope.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
            Assert.Equal(0, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            await Task.Delay(TimeSpan.FromSeconds(1.1));
            Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
        }

        Assert.Contains(measurements, tags => tags.TryGetValue("outcome", out var outcome) && Equals("failed", outcome));
        Assert.Contains(measurements, tags => tags.TryGetValue("outcome", out var outcome) && Equals("succeeded", outcome));
        Assert.All(measurements, tags => Assert.DoesNotContain(tags.Keys, key => key.Contains("recipient", StringComparison.OrdinalIgnoreCase) || key.Contains("notification", StringComparison.OrdinalIgnoreCase) || key.Contains("id", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task NotificationOutbox_ConcurrentDispatchersDeliverTheSameMessageOnlyOnce()
    {
        var recipient = UserAccount.Create($"notification-concurrent-{Guid.NewGuid():N}@local.test", "Receptor concurrente", DateTimeOffset.UtcNow);
        var notification = UserNotification.Create(recipient.Id, "classroom.assignment", "Nueva tarea", "Tienes un nuevo ejercicio.", "/academias", DateTimeOffset.UtcNow);
        var outbox = NotificationOutboxMessage.Create(notification, DateTimeOffset.UtcNow);
        var publisher = _factory.Services.GetRequiredService<RecordingNotificationPublisher>();
        publisher.Reset();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            // The shared in-memory fixture intentionally exercises real producers. Isolate this
            // lease race from any earlier durable, undelivered notification.
            var pendingFromEarlierScenarios = await db.NotificationOutboxMessages.Where(item => item.DeliveredAtUtc == null).ToListAsync();
            db.NotificationOutboxMessages.RemoveRange(pendingFromEarlierScenarios);
            await db.SaveChangesAsync();
            db.Users.Add(recipient); db.UserNotifications.Add(notification); db.NotificationOutboxMessages.Add(outbox);
            await db.SaveChangesAsync();
        }
        async Task<int> DispatchAsync()
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>().DispatchBatchAsync(CancellationToken.None);
        }
        var results = await Task.WhenAll(DispatchAsync(), DispatchAsync());
        Assert.Equal(1, results.Sum());
        Assert.Single(publisher.Messages.ToArray());
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var stored = await verificationDb.NotificationOutboxMessages.SingleAsync(item => item.Id == outbox.Id);
        Assert.NotNull(stored.DeliveredAtUtc);
        Assert.Null(stored.DispatchLeaseId);
    }

    [Fact]
    public async Task Studies_IsolatePrivateStudyReadsAndWritesBetweenAuthenticatedOwners()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"study-owner-{Guid.NewGuid():N}@local.test", "Study owner", now);
        var outsider = UserAccount.Create($"study-outsider-{Guid.NewGuid():N}@local.test", "Study outsider", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, outsider);
            await db.SaveChangesAsync();
        }

        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/studies") { Content = JsonContent.Create(new SaveStudyRequest("Estudio privado", "Solo su dueño puede verlo.", "Private", "Active")) };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        var createdResponse = await _client.SendAsync(create);
        Assert.Equal(HttpStatusCode.OK, createdResponse.StatusCode);
        var created = (await createdResponse.Content.ReadFromJsonAsync<StudyDto>())!;

        using var listMine = new HttpRequestMessage(HttpMethod.Get, "/api/v1/studies/mine");
        listMine.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Empty(await (await _client.SendAsync(listMine)).Content.ReadFromJsonAsync<StudyDto[]>() ?? []);

        using var foreignRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/studies/{created.Id}");
        foreignRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignRead)).StatusCode);

        using var foreignUpdate = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/studies/{created.Id}") { Content = JsonContent.Create(new SaveStudyRequest("Secuestro", "No debe persistir.", "Public", "Active")) };
        foreignUpdate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignUpdate)).StatusCode);

        using var foreignChapter = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/studies/{created.Id}/chapters") { Content = JsonContent.Create(new SaveStudyChapterRequest("Capítulo ajeno", "", "", "White", 0)) };
        foreignChapter.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignChapter)).StatusCode);

        using var invalidOwnerChapter = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/studies/{created.Id}/chapters") { Content = JsonContent.Create(new SaveStudyChapterRequest("Posición inválida", "esto no es FEN", "*", "white", 0)) };
        invalidOwnerChapter.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(invalidOwnerChapter)).StatusCode);

        const string initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        using var invalidPgnOwnerChapter = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/studies/{created.Id}/chapters") { Content = JsonContent.Create(new SaveStudyChapterRequest("PGN inválido", initialFen, "1. e9", "white", 0)) };
        invalidPgnOwnerChapter.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        var invalidPgnResponse = await _client.SendAsync(invalidPgnOwnerChapter);
        Assert.Equal(HttpStatusCode.BadRequest, invalidPgnResponse.StatusCode);
        Assert.Contains("study.invalid_pgn", await invalidPgnResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        const string blackToMoveFen = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1";
        using var pgnFromWrongInitialPosition = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/studies/{created.Id}/chapters") { Content = JsonContent.Create(new SaveStudyChapterRequest("PGN desde posición errónea", blackToMoveFen, "1. e4", "white", 0)) };
        pgnFromWrongInitialPosition.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        var pgnFromWrongInitialPositionResponse = await _client.SendAsync(pgnFromWrongInitialPosition);
        Assert.Equal(HttpStatusCode.BadRequest, pgnFromWrongInitialPositionResponse.StatusCode);
        Assert.Contains("study.invalid_pgn", await pgnFromWrongInitialPositionResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        using var ownerChapter = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/studies/{created.Id}/chapters") { Content = JsonContent.Create(new SaveStudyChapterRequest("Inicial", initialFen, "*", "white", 0)) };
        ownerChapter.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        var withChapter = await _client.SendAsync(ownerChapter);
        Assert.Equal(HttpStatusCode.OK, withChapter.StatusCode);
        var chapterId = (await withChapter.Content.ReadFromJsonAsync<StudyDto>())!.Chapters.Single().Id;

        var legacyCompatiblePgn = $"[SetUp \"1\"]\n[FEN \"{initialFen}\"]\n\n1. b3 b6 2. c3 c6 *";
        using var compatibleHeaderChapter = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/studies/{created.Id}/chapters") { Content = JsonContent.Create(new SaveStudyChapterRequest("Línea con cabecera FEN", initialFen, legacyCompatiblePgn, "white", 2)) };
        compatibleHeaderChapter.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(compatibleHeaderChapter)).StatusCode);

        const string legacyEndgameFen = "7k/8/8/7r/8/1R6/8/1K6 w - - 0 1";
        using var compatibleEndgameChapter = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/studies/{created.Id}/chapters") { Content = JsonContent.Create(new SaveStudyChapterRequest("Final de torres", legacyEndgameFen, "1. Rb4 Rc5 2. Kb2 Kh7 *", "white", 3)) };
        compatibleEndgameChapter.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(compatibleEndgameChapter)).StatusCode);

        using var foreignChapterUpdate = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/studies/{created.Id}/chapters/{chapterId}") { Content = JsonContent.Create(new SaveStudyChapterRequest("Secuestrado", initialFen, "1. e4", "black", 1)) };
        foreignChapterUpdate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignChapterUpdate)).StatusCode);

        using var ownerChapterUpdate = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/studies/{created.Id}/chapters/{chapterId}") { Content = JsonContent.Create(new SaveStudyChapterRequest("Posición editada", initialFen, "1. e4", "black", 1)) };
        ownerChapterUpdate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(ownerChapterUpdate)).StatusCode);

        using var ownerRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/studies/{created.Id}");
        ownerRead.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        var ownerStudy = (await (await _client.SendAsync(ownerRead)).Content.ReadFromJsonAsync<StudyDto>())!;
        Assert.Equal("Estudio privado", ownerStudy.Title);
        var editedChapter = ownerStudy.Chapters.Single(chapter => chapter.Id == chapterId);
        Assert.Equal("Posición editada", editedChapter.Name);
        Assert.Equal("1. e4", editedChapter.Pgn);
        Assert.Equal("black", editedChapter.Orientation);
        Assert.Equal(1, editedChapter.SortOrder);

        using var foreignChapterDelete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/studies/{created.Id}/chapters/{chapterId}");
        foreignChapterDelete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignChapterDelete)).StatusCode);

        using var ownerChapterDelete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/studies/{created.Id}/chapters/{chapterId}");
        ownerChapterDelete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        var afterDelete = await _client.SendAsync(ownerChapterDelete);
        Assert.Equal(HttpStatusCode.OK, afterDelete.StatusCode);
        Assert.DoesNotContain((await afterDelete.Content.ReadFromJsonAsync<StudyDto>())!.Chapters, chapter => chapter.Id == chapterId);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var updateRoute = $"/api/v1/studies/{created.Id}";
        var chapterRoute = $"/api/v1/studies/{created.Id}/chapters";
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == updateRoute).ToArrayAsync(), item => item.ActorUserId == outsider.Id && item.Method == "PUT" && item.StatusCode == StatusCodes.Status404NotFound);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == chapterRoute).ToArrayAsync(), item => item.ActorUserId == outsider.Id && item.Method == "POST" && item.StatusCode == StatusCodes.Status404NotFound);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == $"{chapterRoute}/{chapterId}").ToArrayAsync(), item => item.ActorUserId == outsider.Id && item.Method == "PUT" && item.StatusCode == StatusCodes.Status404NotFound);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == $"{chapterRoute}/{chapterId}").ToArrayAsync(), item => item.ActorUserId == outsider.Id && item.Method == "DELETE" && item.StatusCode == StatusCodes.Status404NotFound);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == $"{chapterRoute}/{chapterId}").ToArrayAsync(), item => item.ActorUserId == owner.Id && item.Method == "DELETE" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task StudyOwner_CanGrantAndRevokePrivateActiveGuestCollaboration()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"study-guest-owner-{suffix}@local.test", "Propietaria de estudio", now);
        var guest = UserAccount.Create($"study-guest-editor-{suffix}@local.test", "Invitada editora", now);
        var outsider = UserAccount.Create($"study-guest-outsider-{suffix}@local.test", "Persona externa", now);
        var study = Study.Create(owner.Id, "Estudio compartido", "Privado y activo", StudyVisibility.Private, PublicationStatus.Active, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, guest, outsider); db.Studies.Add(study);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, Guid actor, object? content = null)
        {
            var request = new HttpRequestMessage(method, route);
            if (content is not null) request.Content = JsonContent.Create(content);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actor));
            return await _client.SendAsync(request);
        }

        using (var initialRead = await SendAsync(HttpMethod.Get, $"/api/v1/studies/{study.Id}", guest.Id))
            Assert.Equal(HttpStatusCode.NotFound, initialRead.StatusCode);
        using (var grant = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/guests", owner.Id, new SaveStudyGuestRequest(guest.Id)))
        {
            Assert.Equal(HttpStatusCode.OK, grant.StatusCode);
            Assert.Contains((await grant.Content.ReadFromJsonAsync<StudyGuestDto[]>())!, item => item.UserId == guest.Id && item.IsActive);
        }
        using (var shared = await SendAsync(HttpMethod.Get, "/api/v1/studies/shared", guest.Id))
            Assert.Contains((await shared.Content.ReadFromJsonAsync<StudyDto[]>())!, item => item.Id == study.Id);
        using (var guestRead = await SendAsync(HttpMethod.Get, $"/api/v1/studies/{study.Id}", guest.Id))
            Assert.Equal(HttpStatusCode.OK, guestRead.StatusCode);

        const string fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var missingGuestId = Guid.NewGuid();
        using (var missingGuest = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/guests", owner.Id, new SaveStudyGuestRequest(missingGuestId)))
            Assert.Equal(HttpStatusCode.NotFound, missingGuest.StatusCode);
        var missingChapterId = Guid.NewGuid();
        using (var missingChapter = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters/{missingChapterId}/variations", owner.Id, new SaveStudyVariationRequest(null, "Capítulo inexistente", fen, "*", "white", 0)))
            Assert.Equal(HttpStatusCode.NotFound, missingChapter.StatusCode);
        Guid guestChapterId;
        using (var guestChapter = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters", guest.Id, new SaveStudyChapterRequest("Aporte de invitada", fen, "*", "white", 0)))
        {
            Assert.Equal(HttpStatusCode.OK, guestChapter.StatusCode);
            guestChapterId = (await guestChapter.Content.ReadFromJsonAsync<StudyDto>())!.Chapters.Single().Id;
        }
        using (var guestRewrite = await SendAsync(HttpMethod.Put, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}", guest.Id, new SaveStudyChapterRequest("Reescritura", fen, "1. e4", "black", 0)))
            Assert.Equal(HttpStatusCode.NotFound, guestRewrite.StatusCode);
        Guid rootVariationId;
        Guid childVariationId;
        using (var ownerVariation = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations", owner.Id, new SaveStudyVariationRequest(null, "Alternativa", fen, "1. d4", "white", 0)))
        {
            Assert.Equal(HttpStatusCode.OK, ownerVariation.StatusCode);
            rootVariationId = Assert.Single((await ownerVariation.Content.ReadFromJsonAsync<StudyDto>())!.Chapters.Single().Variations).Id;
        }
        using (var missingParentVariation = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations", owner.Id, new SaveStudyVariationRequest(Guid.NewGuid(), "Padre inexistente", fen, "1. c4", "white", 1)))
            Assert.Equal(HttpStatusCode.NotFound, missingParentVariation.StatusCode);
        using (var missingVariation = await SendAsync(HttpMethod.Put, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations/{Guid.NewGuid()}", owner.Id, new SaveStudyVariationRequest(null, "Variación inexistente", fen, "1. c4", "white", 1)))
            Assert.Equal(HttpStatusCode.NotFound, missingVariation.StatusCode);
        using (var ownerChildVariation = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations", owner.Id, new SaveStudyVariationRequest(rootVariationId, "Respuesta", fen, "1. d4 d5", "black", 0)))
        {
            Assert.Equal(HttpStatusCode.OK, ownerChildVariation.StatusCode);
            var variations = (await ownerChildVariation.Content.ReadFromJsonAsync<StudyDto>())!.Chapters.Single().Variations;
            Assert.Equal(2, variations.Count);
            childVariationId = Assert.Single(variations, variation => variation.ParentVariationId == rootVariationId && variation.Name == "Respuesta").Id;
        }
        using (var duplicateRootOrder = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations", owner.Id, new SaveStudyVariationRequest(null, "Orden repetido", fen, "1. c4", "white", 0)))
            Assert.Equal(HttpStatusCode.BadRequest, duplicateRootOrder.StatusCode);
        using (var cycle = await SendAsync(HttpMethod.Put, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations/{rootVariationId}", owner.Id, new SaveStudyVariationRequest(childVariationId, "Alternativa", fen, "1. d4", "white", 0)))
            Assert.Equal(HttpStatusCode.BadRequest, cycle.StatusCode);
        using (var parentDelete = await SendAsync(HttpMethod.Delete, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations/{rootVariationId}", owner.Id))
            Assert.Equal(HttpStatusCode.BadRequest, parentDelete.StatusCode);
        using (var childDelete = await SendAsync(HttpMethod.Delete, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations/{childVariationId}", owner.Id))
            Assert.Equal(HttpStatusCode.OK, childDelete.StatusCode);
        using (var guestVariation = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters/{guestChapterId}/variations", guest.Id, new SaveStudyVariationRequest(null, "No permitido", fen, "1. c4", "white", 1)))
            Assert.Equal(HttpStatusCode.NotFound, guestVariation.StatusCode);
        using (var outsiderChapter = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters", outsider.Id, new SaveStudyChapterRequest("No permitido", fen, "*", "white", 1)))
            Assert.Equal(HttpStatusCode.NotFound, outsiderChapter.StatusCode);
        using (var revoke = await SendAsync(HttpMethod.Delete, $"/api/v1/studies/{study.Id}/guests/{guest.Id}", owner.Id))
            Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        using (var revokedRead = await SendAsync(HttpMethod.Get, $"/api/v1/studies/{study.Id}", guest.Id))
            Assert.Equal(HttpStatusCode.NotFound, revokedRead.StatusCode);
        using (var revokedChapter = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters", guest.Id, new SaveStudyChapterRequest("Después de revocación", fen, "*", "white", 1)))
            Assert.Equal(HttpStatusCode.NotFound, revokedChapter.StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.False((await verificationDb.StudyGuests.SingleAsync(item => item.StudyId == study.Id && item.UserId == guest.Id)).IsActive);
        Assert.Single(await verificationDb.StudyChapters.Where(item => item.StudyId == study.Id).ToArrayAsync());
        Assert.Single(await verificationDb.StudyVariations.Where(item => item.StudyChapterId == guestChapterId).ToArrayAsync());
        var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route.Contains($"/studies/{study.Id}")).ToArrayAsync();
        Assert.Contains(audits, item => item.ActorUserId == owner.Id && item.Method == "POST" && item.Route.EndsWith("/guests", StringComparison.Ordinal) && item.StatusCode == StatusCodes.Status200OK);
        Assert.Contains(audits, item => item.ActorUserId == owner.Id && item.Method == "POST" && item.Route.EndsWith($"/chapters/{guestChapterId}/variations", StringComparison.Ordinal) && item.StatusCode == StatusCodes.Status200OK);
        Assert.Contains(audits, item => item.ActorUserId == guest.Id && item.Method == "POST" && item.Route.EndsWith($"/chapters/{guestChapterId}/variations", StringComparison.Ordinal) && item.StatusCode == StatusCodes.Status404NotFound);
        Assert.Contains(audits, item => item.ActorUserId == owner.Id && item.Method == "DELETE" && item.StatusCode == StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task StudyReader_CanViewButCannotEditAndTemporaryLinkExpiresOrRevokes()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"study-reader-owner-{suffix}@local.test", "Propietaria", now);
        var reader = UserAccount.Create($"study-reader-{suffix}@local.test", "Lectora", now);
        var study = Study.Create(owner.Id, "Estudio privado", "Solo lectura", StudyVisibility.Private, PublicationStatus.Active, now);
        var chapter = StudyChapter.Create(study.Id, "Inicio", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", "*", "white", 0);
        using (var setup = _factory.Services.CreateScope()) { var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>(); db.Users.AddRange(owner, reader); db.Studies.Add(study); db.StudyChapters.Add(chapter); await db.SaveChangesAsync(); }
        async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, Guid actor, object? body = null) { var request = new HttpRequestMessage(method, route); if (body is not null) request.Content = JsonContent.Create(body); request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actor)); return await _client.SendAsync(request); }

        using (var grant = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/guests", owner.Id, new SaveStudyGuestRequest(reader.Id, "Reader")))
        {
            Assert.Equal(HttpStatusCode.OK, grant.StatusCode);
            Assert.Contains((await grant.Content.ReadFromJsonAsync<StudyGuestDto[]>())!, item => item.UserId == reader.Id && item.Role == "Reader");
        }
        using (var read = await SendAsync(HttpMethod.Get, $"/api/v1/studies/{study.Id}", reader.Id)) Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        using (var write = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/chapters", reader.Id, new SaveStudyChapterRequest("No permitido", chapter.Fen, "*", "white", 1))) Assert.Equal(HttpStatusCode.NotFound, write.StatusCode);
        CreatedStudyShareLinkDto link;
        using (var createLink = await SendAsync(HttpMethod.Post, $"/api/v1/studies/{study.Id}/share-links", owner.Id, new CreateStudyShareLinkRequest(1))) { Assert.Equal(HttpStatusCode.OK, createLink.StatusCode); link = (await createLink.Content.ReadFromJsonAsync<CreatedStudyShareLinkDto>())!; }
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/v1/studies/shared/{link.Token}")).StatusCode);
        using (var revoke = await SendAsync(HttpMethod.Delete, $"/api/v1/studies/{study.Id}/share-links/{link.Id}", owner.Id)) Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/studies/shared/{link.Token}")).StatusCode);
    }

    [Fact]
    public async Task ClassroomAssignmentReview_IsIdempotentForBackofficeAndTeaching()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"assignment-owner-{suffix}@local.test", "Propietario de tarea", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        owner.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"assignment-student-{suffix}@local.test", "Alumno notificado", now);
        var academy = Academy.Create($"ASSIGN-{suffix}", "Academia de tarea", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"ASSIGN-C-{suffix}", "Curso de tarea", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta de tarea", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 0, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddHours(1), now.AddHours(2), "meet.test");
        session.Open();
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, 2, now);
        var topic = PuzzleTopic.Create($"ASSIGN-T-{suffix}", "Tema de tarea", null, 0, PublicationStatus.Active, now);
        const string assignedFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var puzzle = Puzzle.Create(topic.Id, $"ASSIGN-P-{suffix}", "Ejercicio notificado", null, 0, assignedFen, "1. e4", "e2e4", "e2e4", "e2e4", "Training", "Pista original", PublicationStatus.Active, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session); db.Enrollments.Add(enrollment); db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle);
            await db.SaveChangesAsync();
        }

        async Task<ClassroomAssignmentDto> CreateAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/assignments") { Content = JsonContent.Create(new CreateClassroomAssignmentRequest(puzzle.Id, null, 2)) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<ClassroomAssignmentDto>())!;
        }

        var realtime = _factory.Services.GetRequiredService<RecordingClassroomRealtimePublisher>();
        realtime.Reset();
        var first = await CreateAsync();
        var createdEvent = Assert.Single(realtime.AssignmentChanges);
        Assert.Equal(first.Id, createdEvent.ClassroomAssignmentId);
        Assert.Equal(first.StartsAtUtc, createdEvent.StartsAtUtc);
        Assert.Equal(first.DueAtUtc, createdEvent.DueAtUtc);
        Assert.Equal(first.DurationMinutes, createdEvent.DurationMinutes);
        var replay = await CreateAsync();
        Assert.Equal(first.Id, replay.Id);
        Assert.Equal(assignedFen, first.PuzzleFenSnapshot);
        Assert.Equal(session.CurrentFen, first.BoardFenSnapshot);
        Assert.Equal("preloaded", first.Source);
        Assert.Equal(3, first.DurationMinutes);
        Assert.NotNull(first.StartsAtUtc);
        Assert.NotNull(first.DueAtUtc);
        Assert.Equal(first.StartsAtUtc.Value.AddMinutes(first.DurationMinutes), first.DueAtUtc.Value);
        using (var pendingAttempt = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/assignments/{first.Id}/attempts") { Content = JsonContent.Create(new SubmitClassroomAssignmentAttemptRequest("e2e4")) })
        {
            pendingAttempt.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            using var pendingResponse = await _client.SendAsync(pendingAttempt);
            Assert.Equal(HttpStatusCode.Conflict, pendingResponse.StatusCode);
            var pendingProblem = (await pendingResponse.Content.ReadFromJsonAsync<ProblemDetails>())!;
            Assert.True(pendingProblem.Extensions.TryGetValue("code", out var pendingCode));
            Assert.Equal("learning.assignment_not_started", pendingCode?.ToString());
        }
        using (var mutateCatalog = _factory.Services.CreateScope())
        {
            var db = mutateCatalog.ServiceProvider.GetRequiredService<ChessDbContext>();
            var mutablePuzzle = await db.Puzzles.SingleAsync(item => item.Id == puzzle.Id);
            mutablePuzzle.UpdateConfiguration(0, "4k3/8/8/8/8/8/8/4K3 w - - 0 1", "1. Ke2", "e1e2", "e1e2", "e1e2", "Training", "Pista modificada");
            var expiredAssignment = await db.ClassroomAssignments.SingleAsync(item => item.Id == first.Id);
            db.Entry(expiredAssignment).Property(item => item.StartsAtUtc).CurrentValue = now.AddMinutes(-2);
            db.Entry(expiredAssignment).Property(item => item.DurationMinutes).CurrentValue = 1;
            db.Entry(expiredAssignment).Property(item => item.DueAtUtc).CurrentValue = now.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        using (var expiredAttempt = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/assignments/{first.Id}/attempts") { Content = JsonContent.Create(new SubmitClassroomAssignmentAttemptRequest("e2e4")) })
        {
            expiredAttempt.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            using var expiredResponse = await _client.SendAsync(expiredAttempt);
            Assert.Equal(HttpStatusCode.Conflict, expiredResponse.StatusCode);
            var expiredProblem = (await expiredResponse.Content.ReadFromJsonAsync<ProblemDetails>())!;
            Assert.True(expiredProblem.Extensions.TryGetValue("code", out var expiredCode));
            Assert.Equal("learning.assignment_expired", expiredCode?.ToString());
        }
        using (var mine = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/mine"))
        {
            mine.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            using var mineResponse = await _client.SendAsync(mine);
            Assert.Equal(HttpStatusCode.OK, mineResponse.StatusCode);
            var learning = (await mineResponse.Content.ReadFromJsonAsync<StudentEnrollmentDto[]>())!;
            var assigned = Assert.Single(Assert.Single(learning).Sessions.SelectMany(item => item.Assignments));
            Assert.Equal(assignedFen, assigned.InitialFen);
            Assert.Equal("Pista original", assigned.Hint);
            Assert.Equal(session.CurrentFen, assigned.ReturnBoardFen);
            Assert.Equal(1, assigned.DurationMinutes);
            Assert.Equal(now.AddMinutes(-2), assigned.StartsAtUtc);
            Assert.Equal(now.AddMinutes(-1), assigned.DueAtUtc);
        }
        var attempt = ClassroomAssignmentAttempt.Create(first.Id, student.Id, 1, "e2e4", true, now, 100m);
        var criterion = ClassroomAssignmentRubricCriterion.Create(first.Id, "Precisión", "Secuencia correcta", 100m, 1);
        using (var setupAttempt = _factory.Services.CreateScope())
        {
            var db = setupAttempt.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.ClassroomAssignmentAttempts.Add(attempt); db.ClassroomAssignmentRubricCriteria.Add(criterion); await db.SaveChangesAsync();
        }
        async Task ReviewAsync()
        {
            using var review = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/academies/{academy.Id}/offerings/{offering.Id}/classroom-sessions/{session.Id}/assignments/{first.Id}/attempts/{attempt.Id}/feedback") { Content = JsonContent.Create(new UpdateClassroomAssignmentAttemptFeedbackRequest("Excelente secuencia.", [new ClassroomAssignmentAttemptRubricScoreRequest(criterion.Id, 95m, "Casi perfecto.")])) };
            review.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(review)).StatusCode);
        }
        await ReviewAsync();
        await ReviewAsync();
        async Task ReviewAsTeacherAsync()
        {
            using var review = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/assignments/{first.Id}/attempts/{attempt.Id}/feedback") { Content = JsonContent.Create(new UpdateClassroomAssignmentAttemptFeedbackRequest("Retroalimentación docente.", [new ClassroomAssignmentAttemptRubricScoreRequest(criterion.Id, 90m, "Ajusta el orden final.")])) };
            review.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, owner.Id));
            Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(review)).StatusCode);
        }
        await ReviewAsTeacherAsync();
        await ReviewAsTeacherAsync();
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.ClassroomAssignments.Where(item => item.ClassroomSessionId == session.Id && item.PuzzleId == puzzle.Id).ToArrayAsync());
        var assignmentNotification = Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == student.Id && item.Type == "classroom.assignment").ToArrayAsync());
        Assert.Equal($"/academias/aula/{enrollment.Id}", assignmentNotification.TargetPath);
        var persistedAssignment = await verificationDb.ClassroomAssignments.SingleAsync(item => item.Id == first.Id);
        Assert.Equal(assignedFen, persistedAssignment.PuzzleFenSnapshot);
        Assert.Equal("Pista original", persistedAssignment.PuzzleHintSnapshot);
        Assert.Equal(3, (await verificationDb.NotificationOutboxMessages.Where(item => item.RecipientUserId == student.Id).ToArrayAsync()).Length);
        Assert.Equal("Retroalimentación docente.", (await verificationDb.ClassroomAssignmentAttempts.SingleAsync(item => item.Id == attempt.Id)).TeacherFeedback);
        Assert.Equal(90m, (await verificationDb.ClassroomAssignmentAttemptRubricScores.SingleAsync(item => item.ClassroomAssignmentAttemptId == attempt.Id)).Score);
        Assert.Equal(2, (await verificationDb.UserNotifications.Where(item => item.RecipientUserId == student.Id && item.Type == "classroom.review").ToArrayAsync()).Length);
    }

    private static string CreateToken(Chess.Domain.Identity.SystemRole role, Guid? subject = null, DateTime? expiresAtUtc = null)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, (subject ?? Guid.NewGuid()).ToString()),
            new Claim("session_version", "0"),
            new Claim(ClaimTypes.Role, role.ToString())
        };
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: expiresAtUtc ?? DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)));
    }

    [Fact]
    public async Task ChangePassword_RequiresAuthentication()
    {
        var response = await _client.PutAsJsonAsync(new Uri("/api/v1/auth/password", UriKind.Relative), new { currentPassword = "OldA123!!", newPassword = "NewA123!!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_RevokesExistingRefreshSessionsAndRequiresTheNewPassword()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"change-password-{suffix}@local.test";
        var registration = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, "Cambio clave", "Aa123!!", $"change-{suffix[..12]}", true));
        var auth = (await registration.Content.ReadFromJsonAsync<AuthResponse>())!;
        var priorCookie = registration.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("chess.refresh=", StringComparison.OrdinalIgnoreCase)).Split(';')[0];
        using var change = new HttpRequestMessage(HttpMethod.Put, "/api/v1/auth/password") { Content = JsonContent.Create(new ChangePasswordRequest("Aa123!!", "NuevaA123!!")) };
        change.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(change)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Aa123!!"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "NuevaA123!!"))).StatusCode);
        using var staleRefresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh"); staleRefresh.Headers.TryAddWithoutValidation("Cookie", priorCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(staleRefresh)).StatusCode);
    }

    [Fact]
    public async Task PasswordReset_ChangesPasswordAndRejectsTokenReuse()
    {
        var now = DateTimeOffset.UtcNow;
        var rawToken = "recovery-token-" + Guid.NewGuid().ToString("N");
        var user = UserAccount.Create($"recovery-{Guid.NewGuid():N}@local.test", "Usuario recuperación", now);
        user.SetPasswordHash("legacy-test-hash", now);
        var reset = PasswordResetRequest.Create(user.Id, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))), now.AddMinutes(10), now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(user); db.PasswordResetRequests.Add(reset);
            await db.SaveChangesAsync();
        }
        var accepted = await _client.PostAsJsonAsync(new Uri("/api/v1/auth/password-resets", UriKind.Relative), new ResetPasswordRequest(rawToken, "NuevaA123!!"));
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        var replay = await _client.PostAsJsonAsync(new Uri("/api/v1/auth/password-resets", UriKind.Relative), new ResetPasswordRequest(rawToken, "OtraA123!!"));
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var stored = await verificationDb.PasswordResetRequests.SingleAsync(item => item.Id == reset.Id);
        var updatedUser = await verificationDb.Users.SingleAsync(item => item.Id == user.Id);
        Assert.NotNull(stored.UsedAtUtc);
        Assert.NotEqual("legacy-test-hash", updatedUser.PasswordHash);
        Assert.Equal(2, updatedUser.SessionVersion);
    }

    [Fact]
    public async Task PasswordResetRequest_DoesNotRevealWhetherTheAccountExists()
    {
        var user = UserAccount.Create($"recovery-request-{Guid.NewGuid():N}@local.test", "Cuenta existente", DateTimeOffset.UtcNow);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }
        var known = await _client.PostAsJsonAsync(new Uri("/api/v1/auth/password-reset-requests", UriKind.Relative), new RequestPasswordResetRequest(user.Email));
        var unknown = await _client.PostAsJsonAsync(new Uri("/api/v1/auth/password-reset-requests", UriKind.Relative), new RequestPasswordResetRequest($"unknown-{Guid.NewGuid():N}@local.test"));
        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var requests = await verificationDb.PasswordResetRequests.Where(item => item.UserId == user.Id).ToArrayAsync();
        Assert.Single(requests);
        Assert.Equal(64, requests[0].TokenHash.Length);
        Assert.True(requests[0].ExpiresAtUtc > requests[0].CreatedAtUtc);
    }

    [Fact]
    public async Task PasswordResetRequest_DeliversOnlyForTheKnownAccount()
    {
        var user = UserAccount.Create($"recovery-delivery-{Guid.NewGuid():N}@local.test", "Cuenta entrega", DateTimeOffset.UtcNow);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var response = await _client.PostAsJsonAsync(new Uri("/api/v1/auth/password-reset-requests", UriKind.Relative), new RequestPasswordResetRequest(user.Email));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var sender = _factory.Services.GetRequiredService<RecordingTransactionalEmailSender>();
        var delivered = Assert.Single(sender.PasswordResets, item => item.RecipientEmail == user.Email);
        Assert.Equal(user.Email, delivered.RecipientEmail);
        Assert.NotEmpty(delivered.RawResetToken);
        Assert.DoesNotContain(sender.PasswordResets, item => item.RecipientEmail.Contains("unknown", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AccountSessionList_RequiresAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/auth/sessions", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AccountSessionRevocation_RequiresAuthentication()
    {
        var response = await _client.DeleteAsync(new Uri($"/api/v1/auth/sessions/{Guid.NewGuid()}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UserPreferences_RequireAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/session/preferences", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UserPreferences_AreStrictlyActorScopedAcrossAuthenticatedAccounts()
    {
        var now = DateTimeOffset.UtcNow;
        var first = UserAccount.Create($"preferences-first-{Guid.NewGuid():N}@local.test", "Primera cuenta", now);
        var second = UserAccount.Create($"preferences-second-{Guid.NewGuid():N}@local.test", "Segunda cuenta", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(first, second);
            await db.SaveChangesAsync();
        }

        async Task<UserPreferencesDto> PutAsync(UserAccount account, string orientation, bool reducedMotion)
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/session/preferences")
            {
                Content = JsonContent.Create(new UpdateUserPreferencesRequest(orientation, reducedMotion))
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, account.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<UserPreferencesDto>())!;
        }

        async Task<UserPreferencesDto> GetAsync(UserAccount account)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/preferences");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, account.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<UserPreferencesDto>())!;
        }

        Assert.Equal(new UserPreferencesDto("Black", true), await PutAsync(first, "Black", true));
        Assert.Equal(new UserPreferencesDto("White", false), await PutAsync(second, "White", false));
        Assert.Equal(new UserPreferencesDto("Black", true), await GetAsync(first));
        Assert.Equal(new UserPreferencesDto("White", false), await GetAsync(second));

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var durablePreferences = await verificationDb.UserPreferences
            .Where(item => item.UserId == first.Id || item.UserId == second.Id)
            .OrderBy(item => item.UserId)
            .ToArrayAsync();
        Assert.Equal(2, durablePreferences.Length);
        Assert.Contains(durablePreferences, item => item.UserId == first.Id && item.BoardOrientation == BoardOrientationPreference.Black && item.ReducedMotion);
        Assert.Contains(durablePreferences, item => item.UserId == second.Id && item.BoardOrientation == BoardOrientationPreference.White && !item.ReducedMotion);
    }

    [Fact]
    public async Task UserPreferences_AcceptOnlyActiveCompatibleAppearanceCatalogEntries()
    {
        var user = UserAccount.Create($"preferences-catalog-{Guid.NewGuid():N}@local.test", "Catálogo de preferencias", DateTimeOffset.UtcNow);
        var theme = BoardTheme.Create("TEST", "Tema de prueba", null, null, "#eeeeee", "#333333", 0, PublicationStatus.Active);
        var border = BoardBorderTheme.Create("TEST", "Borde de prueba", null, 0, PublicationStatus.Active);
        var collection = PieceCollection.Create("TEST", "Piezas de prueba", null, 0, PublicationStatus.Active);
        var variant = PieceVariant.Create(collection.Id, "TEST", "Variante de prueba", null, string.Empty, 0, PublicationStatus.Active);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(user);
            db.AddRange(theme, border, collection, variant);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> PutAsync(UpdateUserPreferencesRequest payload)
        {
            var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/session/preferences") { Content = JsonContent.Create(payload) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            return await _client.SendAsync(request);
        }

        using (var invalid = await PutAsync(new UpdateUserPreferencesRequest("Black", true, Guid.NewGuid())))
            Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        using (var incomplete = await PutAsync(new UpdateUserPreferencesRequest("Black", true, PieceVariantId: Guid.Parse("a2000000-0000-0000-0000-000000000002"))))
            Assert.Equal(HttpStatusCode.UnprocessableEntity, incomplete.StatusCode);
        using (var coordinatesHidden = await PutAsync(new UpdateUserPreferencesRequest("White", false, PieceSize: 1m, BoardCoordinates: "None")))
        {
            Assert.Equal(HttpStatusCode.OK, coordinatesHidden.StatusCode);
            Assert.Equal("None", (await coordinatesHidden.Content.ReadFromJsonAsync<UserPreferencesDto>())!.BoardCoordinates);
        }
        using var valid = await PutAsync(new UpdateUserPreferencesRequest(
            "Black", true,
            theme.Id, border.Id, collection.Id, variant.Id,
            1.25m, "Inner", true, false));
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        var stored = await valid.Content.ReadFromJsonAsync<UserPreferencesDto>();
        Assert.Equal(new UserPreferencesDto("Black", true,
            theme.Id, border.Id, collection.Id, variant.Id,
            1.25m, "Inner", true, false), stored);
    }

    [Fact]
    public async Task PersonalRating_IsPrivateAndReturnsTheDurableStandardRatingOrItsExplicitDefault()
    {
        var now = DateTimeOffset.UtcNow;
        var rated = UserAccount.Create($"rated-profile-{Guid.NewGuid():N}@local.test", "Jugador puntuado", now);
        var other = UserAccount.Create($"unrated-profile-{Guid.NewGuid():N}@local.test", "Jugador sin partidas", now);
        var opponent = UserAccount.Create($"rated-opponent-{Guid.NewGuid():N}@local.test", "Rival puntuado", now);
        var rating = PlayerRatingContext.Create(rated.Id, "1", PlayerRating.InitialRating, PlayerRating.InitialRatingDeviation, PlayerRating.InitialVolatility, now);
        var previousDeviation = rating.RatingDeviation;
        var previousVolatility = rating.Volatility;
        rating.ApplyResult(PlayerRating.InitialRating, PlayerRating.InitialRatingDeviation, 1m, now.AddMinutes(1));
        var ratedGameId = Guid.NewGuid();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(rated, other, opponent);
            db.PlayerRatingContexts.Add(rating);
            db.RatingChanges.AddRange(
                RatingChange.Create(ratedGameId, rated.Id, PlayerRating.InitialRating, rating.Rating, previousDeviation, rating.RatingDeviation, previousVolatility, rating.Volatility, PlayerRating.InitialRating, PlayerRating.InitialRatingDeviation, .5m, "standard:1", "Win", now.AddMinutes(1)),
                RatingChange.Create(ratedGameId, opponent.Id, PlayerRating.InitialRating, 1184, PlayerRating.InitialRatingDeviation, PlayerRating.InitialRatingDeviation, PlayerRating.InitialVolatility, PlayerRating.InitialVolatility, PlayerRating.InitialRating, PlayerRating.InitialRatingDeviation, .5m, "standard:1", "Loss", now.AddMinutes(1)));
            await db.SaveChangesAsync();
        }

        var anonymous = await _client.GetAsync(new Uri("/api/v1/session/rating", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        async Task<PersonalRatingDto> GetOwnAsync(UserAccount user)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/rating");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<PersonalRatingDto>())!;
        }

        var ratedResult = await GetOwnAsync(rated);
        var otherResult = await GetOwnAsync(other);
        Assert.Equal(rating.Rating, ratedResult.Rating);
        Assert.Equal(1, ratedResult.GamesPlayed);
        Assert.Equal(PlayerRating.InitialRating, otherResult.Rating);
        Assert.Equal(0, otherResult.GamesPlayed);
        Assert.Null(otherResult.UpdatedAtUtc);

        async Task<IReadOnlyCollection<PersonalRatingChangeDto>> GetHistoryAsync(UserAccount user)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/rating/history");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, user.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<PersonalRatingChangeDto[]>())!;
        }

        var ratedHistory = await GetHistoryAsync(rated);
        Assert.Single(ratedHistory);
        Assert.Equal("Win", ratedHistory.Single().Outcome);
        Assert.Equal(rating.Rating - PlayerRating.InitialRating, ratedHistory.Single().Delta);
        Assert.Equal(PlayerRating.InitialRating, ratedHistory.Single().OpponentPreviousRating);
        Assert.Equal(.5m, ratedHistory.Single().ExpectedScore);
        Assert.Equal(PlayerRating.StandardKFactor, ratedHistory.Single().KFactor);
        Assert.Empty(await GetHistoryAsync(other));
    }

    [Fact]
    public async Task RatingLeaderboard_UsesLegacyStableTieBreakPerContext()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var users = new[]
        {
            UserAccount.Create($"rating-tie-a-{suffix}@local.test", "Zulu", now),
            UserAccount.Create($"rating-tie-b-{suffix}@local.test", "Alfa", now),
            UserAccount.Create($"rating-tie-c-{suffix}@local.test", "Mike", now)
        };
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(users);
            db.PlayerRatingContexts.AddRange(users.Select(user => PlayerRatingContext.Create(user.Id, RatingContextPolicy.Blitz, 1500, 120, .06m, now)));
            await db.SaveChangesAsync();
        }

        var response = await _client.GetAsync($"/api/v1/public/rankings/standard/by-type/{RatingContextPolicy.Blitz}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var leaderboard = (await response.Content.ReadFromJsonAsync<LeaderboardEntryDto[]>())!;
        var ids = users.Select(user => user.Id).ToHashSet();
        var actual = leaderboard.Where(item => ids.Contains(item.UserId)).Select(item => item.UserId).ToArray();
        Assert.Equal(users.Select(user => user.Id).OrderBy(id => id).ToArray(), actual);
    }

    [Fact]
    public async Task ProfileDashboard_IsPrivateAndProjectsOnlyTheAuthenticatedPlayersProgress()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"profile-dashboard-owner-{Guid.NewGuid():N}@local.test", "Dueño del perfil", now.AddDays(-3));
        var opponent = UserAccount.Create($"profile-dashboard-opponent-{Guid.NewGuid():N}@local.test", "Rival privado", now);
        var follower = UserAccount.Create($"profile-dashboard-follower-{Guid.NewGuid():N}@local.test", "Seguidor", now);
        var game = Game.Create(owner.Id, opponent.Id, "standard", "10+0", 600_000, "initial", now.AddHours(-2));
        game.Resign(opponent.Id, now.AddHours(-1));
        var rating = PlayerRating.Create(owner.Id, now.AddHours(-1));
        rating.ApplyResult(PlayerRating.InitialRating, 1m, now.AddHours(-1));
        var academy = Academy.Create($"ACA-{Guid.NewGuid():N}", "Academia del perfil", null, follower.Id, null, null, null, null, null, now.AddDays(-2));
        var membership = AcademyMembership.Join(academy.Id, owner.Id, now.AddDays(-2));
        var ownedAcademy = Academy.Create($"OWN-{Guid.NewGuid():N}", "Academia propia", null, owner.Id, null, null, null, null, null, now.AddDays(-2));
        var teacherAcademy = Academy.Create($"TEA-{Guid.NewGuid():N}", "Academia docente", null, follower.Id, null, null, null, null, null, now.AddDays(-2));
        var teacherMembership = AcademyMembership.Join(teacherAcademy.Id, owner.Id, now.AddDays(-2));
        teacherMembership.AssignTeacher(now.AddDays(-2));
        var course = AcademyCourse.Create(academy.Id, $"CUR-{Guid.NewGuid():N}", "Curso del perfil", null, now.AddDays(-2));
        var offering = CourseOffering.Create(academy.Id, course.Id, follower.Id, "Grupo del perfil", null, now.AddDays(-1), now.AddDays(10), 0m, 5, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, owner.Id, 0m, 5, now.AddDays(-1));
        var tournament = Tournament.Create($"TOR-{Guid.NewGuid():N}", "Torneo del perfil", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "standard", 300, 0, 1, 0, 3500, 2, 16, "Public");
        var participant = TournamentParticipant.Create(tournament.Id, owner.Id);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, opponent, follower);
            db.Games.Add(game);
            db.PlayerRatings.Add(rating);
            db.RatingChanges.Add(RatingChange.Create(game.Id, owner.Id, PlayerRating.InitialRating, rating.Rating, "Win", now.AddHours(-1)));
            db.UserFriends.Add(UserFriend.Create(follower.Id, owner.Id, now));
            db.Academies.AddRange(academy, ownedAcademy, teacherAcademy);
            db.AcademyMemberships.AddRange(membership, teacherMembership);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.Tournaments.Add(tournament);
            db.TournamentParticipants.Add(participant);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/v1/session/dashboard")).StatusCode);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/dashboard");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, owner.Id));
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dashboard = (await response.Content.ReadFromJsonAsync<ProfileDashboardDto>())!;
        Assert.Equal(owner.DisplayName, dashboard.DisplayName);
        Assert.Equal(1, dashboard.Followers);
        Assert.Equal(1, dashboard.CompletedGames);
        Assert.Equal(rating.Rating, dashboard.StandardRating.Rating);
        Assert.Contains(dashboard.RhythmActivity, item => item.Key == "rapid" && item.GamesPlayed == 1);
        Assert.Single(dashboard.RecentGames);
        Assert.Equal(opponent.DisplayName, dashboard.RecentGames.Single().OpponentName);
        Assert.Equal("Victoria", dashboard.RecentGames.Single().Result);
        Assert.Contains(dashboard.TournamentParticipations, item => item.TournamentId == tournament.Id && item.TournamentStatus == "Scheduled");
        Assert.Single(dashboard.AcademyMemberships);
        Assert.Contains(dashboard.AcademyMemberships, item => item.AcademyId == academy.Id && item.Relationship == "Inscrito");
        Assert.DoesNotContain(dashboard.AcademyMemberships, item => item.AcademyId == ownedAcademy.Id || item.AcademyId == teacherAcademy.Id);
        Assert.Contains(dashboard.CourseEnrollments, item => item.EnrollmentId == enrollment.Id && item.Status == "Active");
    }

    [Fact]
    public async Task ProfileUpdate_ChangesOnlyTheDisplayName_AndDoesNotAcceptAnExternalAvatar()
    {
        var user = UserAccount.Create($"profile-avatar-{Guid.NewGuid():N}@local.test", "Perfil original", DateTimeOffset.UtcNow);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.Player, user.Id);
        using var update = new HttpRequestMessage(HttpMethod.Put, "/api/v1/session/profile") { Content = JsonContent.Create(new UpdateProfileRequest("Perfil actualizado")) };
        update.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var updatedResponse = await _client.SendAsync(update);
        Assert.Equal(HttpStatusCode.OK, updatedResponse.StatusCode);
        var updated = (await updatedResponse.Content.ReadFromJsonAsync<UserSessionDto>())!;
        Assert.Equal("Perfil actualizado", updated.DisplayName);
        Assert.Null(updated.AvatarUrl);

        using var read = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session");
        read.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var session = (await (await _client.SendAsync(read)).Content.ReadFromJsonAsync<UserSessionDto>())!;
        Assert.Equal(user.Id, session.UserId);
        Assert.Null(session.AvatarUrl);
    }

    [Fact]
    public async Task Administrator_ListsAndIdempotentlyCancelsPendingChallengesWhilePlayerIsDenied()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"challenge-admin-{Guid.NewGuid():N}@local.test", "Administradora", now); administrator.AddRole(SystemRole.Administrator, now);
        var challenger = UserAccount.Create($"challenge-owner-{Guid.NewGuid():N}@local.test", "Retador", now);
        var opponent = UserAccount.Create($"challenge-opponent-{Guid.NewGuid():N}@local.test", "Rival", now);
        var challenge = GameChallenge.Create(challenger.Id, opponent.Id, "5+3", now, now.AddMinutes(30));
        var expiredChallenge = GameChallenge.Create(opponent.Id, challenger.Id, "10+0", now.AddHours(-1), now.AddMinutes(-1));
        using (var scope = _factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.Users.AddRange(administrator, challenger, opponent); db.GameChallenges.AddRange(challenge, expiredChallenge); await db.SaveChangesAsync(); }
        using var denied = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/game-challenges"); denied.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, challenger.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(denied)).StatusCode);
        using var list = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/game-challenges"); list.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var listed = await _client.SendAsync(list); Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        Assert.Contains((await listed.Content.ReadFromJsonAsync<GameChallengeDto[]>())!, item => item.Id == challenge.Id && item.ChallengerName == challenger.DisplayName && item.OpponentName == opponent.DisplayName);
        async Task<HttpStatusCode> CancelAsync() { using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/game-challenges/{challenge.Id}/cancel") { Content = JsonContent.Create(new CancelAdministrativeGameChallengeRequest("Moderación de prueba autorizada.")) }; request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id)); return (await _client.SendAsync(request)).StatusCode; }
        Assert.Equal(HttpStatusCode.OK, await CancelAsync()); Assert.Equal(HttpStatusCode.OK, await CancelAsync());
        using (var expire = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/game-challenges/expire")) { expire.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id)); var result = await _client.SendAsync(expire); Assert.Equal(HttpStatusCode.OK, result.StatusCode); Assert.Equal(1, (await result.Content.ReadFromJsonAsync<ExpireGameChallengesResultDto>())!.ExpiredCount); }
        using var verify = _factory.Services.CreateScope(); var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>();
        var persisted = await verificationDb.GameChallenges.SingleAsync(item => item.Id == challenge.Id);
        Assert.Equal(GameChallengeStatus.Cancelled, persisted.Status); Assert.Equal(administrator.Id, persisted.AdministrativelyCancelledByUserId); Assert.Equal("Moderación de prueba autorizada.", persisted.AdministrativeCancellationReason);
        Assert.Equal(GameChallengeStatus.Expired, (await verificationDb.GameChallenges.SingleAsync(item => item.Id == expiredChallenge.Id)).Status);
        Assert.Contains(await verificationDb.AuditEvents.Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == $"/api/v1/admin/game-challenges/{challenge.Id}/cancel" && item.StatusCode == StatusCodes.Status200OK);
    }

    [Fact]
    public async Task TournamentRegistration_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/tournaments/{Guid.NewGuid()}/registrations/me", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LegacyXmlInspection_RequiresBackofficeAuthentication()
    {
        var response = await _client.PostAsJsonAsync(new Uri("/api/v1/admin/migration/xml/inspect", UriKind.Relative), new { xml = "<Table><Id>ACA</Id></Table>" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LegacyXmlStaging_RequiresBackofficeAuthentication()
    {
        var response = await _client.PostAsJsonAsync(new Uri("/api/v1/admin/migration/xml/stage", UriKind.Relative), new { originLabel = "sample.xml", xml = "<Table><Id>ACA</Id></Table>" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LegacyXmlTableContract_RequiresBackofficeAuthentication()
    {
        var response = await _client.GetAsync(new Uri($"/api/v1/admin/migration/xml/staging/{Guid.NewGuid()}/table-contract", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LegacyWorkflowContract_RequiresBackofficeAuthentication()
    {
        var response = await _client.GetAsync(new Uri($"/api/v1/admin/migration/xml/staging/{Guid.NewGuid()}/workflow-contract", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LegacyWorkflowDispositionReview_RequiresBackofficeAuthentication()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri($"/api/v1/admin/migration/xml/staging/{Guid.NewGuid()}/workflow-contract/reviews", UriKind.Relative),
            new SubmitLegacyWorkflowDispositionReviewRequest("Producto y QA", "No autorizado."));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LegacyWorkflowActivityDispositionReview_RequiresBackofficeAuthentication()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri($"/api/v1/admin/migration/xml/staging/{Guid.NewGuid()}/workflow-contract/activities/EjecutarSP/reviews", UriKind.Relative),
            new SubmitLegacyWorkflowActivityDispositionReviewRequest("Producto y QA", "No autorizado."));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void XmlEvidenceRecords_UseDatabaseAssignedOrderingSequences()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var designModel = db.GetService<IDesignTimeModel>().Model;
        const string sequenceSql = "NEXT VALUE FOR [migration].[LegacyWorkflowReviewOrder]";
        const string importBatchSequenceSql = "NEXT VALUE FOR [migration].[LegacyImportBatchOrder]";
        const string importRowSequenceSql = "NEXT VALUE FOR [migration].[LegacyImportRowOrder]";
        const string stagingSequenceSql = "NEXT VALUE FOR [migration].[LegacyXmlStagingOrder]";

        var staging = designModel.FindEntityType(typeof(LegacyXmlStagingRecord));
        var workflowReview = designModel.FindEntityType(typeof(LegacyWorkflowDispositionReview));
        var activityReview = designModel.FindEntityType(typeof(LegacyWorkflowActivityDispositionReview));
        var tableReview = designModel.FindEntityType(typeof(LegacyXmlTableMappingReview));

        Assert.NotNull(designModel.FindSequence("LegacyWorkflowReviewOrder", "migration"));
        Assert.Equal(sequenceSql, workflowReview!.FindProperty(nameof(LegacyWorkflowDispositionReview.ReviewOrder))!.GetDefaultValueSql());
        Assert.Equal(sequenceSql, activityReview!.FindProperty(nameof(LegacyWorkflowActivityDispositionReview.ReviewOrder))!.GetDefaultValueSql());
        Assert.Equal(sequenceSql, tableReview!.FindProperty(nameof(LegacyXmlTableMappingReview.ReviewOrder))!.GetDefaultValueSql());
        Assert.NotNull(designModel.FindSequence("LegacyImportBatchOrder", "migration"));
        Assert.Equal(importBatchSequenceSql, designModel.FindEntityType(typeof(LegacyCountryImportBatch))!.FindProperty(nameof(LegacyCountryImportBatch.BatchOrder))!.GetDefaultValueSql());
        Assert.Equal(importBatchSequenceSql, designModel.FindEntityType(typeof(LegacyAcademyImportBatch))!.FindProperty(nameof(LegacyAcademyImportBatch.BatchOrder))!.GetDefaultValueSql());
        Assert.Equal(importBatchSequenceSql, designModel.FindEntityType(typeof(LegacyCourseImportBatch))!.FindProperty(nameof(LegacyCourseImportBatch.BatchOrder))!.GetDefaultValueSql());
        foreach (var batch in new[]
                 {
                     designModel.FindEntityType(typeof(LegacyCountryImportBatch))!,
                     designModel.FindEntityType(typeof(LegacyAcademyImportBatch))!,
                     designModel.FindEntityType(typeof(LegacyCourseImportBatch))!
                 })
        {
            var lifecycle = batch.FindProperty("LifecycleState");
            Assert.NotNull(lifecycle);
            Assert.Equal(LegacyImportBatchLifecycleState.Active, lifecycle!.GetDefaultValue());
            Assert.NotNull(batch.FindIndex(lifecycle));
        }
        Assert.NotNull(designModel.FindSequence("LegacyImportRowOrder", "migration"));
        Assert.Equal(importRowSequenceSql, designModel.FindEntityType(typeof(LegacyCountryImportRow))!.FindProperty(nameof(LegacyCountryImportRow.RowOrder))!.GetDefaultValueSql());
        Assert.Equal(importRowSequenceSql, designModel.FindEntityType(typeof(LegacyAcademyImportRow))!.FindProperty(nameof(LegacyAcademyImportRow.RowOrder))!.GetDefaultValueSql());
        Assert.Equal(importRowSequenceSql, designModel.FindEntityType(typeof(LegacyCourseImportRow))!.FindProperty(nameof(LegacyCourseImportRow.RowOrder))!.GetDefaultValueSql());
        Assert.NotNull(designModel.FindSequence("LegacyXmlStagingOrder", "migration"));
        Assert.Equal(stagingSequenceSql, staging!.FindProperty(nameof(LegacyXmlStagingRecord.StagingOrder))!.GetDefaultValueSql());
    }

    [Fact]
    public void XmlEvidenceActors_AreRequiredRestrictedForeignKeys()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var staging = db.Model.FindEntityType(typeof(LegacyXmlStagingRecord));
        var tableReview = db.Model.FindEntityType(typeof(LegacyXmlTableMappingReview));
        var countryBatch = db.Model.FindEntityType(typeof(LegacyCountryImportBatch));
        var academyBatch = db.Model.FindEntityType(typeof(LegacyAcademyImportBatch));
        var courseBatch = db.Model.FindEntityType(typeof(LegacyCourseImportBatch));

        Assert.NotNull(staging!.FindIndex(staging.FindProperty(nameof(LegacyXmlStagingRecord.UploadedByUserId))!));
        Assert.NotNull(tableReview!.FindIndex(tableReview.FindProperty(nameof(LegacyXmlTableMappingReview.ReviewedByUserId))!));
        Assert.Equal(DeleteBehavior.Restrict, staging.GetForeignKeys().Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(UserAccount) && foreignKey.Properties.Select(property => property.Name).SequenceEqual([nameof(LegacyXmlStagingRecord.UploadedByUserId)])).DeleteBehavior);
        Assert.Equal(DeleteBehavior.Restrict, tableReview.GetForeignKeys().Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(UserAccount) && foreignKey.Properties.Select(property => property.Name).SequenceEqual([nameof(LegacyXmlTableMappingReview.ReviewedByUserId)])).DeleteBehavior);
        foreach (var batch in new[] { countryBatch!, academyBatch!, courseBatch! })
        {
            Assert.NotNull(batch.FindProperty("RestoredByUserId"));
            Assert.Equal(DeleteBehavior.Restrict, batch.GetForeignKeys().Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(UserAccount) && foreignKey.Properties.Select(property => property.Name).SequenceEqual(["RestoredByUserId"])).DeleteBehavior);
        }
    }

    [Fact]
    public void XmlEvidenceReviews_RequireTheFingerprintOfTheirStagedContract()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var designModel = db.GetService<IDesignTimeModel>().Model;
        var staging = designModel.FindEntityType(typeof(LegacyXmlStagingRecord))!;

        foreach (var (review, foreignKeyProperties, principalKeyProperties) in new[]
                 {
                     (designModel.FindEntityType(typeof(LegacyXmlTableMappingReview))!, new[] { "StagingId", "ContentSha256", "TableId" }, new[] { "Id", "ContentSha256", "TableContractId" }),
                     (designModel.FindEntityType(typeof(LegacyWorkflowDispositionReview))!, new[] { "StagingId", "ContentSha256", "WorkflowId" }, new[] { "Id", "ContentSha256", "WorkflowContractId" }),
                     (designModel.FindEntityType(typeof(LegacyWorkflowActivityDispositionReview))!, new[] { "StagingId", "ContentSha256", "WorkflowId" }, new[] { "Id", "ContentSha256", "WorkflowContractId" })
                 })
        {
            var foreignKey = review.GetForeignKeys().Single(item => item.PrincipalEntityType == staging &&
                item.Properties.Select(property => property.Name).SequenceEqual(foreignKeyProperties));
            Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
            Assert.Equal(principalKeyProperties, foreignKey.PrincipalKey.Properties.Select(property => property.Name));
        }
    }

    [Fact]
    public void XmlStaging_RequiresAHexFingerprintForTheSanitizedContract()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var designModel = db.GetService<IDesignTimeModel>().Model;
        var staging = designModel.FindEntityType(typeof(LegacyXmlStagingRecord))!;
        var fingerprint = staging.FindProperty(nameof(LegacyXmlStagingRecord.SanitizedContentSha256));
        var constraint = staging.GetCheckConstraints().Single(item => item.Name == "CK_LegacyXmlStaging_SanitizedContentSha256");

        Assert.NotNull(fingerprint);
        Assert.False(fingerprint!.IsNullable);
        Assert.Equal(64, fingerprint.GetMaxLength());
        Assert.Contains("LEN([SanitizedContentSha256]) = 64", constraint.Sql);
        Assert.Contains("NOT LIKE '%[^0-9A-F]%'", constraint.Sql);
    }

    [Fact]
    public void XmlImportBatches_RequireTheApprovedReviewedContractFingerprintAndTableType()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var designModel = db.GetService<IDesignTimeModel>().Model;
        var review = designModel.FindEntityType(typeof(LegacyXmlTableMappingReview))!;

        Assert.NotNull(review.FindKey([
            review.FindProperty(nameof(LegacyXmlTableMappingReview.Id))!,
            review.FindProperty(nameof(LegacyXmlTableMappingReview.ContentSha256))!,
            review.FindProperty(nameof(LegacyXmlTableMappingReview.TableId))!,
            review.FindProperty(nameof(LegacyXmlTableMappingReview.IsApproved))!
        ]));

        foreach (var batch in new[]
                 {
                     designModel.FindEntityType(typeof(LegacyCountryImportBatch))!,
                     designModel.FindEntityType(typeof(LegacyAcademyImportBatch))!,
                     designModel.FindEntityType(typeof(LegacyCourseImportBatch))!
                 })
        {
            var foreignKey = batch.GetForeignKeys().Single(item => item.PrincipalEntityType == review &&
                item.Properties.Select(property => property.Name).SequenceEqual(["MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId", "MappingReviewIsApproved"]));
            Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
            Assert.Equal(["Id", "ContentSha256", "TableId", "IsApproved"], foreignKey.PrincipalKey.Properties.Select(property => property.Name));
            Assert.True((bool)batch.FindProperty("MappingReviewIsApproved")!.GetDefaultValue()!);
            Assert.Contains(batch.GetCheckConstraints(), constraint => constraint.Name == $"CK_{batch.GetTableName()}_MappingReviewApproved" && constraint.Sql == "[MappingReviewIsApproved] = 1");
        }
    }

    [Fact]
    public void XmlWorkflowReviews_RequireTheExactWorkflowStagingKind()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var designModel = db.GetService<IDesignTimeModel>().Model;
        var staging = designModel.FindEntityType(typeof(LegacyXmlStagingRecord))!;

        foreach (var review in new[] { designModel.FindEntityType(typeof(LegacyWorkflowDispositionReview))!, designModel.FindEntityType(typeof(LegacyWorkflowActivityDispositionReview))! })
        {
            var foreignKey = review.GetForeignKeys().Single(item => item.PrincipalEntityType == staging && item.Properties.Select(property => property.Name).SequenceEqual(["StagingId", "ContentSha256", "WorkflowId"]));
            Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
            Assert.Equal(["Id", "ContentSha256", "WorkflowContractId"], foreignKey.PrincipalKey.Properties.Select(property => property.Name));
            Assert.Equal("Workflow", review.FindProperty("StagingKind")!.GetDefaultValue());
            Assert.Contains(review.GetCheckConstraints(), item => item.Name == $"CK_{review.GetTableName()}_StagingKind" && item.Sql == "[StagingKind] = 'Workflow'");
        }
    }

    [Fact]
    public void XmlImportBatches_RequireDurableReconciledCounts()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var designModel = db.GetService<IDesignTimeModel>().Model;

        var expectedConstraints = new Dictionary<Type, string>
        {
            [typeof(LegacyCountryImportBatch)] = "CK_LegacyCountryImportBatches_ReconciledCounts",
            [typeof(LegacyAcademyImportBatch)] = "CK_LegacyAcademyImportBatches_ReconciledCounts",
            [typeof(LegacyCourseImportBatch)] = "CK_LegacyCourseImportBatches_ReconciledCounts"
        };

        foreach (var (batchType, constraintName) in expectedConstraints)
        {
            var batch = designModel.FindEntityType(batchType)!;
            var constraint = batch.GetCheckConstraints().Single(item => item.Name == constraintName);
            Assert.Contains("[ImportedRows] + [SkippedRows] + [QuarantinedRows] = [TotalRows]", constraint.Sql);
            Assert.Contains("[CompletedAtUtc] IS NOT NULL", constraint.Sql);
            Assert.Contains("[CompletedAtUtc] >= [CreatedAtUtc]", constraint.Sql);
        }
    }

    [Fact]
    public void XmlImportBatches_RequireCoherentLifecycleAuditTransitions()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var designModel = db.GetService<IDesignTimeModel>().Model;

        var expectedConstraints = new Dictionary<Type, string>
        {
            [typeof(LegacyCountryImportBatch)] = "CK_LegacyCountryImportBatches_LifecycleAudit",
            [typeof(LegacyAcademyImportBatch)] = "CK_LegacyAcademyImportBatches_LifecycleAudit",
            [typeof(LegacyCourseImportBatch)] = "CK_LegacyCourseImportBatches_LifecycleAudit"
        };

        foreach (var (batchType, constraintName) in expectedConstraints)
        {
            var batch = designModel.FindEntityType(batchType)!;
            var constraint = batch.GetCheckConstraints().Single(item => item.Name == constraintName);
            Assert.Contains("[LifecycleState] = 'Reverted'", constraint.Sql);
            Assert.Contains("[RevertedByUserId] IS NOT NULL", constraint.Sql);
            Assert.Contains("[RestoredByUserId] IS NOT NULL", constraint.Sql);
            Assert.Contains("[RevertedAtUtc] >= [CompletedAtUtc]", constraint.Sql);
            Assert.Contains("[RestoredAtUtc] >= [RevertedAtUtc]", constraint.Sql);
        }
    }

    [Fact]
    public void XmlImportRows_KeepDispositionEvidenceConsistentWithLocalDestinations()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var designModel = db.GetService<IDesignTimeModel>().Model;

        var expectedConstraints = new Dictionary<Type, (string QuarantineConstraint, string ImportedConstraint, string TargetColumn)>
        {
            [typeof(LegacyCountryImportRow)] = ("CK_LegacyCountryImportRows_QuarantineTarget", "CK_LegacyCountryImportRows_ImportedTarget", "TargetCountryId"),
            [typeof(LegacyAcademyImportRow)] = ("CK_LegacyAcademyImportRows_QuarantineTarget", "CK_LegacyAcademyImportRows_ImportedTarget", "TargetAcademyId"),
            [typeof(LegacyCourseImportRow)] = ("CK_LegacyCourseImportRows_QuarantineTarget", "CK_LegacyCourseImportRows_ImportedTarget", "TargetCourseId")
        };

        foreach (var (rowType, expectation) in expectedConstraints)
        {
            var row = designModel.FindEntityType(rowType)!;
            var quarantine = row.GetCheckConstraints().Single(item => item.Name == expectation.QuarantineConstraint);
            var imported = row.GetCheckConstraints().Single(item => item.Name == expectation.ImportedConstraint);
            Assert.Contains("[Disposition] <> 'Quarantined'", quarantine.Sql);
            Assert.Contains($"[{expectation.TargetColumn}] IS NULL", quarantine.Sql);
            Assert.Contains("[Disposition] <> 'Imported'", imported.Sql);
            Assert.Contains($"[{expectation.TargetColumn}] IS NOT NULL", imported.Sql);
        }
    }

    [Fact]
    public async Task LegacyXmlStaging_ListsSameTimestampRecordsByPersistedStagingOrder()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"staging-order-{Guid.NewGuid():N}@local.test", "Administrador de staging", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var first = LegacyXmlStagingRecord.Create(administrator.Id, $"Tables/Order-A-{Guid.NewGuid():N}.xml", LegacyXmlInspection.Inspect("<Table><Id>OrderA</Id></Table>"), "<Table><Id>OrderA</Id></Table>", now);
        var latest = LegacyXmlStagingRecord.Create(administrator.Id, $"Tables/Order-B-{Guid.NewGuid():N}.xml", LegacyXmlInspection.Inspect("<Table><Id>OrderB</Id></Table>"), "<Table><Id>OrderB</Id></Table>", now);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.LegacyXmlStagingRecords.AddRange(first, latest);
            await db.SaveChangesAsync();
            db.Entry(first).Property(nameof(LegacyXmlStagingRecord.StagingOrder)).CurrentValue = 710_001L;
            db.Entry(latest).Property(nameof(LegacyXmlStagingRecord.StagingOrder)).CurrentValue = 710_002L;
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/migration/xml/staging");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var response = await _client.SendAsync(request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var records = await response.Content.ReadFromJsonAsync<LegacyXmlStagingDto[]>();
        Assert.NotNull(records);
        var firstIndex = Array.FindIndex(records!, item => item.Id == first.Id);
        var latestIndex = Array.FindIndex(records!, item => item.Id == latest.Id);
        Assert.True(latestIndex >= 0 && firstIndex >= 0 && latestIndex < firstIndex);
        Assert.Equal(710_002L, records[latestIndex].StagingOrder);
        Assert.Equal(710_001L, records[firstIndex].StagingOrder);
    }

    [Fact]
    public async Task LegacyCountryImportRows_ListSameTimestampRowsByPersistedRowOrder()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"import-row-order-{Guid.NewGuid():N}@local.test", "Administrador de orden de filas", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var inspection = new LegacyXmlInspectionResult("Table", "Pais", 2, 0, new string('R', 64), false, []);
        var staging = LegacyXmlStagingRecord.Create(administrator.Id, $"Tables/RowOrder-{Guid.NewGuid():N}.xml", inspection, "<Table><Id>Pais</Id></Table>", now);
        const string mappingJson = "[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]";
        var review = LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, inspection.Sha256, "Pais", true, "Revisión para orden de filas", mappingJson, now);
        var batch = LegacyCountryImportBatch.Create(review.Id, inspection.Sha256, administrator.Id, $"legacy-readonly/row-order-{Guid.NewGuid():N}.json", new string('S', 64), 2, now);
        batch.Complete(0, 2, 0, now);
        var first = LegacyCountryImportRow.Create(batch.Id, "first", new string('T', 64), LegacyImportRowDisposition.Skipped, null, "first", now);
        var latest = LegacyCountryImportRow.Create(batch.Id, "latest", new string('U', 64), LegacyImportRowDisposition.Skipped, null, "latest", now);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.LegacyXmlStagingRecords.Add(staging);
            db.LegacyXmlTableMappingReviews.Add(review);
            db.LegacyCountryImportBatches.Add(batch);
            db.LegacyCountryImportRows.AddRange(first, latest);
            await db.SaveChangesAsync();
            db.Entry(first).Property(nameof(LegacyCountryImportRow.RowOrder)).CurrentValue = 820_001L;
            db.Entry(latest).Property(nameof(LegacyCountryImportRow.RowOrder)).CurrentValue = 820_002L;
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/migration/imports/countries");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var response = await _client.SendAsync(request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var batches = await response.Content.ReadFromJsonAsync<LegacyCountryImportBatchDto[]>();
        var listed = Assert.Single(batches!, item => item.Id == batch.Id);
        Assert.Equal(["first", "latest"], listed.Rows.Select(item => item.SourceKey));
        Assert.Equal([820_001L, 820_002L], listed.Rows.Select(item => item.RowOrder));
    }

    [Fact]
    public async Task AdministratorCanReviewStagedWorkflowContractWithoutExecutingItsActivities()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"workflow-review-{Guid.NewGuid():N}@local.test", "Administrador de migración", now);
        administrator.AddRole(Chess.Domain.Identity.SystemRole.Administrator, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            await db.SaveChangesAsync();
        }
        var token = CreateToken(Chess.Domain.Identity.SystemRole.Administrator, administrator.Id);
        const string workflowXml = "<Workflow Id=\"CrearDesafio\" Name=\"Crear desafío\" AllowedInvokers=\"WebApi,Server\"><MainActivity><Activity Type=\"Sequence\"><Activities><Activity Id=\"EjecutarSP\" Name=\"Ejecutar SP\" Type=\"StoredProcedure\" StoredProcedureName=\"CrearDesafio\" Mode=\"DataTable\"><DeclaredParameters><ProcessValue Name=\"JugadorId\" Expression=\"Root!JugadorId\" /></DeclaredParameters></Activity><Activity Id=\"Compose\" Name=\"Componer\" Type=\"ExecuteJS\"><StaticParameters><ProcessValue Name=\"ScriptText\" DefaultValue=\"dangerous()\" /></StaticParameters></Activity></Activities><DeclaredOutput><ProcessValue Name=\"Default\" Expression=\"EjecutarSP.OutputValue\" /></DeclaredOutput></Activity></MainActivity></Workflow>";
        using var stage = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/xml/stage") { Content = JsonContent.Create(new StageLegacyXmlRequest($"Workflows/CrearDesafio-{Guid.NewGuid():N}.xml", workflowXml)) };
        stage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var stagedResponse = await _client.SendAsync(stage);
        Assert.True(stagedResponse.IsSuccessStatusCode, await stagedResponse.Content.ReadAsStringAsync());
        var staged = await stagedResponse.Content.ReadFromJsonAsync<LegacyXmlStagingDto>();
        Assert.NotNull(staged);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/migration/xml/staging/{staged!.Id}/workflow-contract");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var contract = await response.Content.ReadFromJsonAsync<LegacyWorkflowContractDto>();
        Assert.NotNull(contract);
        Assert.Equal("CrearDesafio", contract!.WorkflowId);
        Assert.NotNull(contract.ModernReplacement);
        Assert.Equal("POST /api/v1/game-challenges", contract.ModernReplacement!.ModernRoute);
        Assert.True(contract.RequiresManualReplacement);
        Assert.Equal("CrearDesafio", contract.Activities.Single(item => item.Id == "EjecutarSP").StoredProcedureName);
        Assert.DoesNotContain("dangerous", string.Join(' ', contract.Activities.Select(item => $"{item.Id} {item.Name} {item.Type} {item.StoredProcedureName} {string.Join(' ', item.InputNames)}")), StringComparison.OrdinalIgnoreCase);

        using var reviewRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/xml/staging/{staged.Id}/workflow-contract/reviews")
        {
            Content = JsonContent.Create(new SubmitLegacyWorkflowDispositionReviewRequest("Producto y QA", "Pendiente de validar paridad funcional."))
        };
        reviewRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var reviewResponse = await _client.SendAsync(reviewRequest);
        Assert.True(reviewResponse.IsSuccessStatusCode, await reviewResponse.Content.ReadAsStringAsync());
        var review = await reviewResponse.Content.ReadFromJsonAsync<LegacyWorkflowDispositionReviewDto>();
        Assert.NotNull(review);
        Assert.Equal("ReplaceWithTypedUseCase", review!.SuggestedDisposition);
        Assert.Equal("POST /api/v1/game-challenges", review.SuggestedModernRoute);
        Assert.Equal("Producto y QA", review.DecisionOwner);
        Assert.True(review.ReviewOrder >= 0);

        using var activityReviewRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/xml/staging/{staged.Id}/workflow-contract/activities/EjecutarSP/reviews")
        {
            Content = JsonContent.Create(new SubmitLegacyWorkflowActivityDispositionReviewRequest("Producto y QA", "Revisar la actividad declarada sin inferir su reemplazo."))
        };
        activityReviewRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var activityReviewResponse = await _client.SendAsync(activityReviewRequest);
        Assert.True(activityReviewResponse.IsSuccessStatusCode, await activityReviewResponse.Content.ReadAsStringAsync());
        var activityReview = await activityReviewResponse.Content.ReadFromJsonAsync<LegacyWorkflowActivityDispositionReviewDto>();
        Assert.NotNull(activityReview);
        Assert.Equal("PendingDecision", activityReview!.SuggestedDisposition);
        Assert.Equal("EjecutarSP", activityReview.ActivityId);
        Assert.True(activityReview.ReviewOrder >= 0);

        using var reloadedRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/migration/xml/staging/{staged.Id}/workflow-contract");
        reloadedRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var reloaded = await _client.SendAsync(reloadedRequest);
        var reviewedContract = await reloaded.Content.ReadFromJsonAsync<LegacyWorkflowContractDto>();
        Assert.NotNull(reviewedContract?.LatestDispositionReview);
        Assert.Equal(review.Id, reviewedContract!.LatestDispositionReview!.Id);
        Assert.Equal(activityReview.Id, reviewedContract.Activities.Single(item => item.Id == "EjecutarSP").LatestDispositionReview!.Id);
    }

    [Fact]
    public async Task AuditTrail_RequiresBackofficeAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/admin/audit", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(new Uri("/api/v1/admin/audit/recording-retention", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task AdministratorCanReadRecordingRetentionAuditWithoutAccessToDeletedMedia()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"retention-audit-admin-{Guid.NewGuid():N}@local.test", "Administradora de retención", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var expired = ClassroomRecording.Start(Guid.NewGuid(), Guid.NewGuid(), now.AddDays(-31), now.AddDays(-1));
        expired.Append(0, 256);
        var audit = ClassroomRecordingRetentionAudit.Create(expired, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.ClassroomRecordingRetentionAudits.Add(audit);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/audit/recording-retention?take=10");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = await response.Content.ReadFromJsonAsync<ClassroomRecordingRetentionAuditDto[]>();
        var row = Assert.Single(rows!, item => item.Id == audit.Id);
        Assert.Equal(expired.Id, row.ClassroomRecordingId);
        Assert.Equal(expired.ClassroomSessionId, row.ClassroomSessionId);
        Assert.Equal(1, row.FragmentCount);
        Assert.Equal(256, row.TotalBytes);
    }

    [Fact]
    public async Task UserStatusUpdate_RequiresAdministratorAuthentication()
    {
        var response = await _client.PutAsJsonAsync(new Uri($"/api/v1/admin/users/{Guid.NewGuid()}/status", UriKind.Relative), new { isActive = false });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_UserStatusUpdateReturnsNotFoundForAnUnknownAccount()
    {
        var administrator = UserAccount.Create($"unknown-user-admin-{Guid.NewGuid():N}@local.test", "Administradora", DateTimeOffset.UtcNow);
        administrator.AddRole(SystemRole.Administrator, DateTimeOffset.UtcNow);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            await db.SaveChangesAsync();
        }

        var targetUserId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{targetUserId}/status") { Content = JsonContent.Create(new UpdateUserStatusRequest(false)) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == administrator.Id).ToArrayAsync(), item => item.Method == "PUT" && item.Route == $"/api/v1/admin/users/{targetUserId}/status" && item.StatusCode == StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task MissingTrainingPuzzleAndGlobalCatalogRecordReturnNotFoundAndAreAudited()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"missing-resource-player-{Guid.NewGuid():N}@local.test", "Jugador", now);
        var administrator = UserAccount.Create($"missing-resource-admin-{Guid.NewGuid():N}@local.test", "Administradora", now);
        administrator.AddRole(SystemRole.Administrator, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(player, administrator);
            await db.SaveChangesAsync();
        }

        var puzzleId = Guid.NewGuid();
        using var trainingRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/puzzles/{puzzleId}/attempts")
        {
            Content = JsonContent.Create(new SubmitTrainingPuzzleAttemptRequest("e4"))
        };
        trainingRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(trainingRequest)).StatusCode);

        var catalogId = Guid.NewGuid();
        using var catalogRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/content/{catalogId}")
        {
            Content = JsonContent.Create(new SaveContentCatalogItemRequest("BotCategory", null, "missing", "Missing", null, 0, "Active", null))
        };
        catalogRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(catalogRequest)).StatusCode);

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        var auditEvents = await verificationDb.AuditEvents.AsNoTracking().ToArrayAsync();
        Assert.Contains(auditEvents, item => item.ActorUserId == player.Id && item.Method == "POST" && item.Route == $"/api/v1/training/puzzles/{puzzleId}/attempts" && item.StatusCode == StatusCodes.Status404NotFound);
        Assert.Contains(auditEvents, item => item.ActorUserId == administrator.Id && item.Method == "PUT" && item.Route == $"/api/v1/admin/content/{catalogId}" && item.StatusCode == StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task LegacyXmlTableContractReview_RequiresBackofficeAuthentication()
    {
        var response = await _client.PostAsJsonAsync(new Uri($"/api/v1/admin/migration/xml/staging/{Guid.NewGuid()}/table-contract/reviews", UriKind.Relative), new { approve = true, fields = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AcademyOwner_CannotInspectStageOrImportGlobalLegacyMigrationData()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"migration-owner-{Guid.NewGuid():N}@local.test", "Propietario de academia", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner);
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.AcademyOwner, owner.Id);
        using var inspect = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/xml/inspect") { Content = JsonContent.Create(new InspectLegacyXmlRequest("<Table><Id>Pais</Id></Table>")) };
        inspect.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(inspect)).StatusCode);

        using var stage = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/xml/stage") { Content = JsonContent.Create(new StageLegacyXmlRequest("Tables/Pais.xml", "<Table><Id>Pais</Id></Table>")) };
        stage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(stage)).StatusCode);

        foreach (var route in new[] { "/api/v1/admin/migration/imports/countries", "/api/v1/admin/migration/imports/academies" })
        {
            using var listImports = new HttpRequestMessage(HttpMethod.Get, route);
            listImports.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(listImports)).StatusCode);
        }
    }

    [Fact]
    public async Task AcademyOwner_CannotReadTheGlobalAuditTrail()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"audit-owner-{Guid.NewGuid():N}@local.test", "Propietario de academia", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/audit?take=100");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(request)).StatusCode);
        using var retentionRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/audit/recording-retention?take=100");
        retentionRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(retentionRequest)).StatusCode);
    }

    [Fact]
    public async Task AcademyOwner_CannotReadGlobalUsersMetricsOrContentCatalogs()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"system-owner-{Guid.NewGuid():N}@local.test", "Propietario de academia", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner);
            await db.SaveChangesAsync();
        }

        var token = CreateToken(SystemRole.AcademyOwner, owner.Id);
        foreach (var route in new[] { "/api/v1/admin/summary", "/api/v1/admin/users", "/api/v1/admin/modules", "/api/v1/admin/content" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, route);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(request)).StatusCode);
        }
    }

    [Fact]
    public async Task ApprovedPaisMapping_ImportsCountriesIdempotentlyAndQuarantinesUnmanagedMedia()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"country-import-{Guid.NewGuid():N}@local.test", "Administrador de migración", now);
        administrator.AddRole(Chess.Domain.Identity.SystemRole.Administrator, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            await db.SaveChangesAsync();
        }
        var token = CreateToken(Chess.Domain.Identity.SystemRole.Administrator, administrator.Id);
        const string tableXml = "<Table><Id>Pais</Id><SingularName>País</SingularName><Columns><Column><Id>Codigo</Id><Name>Código</Name><DataType>Text</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Nombre</Id><Name>Nombre</Name><DataType>Text</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Bandera</Id><Name>Bandera</Name><DataType>Text</DataType><Required>False</Required><Implementation>Physical</Implementation></Column></Columns></Table>";
        using var stage = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/xml/stage") { Content = JsonContent.Create(new StageLegacyXmlRequest("Tables/Pais.xml", tableXml)) };
        stage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var stagedResponse = await _client.SendAsync(stage);
        Assert.True(stagedResponse.IsSuccessStatusCode, await stagedResponse.Content.ReadAsStringAsync());
        var staged = await stagedResponse.Content.ReadFromJsonAsync<LegacyXmlStagingDto>();
        Assert.NotNull(staged);

        var reviewRequest = new SubmitLegacyXmlTableContractReviewRequest(true, "Solo código y nombre; bandera requiere medio gestionado.", [
            new LegacyXmlTableFieldReviewRequest("Codigo", "Mapped", "Code"),
            new LegacyXmlTableFieldReviewRequest("Nombre", "Mapped", "Name"),
            new LegacyXmlTableFieldReviewRequest("Bandera", "ManualReview", null)
        ]);
        using var review = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/xml/staging/{staged!.Id}/table-contract/reviews") { Content = JsonContent.Create(reviewRequest) };
        review.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var reviewedResponse = await _client.SendAsync(review);
        Assert.True(reviewedResponse.IsSuccessStatusCode, await reviewedResponse.Content.ReadAsStringAsync());
        var reviewed = await reviewedResponse.Content.ReadFromJsonAsync<LegacyXmlTableMappingReviewDto>();
        Assert.NotNull(reviewed);

        var importRequest = new ImportLegacyCountriesRequest(reviewed!.Id, "legacy-readonly/Pais-20261103.json", [
            new LegacyCountryImportRowRequest("PX", "País de importación", null),
            new LegacyCountryImportRowRequest("CX", "Chile de importación", null),
            new LegacyCountryImportRowRequest("AX", "Argentina", "/legacy/flags/ar.png"),
            new LegacyCountryImportRowRequest("bad code", "Fila inválida uno", null),
            new LegacyCountryImportRowRequest("bad code", "Fila inválida dos", null)
        ]);
        using var import = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/imports/countries") { Content = JsonContent.Create(importRequest) };
        import.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var importedResponse = await _client.SendAsync(import);
        Assert.True(importedResponse.IsSuccessStatusCode, await importedResponse.Content.ReadAsStringAsync());
        var imported = await importedResponse.Content.ReadFromJsonAsync<LegacyCountryImportBatchDto>();
        Assert.NotNull(imported);
        Assert.Equal(5, imported!.TotalRows); Assert.Equal(2, imported.ImportedRows); Assert.Equal(0, imported.SkippedRows); Assert.Equal(3, imported.QuarantinedRows);
        Assert.Equal("Pais", imported.MappingReviewTableId);
        Assert.Contains(imported.Rows, row => row.SourceKey == "AX" && row.Disposition == "Quarantined" && row.Reason == "country.flag_requires_managed_media_migration");
        Assert.Equal(2, imported.Rows.Count(row => row.Reason == "country.code_invalid"));

        using var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/imports/countries") { Content = JsonContent.Create(importRequest) };
        replay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var replayResponse = await _client.SendAsync(replay);
        Assert.True(replayResponse.IsSuccessStatusCode, await replayResponse.Content.ReadAsStringAsync());
        var replayed = await replayResponse.Content.ReadFromJsonAsync<LegacyCountryImportBatchDto>();
        Assert.NotNull(replayed); Assert.Equal(imported.Id, replayed!.Id);

        using (var revert = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/countries/{imported.Id}/revert"))
        {
            revert.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var revertedResponse = await _client.SendAsync(revert);
            Assert.True(revertedResponse.IsSuccessStatusCode, await revertedResponse.Content.ReadAsStringAsync());
            var reverted = await revertedResponse.Content.ReadFromJsonAsync<LegacyCountryImportBatchDto>();
            Assert.NotNull(reverted); Assert.Equal(administrator.Id, reverted!.RevertedByUserId); Assert.NotNull(reverted.RevertedAtUtc); Assert.Equal("Reverted", reverted.LifecycleState);
        }

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(1, await verificationDb.LegacyCountryImportBatches.CountAsync(item => item.Id == imported.Id));
        Assert.Equal(2, await verificationDb.ReferenceCountries.CountAsync(item => (item.Code == "PX" || item.Code == "CX") && !item.IsActive));

        using var restore = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/countries/{imported.Id}/restore");
        restore.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var restoredResponse = await _client.SendAsync(restore);
        Assert.True(restoredResponse.IsSuccessStatusCode, await restoredResponse.Content.ReadAsStringAsync());
        var restored = await restoredResponse.Content.ReadFromJsonAsync<LegacyCountryImportBatchDto>();
        Assert.NotNull(restored); Assert.False(restored!.IsReverted); Assert.Equal("Active", restored.LifecycleState); Assert.Equal(administrator.Id, restored.RevertedByUserId); Assert.NotNull(restored.RevertedAtUtc); Assert.Equal(administrator.Id, restored.RestoredByUserId); Assert.NotNull(restored.RestoredAtUtc);
        Assert.Equal(2, await verificationDb.ReferenceCountries.CountAsync(item => (item.Code == "PX" || item.Code == "CX") && item.IsActive));

        var dependentCountry = await verificationDb.ReferenceCountries.SingleAsync(item => item.Code == "PX");
        verificationDb.Academies.Add(Academy.Create($"ROLLBACK-DEPENDENT-{Guid.NewGuid():N}", "Academia dependiente", null, administrator.Id, dependentCountry.Id, null, null, null, null, now));
        await verificationDb.SaveChangesAsync();
        using var rejectedRevert = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/countries/{imported.Id}/revert");
        rejectedRevert.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var rejectedRevertResponse = await _client.SendAsync(rejectedRevert);
        Assert.Equal(HttpStatusCode.Conflict, rejectedRevertResponse.StatusCode);
        verificationDb.ChangeTracker.Clear();
        Assert.True((await verificationDb.ReferenceCountries.SingleAsync(item => item.Id == dependentCountry.Id)).IsActive);
    }

    [Fact]
    public async Task ApprovedAcademyMapping_ImportsOnlyResolvedLocalReferencesAndSupportsSafeReversal()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"academy-import-admin-{Guid.NewGuid():N}@local.test", "Administrador de migración", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var owner = UserAccount.Create($"academy-import-owner-{Guid.NewGuid():N}@local.test", "Propietario importado", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        var country = ReferenceCountry.Create($"IMP-{Guid.NewGuid():N}"[..12], "País importación academia");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(administrator, owner);
            db.ReferenceCountries.Add(country);
            await db.SaveChangesAsync();
        }
        var token = CreateToken(SystemRole.Administrator, administrator.Id);
        const string tableXml = "<Table><Id>ACAAcademia</Id><SingularName>Academia</SingularName><Columns><Column><Id>Codigo</Id><Name>Código</Name><DataType>Text</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Nombre</Id><Name>Nombre</Name><DataType>Text</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Descripcion</Id><Name>Descripción</Name><DataType>Text</DataType><Required>False</Required><Implementation>Physical</Implementation></Column><Column><Id>Pais</Id><Name>País</Name><DataType>Reference</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Propietario</Id><Name>Propietario</Name><DataType>Reference</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Imagen</Id><Name>Logo</Name><DataType>Image</DataType><Required>False</Required><Implementation>Physical</Implementation></Column><Column><Id>Banner</Id><Name>Banner</Name><DataType>Image</DataType><Required>False</Required><Implementation>Physical</Implementation></Column></Columns></Table>";
        using var stage = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/xml/stage") { Content = JsonContent.Create(new StageLegacyXmlRequest("Tables/ACAAcademia.xml", tableXml)) };
        stage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var stagedResponse = await _client.SendAsync(stage);
        Assert.True(stagedResponse.IsSuccessStatusCode, await stagedResponse.Content.ReadAsStringAsync());
        var staged = (await stagedResponse.Content.ReadFromJsonAsync<LegacyXmlStagingDto>())!;

        var reviewRequest = new SubmitLegacyXmlTableContractReviewRequest(true, "Referencias resueltas contra IDs locales; medios manuales.", [
            new LegacyXmlTableFieldReviewRequest("Codigo", "Mapped", "Code"),
            new LegacyXmlTableFieldReviewRequest("Nombre", "Mapped", "Name"),
            new LegacyXmlTableFieldReviewRequest("Descripcion", "Mapped", "Description"),
            new LegacyXmlTableFieldReviewRequest("Pais", "ManualReview", null),
            new LegacyXmlTableFieldReviewRequest("Propietario", "ManualReview", null),
            new LegacyXmlTableFieldReviewRequest("Imagen", "ManualReview", null),
            new LegacyXmlTableFieldReviewRequest("Banner", "ManualReview", null)
        ]);
        using var review = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/xml/staging/{staged.Id}/table-contract/reviews") { Content = JsonContent.Create(reviewRequest) };
        review.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var reviewedResponse = await _client.SendAsync(review);
        Assert.True(reviewedResponse.IsSuccessStatusCode, await reviewedResponse.Content.ReadAsStringAsync());
        var reviewed = (await reviewedResponse.Content.ReadFromJsonAsync<LegacyXmlTableMappingReviewDto>())!;

        var code = $"AC-IMP-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        var importRequest = new ImportLegacyAcademiesRequest(reviewed.Id, "legacy-readonly/ACAAcademia-approved.json", [
            new LegacyAcademyImportRowRequest(code, "Academia importada", "Solo campos seguros", owner.Id, country.Id, "https://academy.example.test", "51999000111", null, null),
            new LegacyAcademyImportRowRequest("AC-MEDIA", "Academia con logo", null, owner.Id, country.Id, null, null, "/legacy/logo.png", null),
            new LegacyAcademyImportRowRequest("AC-NO-COUNTRY", "Academia sin país resuelto", null, owner.Id, null, null, null, null, null)
        ]);
        using var import = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/imports/academies") { Content = JsonContent.Create(importRequest) };
        import.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var importedResponse = await _client.SendAsync(import);
        Assert.True(importedResponse.IsSuccessStatusCode, await importedResponse.Content.ReadAsStringAsync());
        var imported = (await importedResponse.Content.ReadFromJsonAsync<LegacyAcademyImportBatchDto>())!;
        Assert.Equal(3, imported.TotalRows); Assert.Equal(1, imported.ImportedRows); Assert.Equal(0, imported.SkippedRows); Assert.Equal(2, imported.QuarantinedRows);
        Assert.Equal("ACAAcademia", imported.MappingReviewTableId);
        Assert.Contains(imported.Rows, row => row.Reason == "academy.media_requires_managed_media_migration");
        Assert.Contains(imported.Rows, row => row.Reason == "academy.country_resolution_required");

        using var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/imports/academies") { Content = JsonContent.Create(importRequest) };
        replay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var replayed = (await (await _client.SendAsync(replay)).Content.ReadFromJsonAsync<LegacyAcademyImportBatchDto>())!;
        Assert.Equal(imported.Id, replayed.Id);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var importedAcademy = await verificationDb.Academies.SingleAsync(item => item.Code == code);
        Assert.Equal(owner.Id, importedAcademy.OwnerUserId); Assert.Equal(country.Id, importedAcademy.CountryId); Assert.True(importedAcademy.IsActive);
        using (var revert = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/academies/{imported.Id}/revert"))
        {
            revert.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.True((await _client.SendAsync(revert)).IsSuccessStatusCode);
        }
        verificationDb.ChangeTracker.Clear();
        Assert.False((await verificationDb.Academies.SingleAsync(item => item.Id == importedAcademy.Id)).IsActive);

        using (var restore = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/academies/{imported.Id}/restore"))
        {
            restore.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            Assert.True((await _client.SendAsync(restore)).IsSuccessStatusCode);
        }
        verificationDb.ChangeTracker.Clear();
        Assert.True((await verificationDb.Academies.SingleAsync(item => item.Id == importedAcademy.Id)).IsActive);
        verificationDb.AcademyCourses.Add(AcademyCourse.Create(importedAcademy.Id, $"DEP-{Guid.NewGuid():N}"[..20], "Curso dependiente", null, now));
        await verificationDb.SaveChangesAsync();
        using var rejectedRevert = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/academies/{imported.Id}/revert");
        rejectedRevert.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(rejectedRevert)).StatusCode);
    }

    [Fact]
    public async Task ApprovedCourseMapping_ImportsOnlyResolvedAcademiesAndSupportsSafeReversal()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"course-import-admin-{Guid.NewGuid():N}@local.test", "Administrador de migración", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var academy = Academy.Create($"COURSE-IMPORT-{Guid.NewGuid():N}"[..30], "Academia del curso", null, administrator.Id, null, null, null, null, null, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator); db.Academies.Add(academy);
            await db.SaveChangesAsync();
        }
        var token = CreateToken(SystemRole.Administrator, administrator.Id);
        const string tableXml = "<Table><Id>ACACurso</Id><SingularName>Curso</SingularName><Columns><Column><Id>Codigo</Id><Name>Código</Name><DataType>Text</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Nombre</Id><Name>Nombre</Name><DataType>Text</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Descripcion</Id><Name>Descripción</Name><DataType>Text</DataType><Required>False</Required><Implementation>Physical</Implementation></Column><Column><Id>ACAAcademia</Id><Name>Academia</Name><DataType>Reference</DataType><Required>True</Required><Implementation>Physical</Implementation></Column><Column><Id>Imagen</Id><Name>Imagen</Name><DataType>Image</DataType><Required>False</Required><Implementation>Physical</Implementation></Column><Column><Id>Banner</Id><Name>Banner</Name><DataType>Image</DataType><Required>False</Required><Implementation>Physical</Implementation></Column></Columns></Table>";
        using var stage = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/xml/stage") { Content = JsonContent.Create(new StageLegacyXmlRequest("Tables/ACACurso.xml", tableXml)) };
        stage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var staged = (await (await _client.SendAsync(stage)).Content.ReadFromJsonAsync<LegacyXmlStagingDto>())!;
        var reviewRequest = new SubmitLegacyXmlTableContractReviewRequest(true, "Academia resuelta localmente; medios manuales.", [
            new LegacyXmlTableFieldReviewRequest("Codigo", "Mapped", "Code"), new LegacyXmlTableFieldReviewRequest("Nombre", "Mapped", "Name"), new LegacyXmlTableFieldReviewRequest("Descripcion", "Mapped", "Description"),
            new LegacyXmlTableFieldReviewRequest("ACAAcademia", "ManualReview", null), new LegacyXmlTableFieldReviewRequest("Imagen", "ManualReview", null), new LegacyXmlTableFieldReviewRequest("Banner", "ManualReview", null)
        ]);
        using var review = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/xml/staging/{staged.Id}/table-contract/reviews") { Content = JsonContent.Create(reviewRequest) };
        review.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var reviewed = (await (await _client.SendAsync(review)).Content.ReadFromJsonAsync<LegacyXmlTableMappingReviewDto>())!;
        var code = $"CUR-IMP-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        var request = new ImportLegacyCoursesRequest(reviewed.Id, "legacy-readonly/ACACurso-approved.json", [
            new LegacyCourseImportRowRequest(code, "Curso importado", "Contenido seguro", academy.Id, null, null),
            new LegacyCourseImportRowRequest("CUR-MEDIA", "Curso con imagen", null, academy.Id, "/legacy/course.png", null),
            new LegacyCourseImportRowRequest("CUR-NO-ACADEMY", "Curso sin academia", null, Guid.Empty, null, null)
        ]);
        using var import = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/imports/courses") { Content = JsonContent.Create(request) };
        import.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var imported = (await (await _client.SendAsync(import)).Content.ReadFromJsonAsync<LegacyCourseImportBatchDto>())!;
        Assert.Equal(1, imported.ImportedRows); Assert.Equal(2, imported.QuarantinedRows);
        Assert.Equal("ACACurso", imported.MappingReviewTableId);
        Assert.Contains(imported.Rows, row => row.Reason == "course.media_requires_managed_media_migration"); Assert.Contains(imported.Rows, row => row.Reason == "course.academy_resolution_required");
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var importedCourse = await verificationDb.AcademyCourses.SingleAsync(item => item.Code == code);
        using (var revert = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/courses/{imported.Id}/revert")) { revert.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token); Assert.True((await _client.SendAsync(revert)).IsSuccessStatusCode); }
        verificationDb.ChangeTracker.Clear(); Assert.False((await verificationDb.AcademyCourses.SingleAsync(item => item.Id == importedCourse.Id)).IsActive);
        using (var restore = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/courses/{imported.Id}/restore")) { restore.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token); Assert.True((await _client.SendAsync(restore)).IsSuccessStatusCode); }
        verificationDb.ChangeTracker.Clear(); Assert.True((await verificationDb.AcademyCourses.SingleAsync(item => item.Id == importedCourse.Id)).IsActive);
        verificationDb.CourseOfferings.Add(CourseOffering.Create(academy.Id, importedCourse.Id, administrator.Id, "Oferta dependiente", null, now, now.AddDays(1), 0, 1, 0, null)); await verificationDb.SaveChangesAsync();
        using var rejectedRevert = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/migration/imports/courses/{imported.Id}/revert"); rejectedRevert.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token); Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(rejectedRevert)).StatusCode);
    }

    [Fact]
    public async Task StudentClassroomBoard_RequiresAuthentication()
    {
        var response = await _client.GetAsync(new Uri($"/api/v1/learning/classroom-sessions/{Guid.NewGuid()}/board", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TrainingPuzzles_RequireAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/training/puzzles", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TrainingPuzzle_PersistsAValidatedAttemptAndRejectsReplayAfterSolved()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"training-{Guid.NewGuid():N}@local.test", "Alumno entrenamiento", now);
        var topic = PuzzleTopic.Create($"TOPIC-{Guid.NewGuid():N}", "Táctica", null, 0, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"PUZZLE-{Guid.NewGuid():N}", "Mate de prueba", "Ejercicio de integración", 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, PublicationStatus.Active, now, 2);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(player); db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle);
            await db.SaveChangesAsync();
        }
        var commandId = Guid.NewGuid();
        using var submit = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/puzzles/{puzzle.Id}/attempts") { Content = JsonContent.Create(new SubmitTrainingPuzzleAttemptRequest(" e2 e4 ", commandId)) };
        submit.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var accepted = await _client.SendAsync(submit);
        Assert.True(accepted.IsSuccessStatusCode, await accepted.Content.ReadAsStringAsync());
        var attempt = await accepted.Content.ReadFromJsonAsync<TrainingPuzzleAttemptDto>();
        Assert.NotNull(attempt); Assert.True(attempt!.IsCorrect); Assert.Equal(1, attempt.AttemptNumber);

        using (var reviewedCatalogRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/training/puzzles"))
        {
            reviewedCatalogRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
            var reviewedCatalogResponse = await _client.SendAsync(reviewedCatalogRequest);
            Assert.True(reviewedCatalogResponse.IsSuccessStatusCode, await reviewedCatalogResponse.Content.ReadAsStringAsync());
            var reviewedPuzzle = Assert.Single((await reviewedCatalogResponse.Content.ReadFromJsonAsync<TrainingPuzzleDto[]>())!, item => item.Id == puzzle.Id);
            Assert.Equal("e2e4", reviewedPuzzle.ReviewSolution);
        }

        using var replay = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/puzzles/{puzzle.Id}/attempts") { Content = JsonContent.Create(new SubmitTrainingPuzzleAttemptRequest("e2e4", commandId)) };
        replay.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var replayed = await _client.SendAsync(replay);
        Assert.True(replayed.IsSuccessStatusCode, await replayed.Content.ReadAsStringAsync());
        Assert.Equal(1, (await replayed.Content.ReadFromJsonAsync<TrainingPuzzleAttemptDto>())!.AttemptNumber);

        using var newCommand = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/puzzles/{puzzle.Id}/attempts") { Content = JsonContent.Create(new SubmitTrainingPuzzleAttemptRequest("e2e4", Guid.NewGuid())) };
        newCommand.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, player.Id));
        var rejected = await _client.SendAsync(newCommand);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        var body = await rejected.Content.ReadAsStringAsync();
        Assert.Contains("training.puzzle_already_solved", body, StringComparison.Ordinal);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.TrainingPuzzleAttempts.Where(item => item.PuzzleId == puzzle.Id && item.UserId == player.Id).ToArrayAsync());
    }

    [Fact]
    public async Task TrainingPuzzleStep_ValidatesThePlayerPrefixAndReturnsOnlyTheAutomaticReply()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"training-steps-{Guid.NewGuid():N}@local.test", "Alumno secuencias", now);
        var topic = PuzzleTopic.Create($"TOPIC-STEPS-{Guid.NewGuid():N}", "Combinaciones", null, 0, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"PUZZLE-STEPS-{Guid.NewGuid():N}", "Secuencia de tres medias jugadas", null, 0, null, "", "", "g1f3", "e2e4 e7e5 g1f3", "Normal", null, PublicationStatus.Active, now, 3);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(player); db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle);
            await db.SaveChangesAsync();
        }
        var token = CreateToken(SystemRole.Player, player.Id);

        async Task<TrainingPuzzleStepDto> StepAsync(string answer)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/puzzles/{puzzle.Id}/steps") { Content = JsonContent.Create(new ValidateTrainingPuzzleStepRequest(answer)) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<TrainingPuzzleStepDto>())!;
        }

        var first = await StepAsync("e2e4");
        Assert.True(first.IsAccepted);
        Assert.Equal(["e7e5"], first.AutomaticMoves);
        Assert.False(first.IsComplete);

        var wrong = await StepAsync("e2e4 e7e5 f1c4");
        Assert.False(wrong.IsAccepted);
        Assert.Empty(wrong.AutomaticMoves);
        Assert.False(wrong.IsComplete);

        var last = await StepAsync("e2e4 e7e5 g1f3");
        Assert.True(last.IsAccepted);
        Assert.Empty(last.AutomaticMoves);
        Assert.True(last.IsComplete);

        using var catalogRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/training/puzzles");
        catalogRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var catalogResponse = await _client.SendAsync(catalogRequest);
        var payload = await catalogResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("e7e5", payload, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrainingPuzzleCatalog_ProjectsOnlyActiveTopicModeAndOrderWithoutSolutionData()
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"training-catalog-{Guid.NewGuid():N}@local.test", "Catálogo entrenamiento", now);
        var activeTopic = PuzzleTopic.Create($"TOPIC-ACTIVE-{Guid.NewGuid():N}", "Táctica", null, 4, PublicationStatus.Active, now);
        var inactiveTopic = PuzzleTopic.Create($"TOPIC-INACTIVE-{Guid.NewGuid():N}", "Tema archivado", null, 5, PublicationStatus.Archived, now);
        var visible = Puzzle.Create(activeTopic.Id, $"PUZZLE-VISIBLE-{Guid.NewGuid():N}", "Ataque doble", "Ejercicio visible", 7, null, "1. e4", "e2e4", "h7h8q", "h7h8q", "Rush", "Busca la promoción.", PublicationStatus.Active, now);
        var otherMode = Puzzle.Create(activeTopic.Id, $"PUZZLE-OTHER-MODE-{Guid.NewGuid():N}", "Otro modo", null, 8, null, "1. e4", "e2e4", "secret-normal", "secret-normal", "Normal", null, PublicationStatus.Active, now);
        var hiddenByTopic = Puzzle.Create(inactiveTopic.Id, $"PUZZLE-TOPIC-HIDDEN-{Guid.NewGuid():N}", "No visible", null, 0, null, "1. e4", "e2e4", "secret-topic", "secret-topic", "Normal", null, PublicationStatus.Active, now);
        var hiddenByStatus = Puzzle.Create(activeTopic.Id, $"PUZZLE-STATUS-HIDDEN-{Guid.NewGuid():N}", "No activo", null, 1, null, "1. e4", "e2e4", "secret-status", "secret-status", "Normal", null, PublicationStatus.Archived, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(player); db.PuzzleTopics.AddRange(activeTopic, inactiveTopic); db.Puzzles.AddRange(visible, otherMode, hiddenByTopic, hiddenByStatus);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(new Uri("/api/v1/training/puzzles", UriKind.Relative))).StatusCode);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/training/puzzles");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadAsStringAsync();
        var catalog = (await response.Content.ReadFromJsonAsync<TrainingPuzzleDto[]>())!;

        var projected = Assert.Single(catalog, item => item.Id == visible.Id);
        Assert.Equal(activeTopic.Id, projected.TopicId);
        Assert.Equal("Táctica", projected.TopicName);
        Assert.Equal(7, projected.SortOrder);
        Assert.Equal("Rush", projected.Mode);
        Assert.Null(projected.ReviewSolution);
        Assert.DoesNotContain(hiddenByTopic.Id, catalog.Select(item => item.Id));
        Assert.DoesNotContain(hiddenByStatus.Id, catalog.Select(item => item.Id));
        Assert.DoesNotContain("h7h8q", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-topic", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-status", payload, StringComparison.Ordinal);

        using var filteredRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/training/puzzles?topicId={activeTopic.Id}&mode=Rush");
        filteredRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        var filteredResponse = await _client.SendAsync(filteredRequest);
        Assert.Equal(HttpStatusCode.OK, filteredResponse.StatusCode);
        var filtered = (await filteredResponse.Content.ReadFromJsonAsync<TrainingPuzzleDto[]>())!;
        Assert.Single(filtered);
        Assert.Equal(visible.Id, filtered[0].Id);

        using var invalidFilterRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/training/puzzles?mode={new string('x', 41)}");
        invalidFilterRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, player.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(invalidFilterRequest)).StatusCode);
    }

    [Fact]
    public async Task BattleRush_RequiresAuthenticationAndItsConfigurationRequiresAdministrator()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(new Uri("/api/v1/training/battle-rush", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(new Uri("/api/v1/admin/training/battle-rush/configuration", UriKind.Relative))).StatusCode);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/training/battle-rush/configuration");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player));
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task BattleRushConfiguration_RejectsAStaleAdministrativeRevisionWithoutOverwritingTheDurableRules()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"battle-configuration-admin-{Guid.NewGuid():N}@local.test", "Administradora de configuración", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var configuration = BattleRushConfiguration.Create(3, 10, 3, now);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.BattleRushConfigurations.Add(configuration);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> SaveAsync(int durationMinutes, long expectedRevision)
        {
            var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/training/battle-rush/configuration")
            {
                Content = JsonContent.Create(new SaveBattleRushConfigurationRequest(durationMinutes, 10, 3, expectedRevision))
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            return await client.SendAsync(request);
        }

        using var accepted = await SaveAsync(5, configuration.Revision);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var durable = await accepted.Content.ReadFromJsonAsync<BattleRushConfigurationDto>();
        Assert.NotNull(durable);
        Assert.Equal(1, durable!.Revision);

        using var stale = await SaveAsync(9, configuration.Revision);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Contains("battle_rush.configuration_conflict", await stale.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        using var verification = factory.Services.CreateScope();
        var persisted = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().BattleRushConfigurations.SingleAsync(item => item.Id == configuration.Id);
        Assert.Equal(5, persisted.DurationMinutes);
        Assert.Equal(1, persisted.Revision);
    }

    [Fact]
    public async Task ClassroomChat_RequiresAuthentication()
    {
        var response = await _client.GetAsync(new Uri($"/api/v1/learning/classroom-sessions/{Guid.NewGuid()}/messages", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TeacherClassroomChat_RequiresAuthentication()
    {
        var response = await _client.PostAsJsonAsync(new Uri($"/api/v1/teaching/sessions/{Guid.NewGuid()}/messages", UriKind.Relative), new { body = "Hola" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AssignmentSubmission_RequiresAuthentication()
    {
        var response = await _client.PostAsJsonAsync(new Uri($"/api/v1/learning/assignments/{Guid.NewGuid()}/attempts", UriKind.Relative), new { answer = "e4" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AssignmentProgressReset_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/learning/assignments/{Guid.NewGuid()}/progress/reset", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AssignmentProgressMove_RequiresAuthentication()
    {
        var response = await _client.PostAsJsonAsync(
            new Uri($"/api/v1/learning/assignments/{Guid.NewGuid()}/progress/moves", UriKind.Relative),
            new { from = "e2", to = "e4", expectedRevision = 0 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AssignmentResults_RequireAuthentication()
    {
        var response = await _client.GetAsync(new Uri($"/api/v1/admin/academies/{Guid.NewGuid()}/offerings/{Guid.NewGuid()}/classroom-sessions/{Guid.NewGuid()}/assignments/{Guid.NewGuid()}/attempts", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task StudentAttendance_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/learning/classroom-sessions/{Guid.NewGuid()}/attendance/join", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TeachingPortal_RequiresAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/teaching/mine", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TournamentWithdrawal_RequiresAuthentication()
    {
        var response = await _client.DeleteAsync(new Uri($"/api/v1/tournaments/{Guid.NewGuid()}/registrations/me", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TournamentRoundStart_RequiresAdministratorAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/admin/tournaments/{Guid.NewGuid()}/start", UriKind.Relative), null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TeachingAttendance_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/teaching/sessions/{Guid.NewGuid()}/attendance/{Guid.NewGuid()}", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TeachingAssignments_RequireAuthentication()
    {
        var response = await _client.GetAsync(new Uri($"/api/v1/teaching/sessions/{Guid.NewGuid()}/assignments", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TeachingAssignmentCreation_RequiresAuthentication()
    {
        var response = await _client.PostAsJsonAsync(new Uri($"/api/v1/teaching/sessions/{Guid.NewGuid()}/assignments", UriKind.Relative), new { puzzleId = Guid.NewGuid(), maximumAttempts = 1 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TeachingFeedback_RequiresAuthentication()
    {
        var response = await _client.PutAsJsonAsync(new Uri($"/api/v1/teaching/sessions/{Guid.NewGuid()}/assignments/{Guid.NewGuid()}/attempts/{Guid.NewGuid()}/feedback", UriKind.Relative), new { feedback = "Buen intento" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ContentProgress_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/learning/course-sheets/{Guid.NewGuid()}/complete", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ContentProgress_ReplayingTheSameCourseSheetCompletionIsIdempotent()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"content-progress-owner-{suffix}@local.test", "Propietario contenido", now);
        var student = UserAccount.Create($"content-progress-student-{suffix}@local.test", "Alumno contenido", now);
        var outsider = UserAccount.Create($"content-progress-outsider-{suffix}@local.test", "Alumno ajeno", now);
        var academy = Academy.Create($"CP-{suffix}", "Academia contenido", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"CP-C-{suffix}", "Curso contenido", null, now);
        var module = CourseModule.Create(course.Id, "Módulo visible", 1, now);
        var category = CourseCategory.Create(module.Id, "Categoría visible", null, 1);
        var activity = CourseActivity.Create(category.Id, "Actividad visible", null, "lesson", 10, null, 1);
        var sheet = CourseSheet.Create(activity.Id, "Ficha idempotente", null, "Contenido", 1m, 1);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta contenido", null, now.AddDays(-1), now.AddDays(10), 0m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, offering.SessionCount, now);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student, outsider);
            db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseModules.Add(module); db.CourseCategories.Add(category); db.CourseActivities.Add(activity); db.CourseSheets.Add(sheet); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
        }

        async Task CompleteAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/complete");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            var response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        await CompleteAsync();
        await CompleteAsync();

        using (var foreignComplete = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/complete"))
        {
            foreignComplete.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(foreignComplete)).StatusCode);
        }

        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.LearningContentProgresses.Where(item => item.StudentUserId == student.Id && item.CourseSheetId == sheet.Id).ToArrayAsync());
        Assert.Empty(await verificationDb.LearningContentProgresses.Where(item => item.StudentUserId == outsider.Id && item.CourseSheetId == sheet.Id).ToArrayAsync());
        Assert.Equal(2, await verificationDb.AuditEvents.CountAsync(item => item.ActorUserId == student.Id && item.Method == "POST" && item.Route == $"/api/v1/learning/course-sheets/{sheet.Id}/complete" && item.StatusCode == StatusCodes.Status204NoContent));
        Assert.Contains(await verificationDb.AuditEvents.Where(item => item.ActorUserId == outsider.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == $"/api/v1/learning/course-sheets/{sheet.Id}/complete" && item.StatusCode == StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task StudentLearning_ContentIsAvailableOnlyWhileTeacherHasTheClassroomOpen()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var teacher = UserAccount.Create($"content-gate-teacher-{suffix}@local.test", "Docente contenido", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"content-gate-student-{suffix}@local.test", "Alumno contenido", now);
        var academy = Academy.Create($"CG-{suffix}", "Academia contenido protegido", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"CG-C-{suffix}", "Curso protegido", null, now);
        var module = CourseModule.Create(course.Id, "Módulo protegido", 1, now);
        var category = CourseCategory.Create(module.Id, "Categoría", null, 1);
        var activity = CourseActivity.Create(category.Id, "Lección", null, "lesson", 10, null, 1);
        var sheet = CourseSheet.Create(activity.Id, "Contenido", null, "Contenido del aula", 1m, 1);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Grupo protegido", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 10, null);
        offering.ConfigureClassroom(OfferingClassroomMode.Free, now.AddDays(-1));
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, offering.SessionCount, now);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddMinutes(-5), now.AddHours(1), "jitsi2.lexonlms.com");

        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(teacher, student);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseModules.Add(module);
            db.CourseCategories.Add(category);
            db.CourseActivities.Add(activity);
            db.CourseSheets.Add(sheet);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
        }

        async Task<StudentEnrollmentDto> GetLearningAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/mine");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            using var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return Assert.Single((await response.Content.ReadFromJsonAsync<StudentEnrollmentDto[]>())!, item => item.EnrollmentId == enrollment.Id);
        }

        var initialLearning = await GetLearningAsync();
        Assert.Equal("Free", initialLearning.ClassroomMode);
        Assert.Empty(initialLearning.Content);

        using (var opening = _factory.Services.CreateScope())
        {
            var db = opening.ServiceProvider.GetRequiredService<ChessDbContext>();
            (await db.ClassroomSessions.SingleAsync(item => item.Id == session.Id)).Open();
            await db.SaveChangesAsync();
        }
        var openLearning = await GetLearningAsync();
        Assert.Equal("Módulo protegido", Assert.Single(openLearning.Content).Name);
        var openSession = Assert.Single(openLearning.Sessions, item => item.Id == session.Id);
        Assert.False(openSession.TransmissionActive);
        Assert.StartsWith("https://jitsi2.lexonlms.com/XT.Lexon.Session.", openSession.MeetingUrl, StringComparison.Ordinal);

        using (var closing = _factory.Services.CreateScope())
        {
            var db = closing.ServiceProvider.GetRequiredService<ChessDbContext>();
            (await db.ClassroomSessions.SingleAsync(item => item.Id == session.Id)).Close();
            await db.SaveChangesAsync();
        }
        Assert.Empty((await GetLearningAsync()).Content);
    }

    [Fact]
    public async Task AssignedTeacher_CanToggleLegacyActivityVisibility_AndStudentsReceiveOnlyPublicContent()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var teacher = UserAccount.Create($"visibility-teacher-{suffix}@local.test", "Docente visibilidad", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"visibility-student-{suffix}@local.test", "Alumno visibilidad", now);
        var academy = Academy.Create($"VIS-{suffix}", "Academia visibilidad", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"VIS-C-{suffix}", "Curso visibilidad", null, now);
        var module = CourseModule.Create(course.Id, "Módulo", 1, now);
        var category = CourseCategory.Create(module.Id, "Categoría", null, 1);
        var activity = CourseActivity.Create(category.Id, "Evaluación habilitable", null, "test", 10, 5, 1);
        var sheet = CourseSheet.Create(activity.Id, "Pregunta", null, "Contenido público", 1m, 1);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Grupo visibilidad", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, offering.SessionCount, now);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddHours(-1), now.AddHours(1), "meet.jit.si");
        session.Open();

        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(teacher, student);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseModules.Add(module);
            db.CourseCategories.Add(category);
            db.CourseActivities.Add(activity);
            db.CourseSheets.Add(sheet);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
        }

        var published = _factory.Services.GetRequiredService<RecordingClassroomRealtimePublisher>();
        published.Reset();

        async Task<CourseActivityDto> SetVisibilityAsync(bool isVisible)
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/activities/{activity.Id}/visibility")
            {
                Content = JsonContent.Create(new UpdateCourseActivityVisibilityRequest(isVisible))
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            using var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<CourseActivityDto>())!;
        }

        async Task<CourseContentModuleDto[]> GetTeacherContentAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/content");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            using var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<CourseContentModuleDto[]>())!;
        }

        async Task<StudentEnrollmentDto[]> GetStudentLearningAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/mine");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            using var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<StudentEnrollmentDto[]>())!;
        }

        Assert.False((await SetVisibilityAsync(false)).IsVisible);
        Assert.True(published.ContentVisibilityChanges.TryDequeue(out var hidden));
        Assert.Equal((session.Id, course.Id, activity.Id, false), (hidden!.ClassroomSessionId, hidden.CourseId, hidden.ActivityId, hidden.IsVisible));
        Assert.False(Assert.Single((await GetTeacherContentAsync()).Single().Categories.Single().Activities).IsVisible);
        Assert.Empty((await GetStudentLearningAsync()).Single(item => item.EnrollmentId == enrollment.Id).Content.Single().Categories.Single().Activities);
        using (var hiddenDirectAccess = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/course-sheets/{sheet.Id}/complete"))
        {
            hiddenDirectAccess.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            using var response = await _client.SendAsync(hiddenDirectAccess);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        Assert.True((await SetVisibilityAsync(true)).IsVisible);
        Assert.True(published.ContentVisibilityChanges.TryDequeue(out var visible));
        Assert.Equal((session.Id, course.Id, activity.Id, true), (visible!.ClassroomSessionId, visible.CourseId, visible.ActivityId, visible.IsVisible));
        Assert.True(Assert.Single((await GetStudentLearningAsync()).Single(item => item.EnrollmentId == enrollment.Id).Content.Single().Categories.Single().Activities).IsVisible);

        async Task<CourseContentModuleDto[]> SaveContentAsync(HttpMethod method, string path, object body)
        {
            using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            using var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<CourseContentModuleDto[]>())!;
        }

        async Task<CourseContentModuleDto[]> DeleteContentAsync(string path)
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, path);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            using var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<CourseContentModuleDto[]>())!;
        }

        var preparedModules = await SaveContentAsync(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/content/modules", new CreateCourseModuleRequest("Estrategia", 2));
        var preparedModule = preparedModules.Single(item => item.Name == "Estrategia");
        var legacyDefaultCategory = Assert.Single(preparedModule.Categories);
        Assert.Equal("Categoría", legacyDefaultCategory.Name);
        var legacyDefaultActivity = Assert.Single(legacyDefaultCategory.Activities);
        Assert.Equal("Tablero", legacyDefaultActivity.Name);
        Assert.Equal("board", legacyDefaultActivity.ActivityType);
        Assert.True(legacyDefaultActivity.IsVisible);
        Assert.Equal("Hoja", Assert.Single(legacyDefaultActivity.Sheets).Name);
        var updatedModules = await SaveContentAsync(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/content/modules/{preparedModule.Id}", new UpdateCourseModuleRequest("Estrategia", 2, "Desarrollo del módulo", false));
        var updatedModule = updatedModules.Single(item => item.Id == preparedModule.Id);
        Assert.Equal("Desarrollo del módulo", updatedModule.Description);
        Assert.False(updatedModule.IsVisible);
        var preparedCategories = await SaveContentAsync(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/content/modules/{preparedModule.Id}/categories", new CreateCourseCategoryRequest("Finales", "Preparación contextual", 1));
        var preparedCategory = preparedCategories.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Name == "Finales");
        var updatedCategories = await SaveContentAsync(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/content/categories/{preparedCategory.Id}", new UpdateCourseCategoryRequest("Finales", "Preparación contextual completa", 1, false));
        var updatedCategory = updatedCategories.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Id == preparedCategory.Id);
        Assert.Equal("Preparación contextual completa", updatedCategory.Description);
        Assert.False(updatedCategory.IsVisible);
        var preparedActivities = await SaveContentAsync(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/content/categories/{preparedCategory.Id}/activities", new CreateCourseActivityRequest("Final de torres", "Actividad del aula", "test", 20, 1, 2));
        var preparedActivity = preparedActivities.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Id == preparedCategory.Id).Activities.Single(item => item.Name == "Final de torres");
        var updatedActivities = await SaveContentAsync(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/content/activities/{preparedActivity.Id}", new UpdateCourseActivityRequest("Final de torres", "Actividad completa", "test", 25, 3, 2, false));
        var updatedActivity = updatedActivities.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Id == preparedCategory.Id).Activities.Single(item => item.Id == preparedActivity.Id);
        Assert.Equal("Actividad completa", updatedActivity.Description);
        Assert.Equal(25, updatedActivity.EstimatedMinutes);
        Assert.Equal(3, updatedActivity.MaximumQuestions);
        Assert.False(updatedActivity.IsVisible);
        var preparedSheets = await SaveContentAsync(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/content/activities/{preparedActivity.Id}/sheets", new CreateCourseSheetRequest("Posición clave", "Explicación", "Juega con blancas", 2m, 2, "UnaOpcion"));
        var preparedSheet = preparedSheets.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Id == preparedCategory.Id).Activities.Single(item => item.Id == preparedActivity.Id).Sheets.Single(item => item.Name == "Posición clave");
        var withCorrectOption = await SaveContentAsync(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/content/sheets/{preparedSheet.Id}/options", new CreateCourseSheetOptionRequest("Torre", "Pieza mayor", true, 1));
        var withAllOptions = await SaveContentAsync(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/content/sheets/{preparedSheet.Id}/options", new CreateCourseSheetOptionRequest("Peón", "Pieza menor", false, 2));
        var authoredSheet = withAllOptions.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Id == preparedCategory.Id).Activities.Single(item => item.Id == preparedActivity.Id).Sheets.Single(item => item.Id == preparedSheet.Id);
        Assert.Contains(withCorrectOption.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Id == preparedCategory.Id).Activities.Single(item => item.Id == preparedActivity.Id).Sheets.Single(item => item.Id == preparedSheet.Id).Options!, option => option.Name == "Torre" && option.IsCorrect);
        Assert.Collection(authoredSheet.Options!,
            option => Assert.Equal("Torre", option.Name),
            option => Assert.Equal("Peón", option.Name));
        var withoutSheet = await DeleteContentAsync($"/api/v1/teaching/sessions/{session.Id}/content/sheets/{preparedSheet.Id}");
        Assert.DoesNotContain(withoutSheet.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Id == preparedCategory.Id).Activities.Single(item => item.Id == preparedActivity.Id).Sheets, item => item.Id == preparedSheet.Id);
        var withoutActivity = await DeleteContentAsync($"/api/v1/teaching/sessions/{session.Id}/content/activities/{preparedActivity.Id}");
        Assert.DoesNotContain(withoutActivity.Single(item => item.Id == preparedModule.Id).Categories.Single(item => item.Id == preparedCategory.Id).Activities, item => item.Id == preparedActivity.Id);
        var withoutCategory = await DeleteContentAsync($"/api/v1/teaching/sessions/{session.Id}/content/categories/{preparedCategory.Id}");
        Assert.DoesNotContain(withoutCategory.Single(item => item.Id == preparedModule.Id).Categories, item => item.Id == preparedCategory.Id);
        var withoutModule = await DeleteContentAsync($"/api/v1/teaching/sessions/{session.Id}/content/modules/{preparedModule.Id}");
        Assert.DoesNotContain(withoutModule, item => item.Id == preparedModule.Id);
    }

    [Fact]
    public async Task Homework_FollowsTheLegacyMaterialDeliveryAndTeacherReviewLifecycle()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var teacher = UserAccount.Create($"homework-teacher-{suffix}@local.test", "Docente tarea", now); teacher.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"homework-student-{suffix}@local.test", "Alumno tarea", now);
        var pendingStudent = UserAccount.Create($"homework-pending-{suffix}@local.test", "Alumno pendiente", now);
        var outsider = UserAccount.Create($"homework-outsider-{suffix}@local.test", "Ajeno tarea", now);
        var academy = Academy.Create($"HW-{suffix}", "Academia tarea", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"HW-C-{suffix}", "Curso tarea", null, now);
        var module = CourseModule.Create(course.Id, "Módulo", 1, now);
        var category = CourseCategory.Create(module.Id, "Categoría", null, 1);
        var activity = CourseActivity.Create(category.Id, "Tarea general", "Entrega un archivo", "homework", 30, null, 1);
        var sheet = CourseSheet.Create(activity.Id, "Análisis", "Instrucciones", "Analiza la posición", 20m, 1);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Grupo tarea", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, offering.SessionCount, now);
        var pendingEnrollment = Enrollment.Create(academy.Id, offering.Id, pendingStudent.Id, 0m, offering.SessionCount, now);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddHours(-1), now.AddHours(1), "meet.jit.si"); session.Open();
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(teacher, student, pendingStudent, outsider); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseModules.Add(module); db.CourseCategories.Add(category); db.CourseActivities.Add(activity); db.CourseSheets.Add(sheet); db.CourseOfferings.Add(offering); db.Enrollments.AddRange(enrollment, pendingEnrollment); db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
        }

        static MultipartFormDataContent FileContent(string value, string fileName)
        {
            var form = new MultipartFormDataContent();
            var bytes = new ByteArrayContent(Encoding.UTF8.GetBytes(value));
            bytes.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
            form.Add(bytes, "file", fileName);
            return form;
        }
        async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, SystemRole role, Guid actor, HttpContent? content = null)
        {
            var request = new HttpRequestMessage(method, path) { Content = content };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, actor));
            return await _client.SendAsync(request);
        }

        using (var material = await SendAsync(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/content/sheets/{sheet.Id}/material", SystemRole.Teacher, teacher.Id, FileContent("Guía del docente", "guia.txt")))
        {
            Assert.Equal(HttpStatusCode.OK, material.StatusCode);
            Assert.Equal("guia.txt", (await material.Content.ReadFromJsonAsync<CourseMaterialAttachmentDto>())!.FileName);
        }
        StudentHomeworkSubmissionDto submitted;
        using (var response = await SendAsync(HttpMethod.Post, $"/api/v1/learning/enrollments/{enrollment.Id}/homework/{sheet.Id}/submission", SystemRole.Player, student.Id, FileContent("Análisis del alumno", "tarea.txt")))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            submitted = (await response.Content.ReadFromJsonAsync<StudentHomeworkSubmissionDto>())!;
            Assert.Equal("Submitted", submitted.Status);
        }
        using (var duplicate = await SendAsync(HttpMethod.Post, $"/api/v1/learning/enrollments/{enrollment.Id}/homework/{sheet.Id}/submission", SystemRole.Player, student.Id, FileContent("Segundo intento", "otro.txt")))
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using (var foreignDownload = await SendAsync(HttpMethod.Get, $"/api/v1/learning/homework-submissions/{submitted.Id}/file", SystemRole.Player, outsider.Id))
            Assert.Equal(HttpStatusCode.NotFound, foreignDownload.StatusCode);

        using (var results = await SendAsync(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/homework/{activity.Id}/results", SystemRole.Teacher, teacher.Id))
        {
            Assert.True(results.IsSuccessStatusCode, await results.Content.ReadAsStringAsync());
            var report = (await results.Content.ReadFromJsonAsync<TeacherHomeworkResultsDto>())!;
            Assert.Equal(activity.Id, report.CourseActivityId);
            Assert.Collection(report.Students.OrderBy(x => x.StudentName),
                pending => { Assert.Equal("Alumno pendiente", pending.StudentName); Assert.Equal(0, pending.SubmittedSheets); Assert.Equal("Pending", Assert.Single(pending.Sheets).Status); },
                delivered => { Assert.Equal("Alumno tarea", delivered.StudentName); Assert.Equal(1, delivered.SubmittedSheets); Assert.Equal("Submitted", Assert.Single(delivered.Sheets).Status); });
        }

        TeacherHomeworkSubmissionDto teacherSubmission;
        using (var list = await SendAsync(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/homework/{sheet.Id}/submissions", SystemRole.Teacher, teacher.Id))
        {
            Assert.True(list.IsSuccessStatusCode, await list.Content.ReadAsStringAsync());
            teacherSubmission = Assert.Single((await list.Content.ReadFromJsonAsync<TeacherHomeworkSubmissionDto[]>())!);
            Assert.Equal("Alumno tarea", teacherSubmission.StudentName);
        }
        using (var review = await SendAsync(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/homework/submissions/{submitted.Id}/review", SystemRole.Teacher, teacher.Id, JsonContent.Create(new ReviewHomeworkRequest(18m, "Buen análisis"))))
        {
            Assert.Equal(HttpStatusCode.OK, review.StatusCode);
            var reviewed = (await review.Content.ReadFromJsonAsync<TeacherHomeworkSubmissionDto>())!;
            Assert.Equal("Reviewed", reviewed.Status); Assert.Equal(18m, reviewed.Score); Assert.Equal("Buen análisis", reviewed.Feedback);
        }
        using (var mine = await SendAsync(HttpMethod.Get, "/api/v1/learning/mine", SystemRole.Player, student.Id))
        {
            var item = (await mine.Content.ReadFromJsonAsync<StudentEnrollmentDto[]>())!.Single(x => x.EnrollmentId == enrollment.Id).Content.Single().Categories.Single().Activities.Single().Sheets.Single();
            Assert.Equal("guia.txt", item.Attachment!.FileName);
            Assert.Equal("Reviewed", item.HomeworkSubmission!.Status);
            Assert.Equal(18m, item.HomeworkSubmission.Score);
            Assert.Equal("Buen análisis", item.HomeworkSubmission.Feedback);
        }
        using (var results = await SendAsync(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/homework/{activity.Id}/results", SystemRole.Teacher, teacher.Id))
        {
            var report = (await results.Content.ReadFromJsonAsync<TeacherHomeworkResultsDto>())!;
            var reviewed = report.Students.Single(x => x.EnrollmentId == enrollment.Id);
            Assert.Equal(18m, reviewed.Score); Assert.Equal(20m, reviewed.MaximumScore); Assert.Equal(1, reviewed.ReviewedSheets);
            var reviewedSheet = Assert.Single(reviewed.Sheets);
            Assert.Equal("Reviewed", reviewedSheet.Status); Assert.Equal(18m, reviewedSheet.Score); Assert.Equal("Buen análisis", reviewedSheet.Feedback);
            Assert.Equal("Pending", Assert.Single(report.Students.Single(x => x.EnrollmentId == pendingEnrollment.Id).Sheets).Status);
            Assert.NotNull(report.Summary);
            Assert.Equal(2, report.Summary!.RegisteredStudents);
            Assert.Equal(1, report.Summary.SubmittedStudents);
            Assert.Equal(1, report.Summary.CompletedStudents);
            Assert.Equal(18m, report.Summary.AverageScore);
            Assert.Equal(18m, report.Summary.HighestScore);
            Assert.Equal(18m, report.Summary.LowestScore);
        }
        ClassroomActivityRankingDto publishedRanking;
        using (var publish = await SendAsync(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/activities/{activity.Id}/results/publish", SystemRole.Teacher, teacher.Id))
        {
            Assert.True(publish.IsSuccessStatusCode, await publish.Content.ReadAsStringAsync());
            publishedRanking = (await publish.Content.ReadFromJsonAsync<ClassroomActivityRankingDto>())!;
            Assert.Equal(activity.Id, publishedRanking.CourseActivityId);
            Assert.Equal("homework", publishedRanking.ActivityType);
            Assert.Collection(publishedRanking.Results,
                first => { Assert.Equal(student.Id, first.StudentUserId); Assert.Equal(18m, first.Score); Assert.Equal(1, first.CompletedCount); Assert.Equal(1, first.Rank); },
                second => { Assert.Equal(pendingStudent.Id, second.StudentUserId); Assert.Equal(0m, second.Score); Assert.Equal(0, second.CompletedCount); Assert.Equal(2, second.Rank); });
        }
        using (var latest = await SendAsync(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/activity-rankings/latest", SystemRole.Player, student.Id))
        {
            Assert.True(latest.IsSuccessStatusCode, await latest.Content.ReadAsStringAsync());
            Assert.Equal(publishedRanking.PublicationId, Assert.Single((await latest.Content.ReadFromJsonAsync<ClassroomActivityRankingDto[]>())!).PublicationId);
        }
        using (var hiddenFromOutsider = await SendAsync(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/activity-rankings/latest", SystemRole.Player, outsider.Id))
            Assert.Equal(HttpStatusCode.NotFound, hiddenFromOutsider.StatusCode);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.CourseHomeworkSubmissions.Where(x => x.EnrollmentId == enrollment.Id && x.CourseSheetId == sheet.Id).ToArrayAsync());
        Assert.Contains(await verificationDb.UserNotifications.Where(x => x.RecipientUserId == student.Id).ToArrayAsync(), x => x.Type == "homework.reviewed");
    }

    [Fact]
    public async Task OfferingPublication_RequiresAuthentication()
    {
        var response = await _client.PutAsJsonAsync(new Uri($"/api/v1/admin/academies/{Guid.NewGuid()}/offerings/{Guid.NewGuid()}/publication", UriKind.Relative), new { isPublic = true });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PublicOfferingEnrollment_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/learning/academy-offerings/{Guid.NewGuid()}/enroll", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PublicAcademyOfferings_HideHistoricalUnmanagedAcademyMedia()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"public-media-owner-{Guid.NewGuid():N}@local.test", "Owner public media", now);
        var academy = Academy.Create($"PUBLIC-MEDIA-{Guid.NewGuid():N}", "Academia media pública", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PUBLIC-MEDIA-C-{Guid.NewGuid():N}", "Curso media público", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta media pública", null, now.AddDays(-1), now.AddDays(30), 0m, 1, 0, null);
        offering.SetPublication(true);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
            db.Entry(academy).Property(nameof(Academy.LogoPath)).CurrentValue = "https://untrusted.example/logo.png";
            db.Entry(academy).Property(nameof(Academy.BannerPath)).CurrentValue = $"/uploads/academies/{Guid.NewGuid():N}/banner.png";
            await db.SaveChangesAsync();
        }

        using var response = await _client.GetAsync(new Uri("/api/v1/public/academy-offerings", UriKind.Relative));

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var offerings = await response.Content.ReadFromJsonAsync<PublicAcademyOfferingDto[]>();
        var result = Assert.Single(offerings!, item => item.OfferingId == offering.Id);
        Assert.Null(result.AcademyLogoPath);
        Assert.Null(result.AcademyBannerPath);
    }

    [Fact]
    public async Task PublicAcademies_ListActiveAcademiesWithoutRequiringAnOffering()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"public-directory-owner-{Guid.NewGuid():N}@local.test", "Owner public directory", now);
        var academy = Academy.Create($"PUBLIC-DIRECTORY-{Guid.NewGuid():N}", "Academia directorio público", "Visible sin oferta", owner.Id, null, null, null, null, null, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner); db.Academies.Add(academy);
            await db.SaveChangesAsync();
        }

        using var response = await _client.GetAsync(new Uri("/api/v1/public/academies?search=directorio%20p%C3%BAblico", UriKind.Relative));

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var academies = await response.Content.ReadFromJsonAsync<PublicAcademyDto[]>();
        var result = Assert.Single(academies!, item => item.AcademyId == academy.Id);
        Assert.Equal(academy.Name, result.Name);
        Assert.Equal("Visible sin oferta", result.Description);
    }

    [Fact]
    public async Task PublicAcademyDirectory_PaginatesEqualNamesWithoutRepeatingAnAcademy()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"public-directory-tie-owner-{suffix}@local.test", "Owner public directory tie", now);
        var academyName = $"Academia empate {suffix}";
        var first = Academy.Create($"PUBLIC-DIRECTORY-TIE-A-{suffix}", academyName, "Primera", owner.Id, null, null, null, null, null, now);
        var second = Academy.Create($"PUBLIC-DIRECTORY-TIE-B-{suffix}", academyName, "Segunda", owner.Id, null, null, null, null, null, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner); db.Academies.AddRange(first, second);
            await db.SaveChangesAsync();
        }

        var search = Uri.EscapeDataString(academyName);
        using var firstResponse = await _client.GetAsync(new Uri($"/api/v1/public/academy-directory?search={search}&page=1&pageSize=1", UriKind.Relative));
        using var secondResponse = await _client.GetAsync(new Uri($"/api/v1/public/academy-directory?search={search}&page=2&pageSize=1", UriKind.Relative));

        firstResponse.EnsureSuccessStatusCode();
        secondResponse.EnsureSuccessStatusCode();
        var firstPage = await firstResponse.Content.ReadFromJsonAsync<PublicAcademyDirectoryPageDto>();
        var secondPage = await secondResponse.Content.ReadFromJsonAsync<PublicAcademyDirectoryPageDto>();
        Assert.NotNull(firstPage); Assert.NotNull(secondPage);
        Assert.Equal(2, firstPage!.TotalCount); Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal(2, secondPage!.TotalCount); Assert.Equal(2, secondPage.TotalPages);
        var returnedIds = firstPage.Items.Concat(secondPage.Items).Select(item => item.AcademyId).ToHashSet();
        Assert.Equal(2, returnedIds.Count);
        Assert.Contains(first.Id, returnedIds); Assert.Contains(second.Id, returnedIds);
    }

    [Fact]
    public async Task PublicAcademyDirectory_ExcludesAnAuthenticatedStudentsAcademyBeforePagination()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"public-member-owner-{suffix}@local.test", "Owner public member", now);
        var student = UserAccount.Create($"public-member-student-{suffix}@local.test", "Student public member", now);
        var memberAcademy = Academy.Create($"PUBLIC-MEMBER-A-{suffix}", $"Academia filtro {suffix} actual", "Academia del estudiante", owner.Id, null, null, null, null, null, now);
        var discoverableAcademy = Academy.Create($"PUBLIC-MEMBER-B-{suffix}", $"Academia filtro {suffix} nueva", "Academia por descubrir", owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(memberAcademy.Id, $"PUBLIC-MEMBER-C-{suffix}", "Curso actual", null, now);
        var offering = CourseOffering.Create(memberAcademy.Id, course.Id, owner.Id, "Grupo actual", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 12, null);
        offering.SetPublication(true);
        var enrollment = Enrollment.Create(memberAcademy.Id, offering.Id, student.Id, 0m, 2, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student);
            db.Academies.AddRange(memberAcademy, discoverableAcademy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
        }

        var search = Uri.EscapeDataString($"Academia filtro {suffix}");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/public/academy-directory?search={search}&page=1&pageSize=1");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        using var response = await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        var page = await response.Content.ReadFromJsonAsync<PublicAcademyDirectoryPageDto>();
        Assert.NotNull(page);
        Assert.Equal(1, page!.TotalCount);
        Assert.Equal(1, page.TotalPages);
        Assert.Equal(discoverableAcademy.Id, Assert.Single(page.Items).AcademyId);
        Assert.DoesNotContain(page.Items, item => item.AcademyId == memberAcademy.Id);
    }

    [Fact]
    public async Task PublicAcademyDirectory_ExcludesOwnedAcademies_ButDoesNotTreatTeachingAsStudentMembership()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var actor = UserAccount.Create($"public-role-actor-{suffix}@local.test", "Public role actor", now);
        var otherOwner = UserAccount.Create($"public-role-owner-{suffix}@local.test", "Public role owner", now);
        var ownedAcademy = Academy.Create($"PUBLIC-ROLE-A-{suffix}", $"Academia rol {suffix} propia", "Academia administrada", actor.Id, null, null, null, null, null, now);
        var taughtAcademy = Academy.Create($"PUBLIC-ROLE-B-{suffix}", $"Academia rol {suffix} docente", "Academia donde dicta", otherOwner.Id, null, null, null, null, null, now);
        var taughtCourse = AcademyCourse.Create(taughtAcademy.Id, $"PUBLIC-ROLE-C-{suffix}", "Curso docente", null, now);
        var taughtOffering = CourseOffering.Create(taughtAcademy.Id, taughtCourse.Id, actor.Id, "Grupo docente", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 12, null);
        taughtOffering.SetPublication(true);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(actor, otherOwner);
            db.Academies.AddRange(ownedAcademy, taughtAcademy);
            db.AcademyCourses.Add(taughtCourse);
            db.CourseOfferings.Add(taughtOffering);
            await db.SaveChangesAsync();
        }

        var search = Uri.EscapeDataString($"Academia rol {suffix}");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/public/academy-directory?search={search}&page=1&pageSize=12");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actor.Id));
        using var response = await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        var page = await response.Content.ReadFromJsonAsync<PublicAcademyDirectoryPageDto>();
        Assert.NotNull(page);
        Assert.Equal(1, page!.TotalCount);
        Assert.DoesNotContain(page.Items, item => item.AcademyId == ownedAcademy.Id);
        Assert.Contains(page.Items, item => item.AcademyId == taughtAcademy.Id);
    }

    [Fact]
    public async Task PublicAcademyDirectory_FiltersCoursesAndOpenSeatsAndReturnsAvailabilityCounts()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"public-filter-owner-{suffix}@local.test", "Owner public filters", now);
        var student = UserAccount.Create($"public-filter-student-{suffix}@local.test", "Student public filters", now);
        var availableAcademy = Academy.Create($"PUBLIC-FILTER-A-{suffix}", $"Academia táctica {suffix}", null, owner.Id, null, null, null, null, null, now);
        var fullAcademy = Academy.Create($"PUBLIC-FILTER-B-{suffix}", $"Academia táctica llena {suffix}", null, owner.Id, null, null, null, null, null, now);
        var availableCourse = AcademyCourse.Create(availableAcademy.Id, $"PUBLIC-FILTER-CA-{suffix}", "Táctica de ataque", null, now);
        var fullCourse = AcademyCourse.Create(fullAcademy.Id, $"PUBLIC-FILTER-CB-{suffix}", "Táctica defensiva", null, now);
        var availableOffering = CourseOffering.Create(availableAcademy.Id, availableCourse.Id, owner.Id, "Grupo disponible", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 3, null);
        var fullOffering = CourseOffering.Create(fullAcademy.Id, fullCourse.Id, owner.Id, "Grupo lleno", null, now.AddDays(-1), now.AddDays(7), 0m, 2, 1, null);
        availableOffering.SetPublication(true); fullOffering.SetPublication(true);
        var enrollment = Enrollment.Create(fullAcademy.Id, fullOffering.Id, student.Id, 0m, 2, now);
        using (var scope = _factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.Users.AddRange(owner, student); db.Academies.AddRange(availableAcademy, fullAcademy); db.AcademyCourses.AddRange(availableCourse, fullCourse); db.CourseOfferings.AddRange(availableOffering, fullOffering); db.Enrollments.Add(enrollment); await db.SaveChangesAsync(); }

        var response = await _client.GetAsync($"/api/v1/public/academy-directory?course=T%C3%A1ctica&onlyWithSeats=true&sort=offers&page=1&pageSize=12");
        response.EnsureSuccessStatusCode();
        var page = await response.Content.ReadFromJsonAsync<PublicAcademyDirectoryPageDto>();
        var result = Assert.Single(page!.Items, item => item.AcademyId == availableAcademy.Id);
        Assert.Equal(1, result.OpenOfferingCount); Assert.Equal(3, result.AvailableSeatCount);
        Assert.DoesNotContain(page.Items, item => item.AcademyId == fullAcademy.Id);
    }

    [Fact]
    public async Task PublicAcademyDetail_ReturnsActiveCoursesAndOpenGroups()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"public-detail-owner-{Guid.NewGuid():N}@local.test", "Owner public detail", now);
        var academy = Academy.Create($"PUBLIC-DETAIL-{Guid.NewGuid():N}", "Academia detalle pública", "Descripción de academia", owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PUBLIC-DETAIL-C-{Guid.NewGuid():N}", "Curso de detalle", "Descripción del curso", now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Grupo de detalle", null, now.AddDays(-1), now.AddDays(1), 0m, 1, 0, null);
        offering.SetPublication(true);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }

        using var response = await _client.GetAsync(new Uri($"/api/v1/public/academies/{academy.Id}", UriKind.Relative));

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var detail = await response.Content.ReadFromJsonAsync<PublicAcademyDetailDto>();
        Assert.NotNull(detail);
        Assert.Equal(academy.Id, detail!.Academy.AcademyId);
        var result = Assert.Single(detail.Courses);
        Assert.Equal(course.Name, result.Name);
        Assert.Contains(offering.Name, result.Groups);
        var publicOffering = Assert.Single(detail.Offerings!);
        Assert.Equal(offering.Id, publicOffering.OfferingId);
        Assert.Equal(course.Id, publicOffering.CourseId);
    }

    [Fact]
    public async Task PublicOfferingEnrollment_ServiceCreatesTheFirstFreeEnrollment()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"enrollment-owner-{Guid.NewGuid():N}@local.test", "Enrollment owner", now);
        var student = UserAccount.Create($"enrollment-student-{Guid.NewGuid():N}@local.test", "Enrollment student", now);
        var academy = Academy.Create($"ENR-{Guid.NewGuid():N}", "Academia matrícula", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"ENR-C-{Guid.NewGuid():N}", "Curso matrícula", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta matrícula", null, now.AddDays(1), now.AddDays(30), 0m, 3, 1, null);
        offering.SetPublication(true);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Users.AddRange(owner, student);
        db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
        await db.SaveChangesAsync();

        var service = scope.ServiceProvider.GetRequiredService<IStudentLearningService>();
        var enrollment = await service.EnrollInPublicOfferingAsync(offering.Id, student.Id, CancellationToken.None);

        Assert.Equal(student.Id, enrollment.StudentUserId);
        Assert.Equal("Active", enrollment.Status);
        Assert.Single(await db.Enrollments.Where(item => item.OfferingId == offering.Id).ToArrayAsync());
        Assert.Single(await db.AcademyMemberships.Where(item => item.AcademyId == academy.Id && item.UserId == student.Id && item.LeftAtUtc == null).ToArrayAsync());
        var notification = Assert.Single(await db.UserNotifications.Where(item => item.RecipientUserId == owner.Id && item.Type == "academy.enrollment_created").ToArrayAsync());
        Assert.Contains(student.DisplayName, notification.Body, StringComparison.Ordinal);
        Assert.Single(await db.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
    }

    [Fact]
    public async Task AcademyMembership_AllowsJoiningWithoutCourses_AndCanBeLeftAndRejoined()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"membership-owner-{Guid.NewGuid():N}@local.test", "Membership owner", now);
        var student = UserAccount.Create($"membership-student-{Guid.NewGuid():N}@local.test", "Membership student", now);
        var academy = Academy.Create($"MEM-{Guid.NewGuid():N}", "Academia sin cursos", "Comunidad abierta", owner.Id, null, null, null, null, null, now);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Users.AddRange(owner, student);
        db.Academies.Add(academy);
        await db.SaveChangesAsync();

        var service = scope.ServiceProvider.GetRequiredService<IStudentLearningService>();
        var owned = Assert.Single(await service.ListMyAcademyMembershipsAsync(owner.Id, CancellationToken.None));
        Assert.Equal(academy.Id, owned.AcademyId);
        Assert.Equal("Owner", owned.Relationship);
        Assert.Equal("Available", (await service.GetAcademyMembershipStateAsync(academy.Id, student.Id, CancellationToken.None)).State);
        var membership = await service.JoinAcademyAsync(academy.Id, student.Id, CancellationToken.None);
        Assert.Equal(academy.Id, membership.AcademyId);
        Assert.Equal("Active", (await service.GetAcademyMembershipStateAsync(academy.Id, student.Id, CancellationToken.None)).State);
        Assert.Single(await service.ListMyAcademyMembershipsAsync(student.Id, CancellationToken.None));

        await service.LeaveAcademyAsync(academy.Id, student.Id, CancellationToken.None);
        Assert.Equal("Available", (await service.GetAcademyMembershipStateAsync(academy.Id, student.Id, CancellationToken.None)).State);
        Assert.Empty(await service.ListMyAcademyMembershipsAsync(student.Id, CancellationToken.None));

        await service.JoinAcademyAsync(academy.Id, student.Id, CancellationToken.None);
        Assert.Single(await db.AcademyMemberships.Where(item => item.AcademyId == academy.Id && item.UserId == student.Id && item.LeftAtUtc == null).ToArrayAsync());
    }

    [Fact]
    public async Task PublicSubscriptionEnrollment_CreatesPendingProviderSubscription_RejectsManualPayment_AndCancelsOnlyTheLocalIntent()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"subscription-owner-{Guid.NewGuid():N}@local.test", "Subscription owner", now);
        var student = UserAccount.Create($"subscription-student-{Guid.NewGuid():N}@local.test", "Subscription student", now);
        var academy = Academy.Create($"SUB-{Guid.NewGuid():N}", "Academia suscripción", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SUB-C-{Guid.NewGuid():N}", "Curso suscripción", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta recurrente", null, now.AddDays(1), now.AddDays(30), 40m, 3, 10, null, OfferingPaymentMode.Subscription, 1, PaymentFrequencyUnit.Months);
        offering.SetPublication(true);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }

        using var enroll = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/enroll");
        enroll.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        var enrollmentResponse = await _client.SendAsync(enroll);
        Assert.True(enrollmentResponse.IsSuccessStatusCode, await enrollmentResponse.Content.ReadAsStringAsync());
        var enrollment = (await enrollmentResponse.Content.ReadFromJsonAsync<EnrollmentDto>())!;

        using var payment = new HttpRequestMessage(HttpMethod.Post, "/api/v1/learning/payments") { Content = JsonContent.Create(new SubmitEnrollmentPaymentRequest(enrollment.Id, "NO-DEBE-ACEPTARSE", null)) };
        payment.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(payment)).StatusCode);

        using var payments = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/payments");
        payments.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        var listed = await _client.SendAsync(payments);
        Assert.True(listed.IsSuccessStatusCode, await listed.Content.ReadAsStringAsync());
        var item = Assert.Single(await listed.Content.ReadFromJsonAsync<StudentPaymentDto[]>() ?? []);
        Assert.Equal("PendingProvider", item.SubscriptionStatus);
        Assert.Equal(1, item.SubscriptionFrequency);
        Assert.Equal("Months", item.SubscriptionFrequencyUnit);

        using var cancel = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/cancel-enrollment");
        cancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        Assert.Equal(HttpStatusCode.NoContent, (await _client.SendAsync(cancel)).StatusCode);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.EnrollmentSubscriptions.Where(item => item.EnrollmentId == enrollment.Id && item.Status == SubscriptionStatus.Cancelled).ToArrayAsync());
        Assert.Equal(EnrollmentStatus.Cancelled, (await verificationDb.Enrollments.SingleAsync(item => item.Id == enrollment.Id)).Status);
        Assert.Empty(await verificationDb.EnrollmentPayments.Where(item => item.EnrollmentId == enrollment.Id).ToArrayAsync());

        using var history = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/payments");
        history.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        var historyResponse = await _client.SendAsync(history);
        Assert.True(historyResponse.IsSuccessStatusCode, await historyResponse.Content.ReadAsStringAsync());
        var historyItem = Assert.Single((await historyResponse.Content.ReadFromJsonAsync<StudentPaymentDto[]>()) ?? []);
        Assert.Equal("Cancelled", historyItem.EnrollmentStatus);
        Assert.Equal("Cancelled", historyItem.SubscriptionStatus);
    }

    [Fact]
    public async Task EnrollmentCancellation_IsIdempotentAndNotifiesTheAcademyOwner()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"cancel-owner-{Guid.NewGuid():N}@local.test", "Responsable de matrícula", now);
        var student = UserAccount.Create($"cancel-student-{Guid.NewGuid():N}@local.test", "Alumno que se retira", now);
        var academy = Academy.Create($"CAN-{Guid.NewGuid():N}", "Academia para retiro", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"CAN-C-{Guid.NewGuid():N}", "Curso para retiro", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Grupo de retiro", null, now.AddDays(1), now.AddDays(30), 0m, 3, 1, null);
        offering.SetPublication(true);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }

        using var enrollmentRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/enroll");
        enrollmentRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        Assert.True((await _client.SendAsync(enrollmentRequest)).IsSuccessStatusCode);

        async Task<HttpResponseMessage> CancelAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/cancel-enrollment");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            return await _client.SendAsync(request);
        }

        using var first = await CancelAsync();
        using var replay = await CancelAsync();
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, replay.StatusCode);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(EnrollmentStatus.Cancelled, (await verificationDb.Enrollments.SingleAsync(item => item.OfferingId == offering.Id && item.StudentUserId == student.Id)).Status);
        var notification = Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == owner.Id && item.Type == "academy.enrollment_cancelled").ToArrayAsync());
        Assert.Contains(student.DisplayName, notification.Body, StringComparison.Ordinal);
        Assert.Single(await verificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
    }

    [Fact]
    public async Task SubscriptionReviewList_IsTenantIsolated_AndAvailableToPersistedAdministrator()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"subscription-review-owner-{Guid.NewGuid():N}@local.test", "Owner subscriptions", now);
        var foreignOwner = UserAccount.Create($"subscription-review-foreign-{Guid.NewGuid():N}@local.test", "Foreign subscriptions", now);
        var student = UserAccount.Create($"subscription-review-student-{Guid.NewGuid():N}@local.test", "Student subscriptions", now);
        var administrator = UserAccount.Create($"subscription-review-admin-{Guid.NewGuid():N}@local.test", "Admin subscriptions", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var academy = Academy.Create($"SUB-REVIEW-{Guid.NewGuid():N}", "Academia revisión suscripción", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SUB-REVIEW-C-{Guid.NewGuid():N}", "Curso revisión suscripción", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta revisión suscripción", null, now.AddDays(1), now.AddDays(30), 60m, 4, 10, null, OfferingPaymentMode.Subscription, 1, PaymentFrequencyUnit.Months);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        var subscription = EnrollmentSubscription.Create(enrollment.Id, academy.Id, student.Id, offering.Amount, 1, PaymentFrequencyUnit.Months, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, foreignOwner, student, administrator); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment); db.EnrollmentSubscriptions.Add(subscription);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> ListAsync(SystemRole role, Guid userId)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/payments/subscriptions");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(role, userId));
            return await _client.SendAsync(request);
        }

        using var foreignResponse = await ListAsync(SystemRole.AcademyOwner, foreignOwner.Id);
        Assert.Equal(HttpStatusCode.OK, foreignResponse.StatusCode);
        Assert.Empty(await foreignResponse.Content.ReadFromJsonAsync<AcademySubscriptionDto[]>() ?? []);

        using var ownerResponse = await ListAsync(SystemRole.AcademyOwner, owner.Id);
        Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
        var ownerSubscription = Assert.Single(await ownerResponse.Content.ReadFromJsonAsync<AcademySubscriptionDto[]>() ?? []);
        Assert.Equal(subscription.Id, ownerSubscription.Id);
        Assert.Equal("PendingProvider", ownerSubscription.Status);
        Assert.Equal("Months", ownerSubscription.FrequencyUnit);

        using var administratorResponse = await ListAsync(SystemRole.Administrator, administrator.Id);
        Assert.Equal(HttpStatusCode.OK, administratorResponse.StatusCode);
        Assert.Contains(await administratorResponse.Content.ReadFromJsonAsync<AcademySubscriptionDto[]>() ?? [], item => item.Id == subscription.Id);

        using var playerResponse = await ListAsync(SystemRole.Player, student.Id);
        Assert.Equal(HttpStatusCode.Forbidden, playerResponse.StatusCode);

        using var emptyCancel = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/payments/subscriptions/{subscription.Id}/cancel") { Content = JsonContent.Create(new CancelEnrollmentSubscriptionRequest("no")) };
        emptyCancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(emptyCancel)).StatusCode);

        using var cancel = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/payments/subscriptions/{subscription.Id}/cancel") { Content = JsonContent.Create(new CancelEnrollmentSubscriptionRequest("La oferta se canceló antes de registrar proveedor.")) };
        cancel.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
        var cancellation = await _client.SendAsync(cancel);
        Assert.True(cancellation.IsSuccessStatusCode, await cancellation.Content.ReadAsStringAsync());
        var cancelled = (await cancellation.Content.ReadFromJsonAsync<AcademySubscriptionDto>())!;
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal(owner.DisplayName, cancelled.CancelledByName);
        Assert.False(cancelled.CanCancelLocally);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var durableSubscription = await verificationDb.EnrollmentSubscriptions.SingleAsync(item => item.Id == subscription.Id);
        Assert.Equal(owner.Id, durableSubscription.CancelledByUserId);
        Assert.Equal("La oferta se canceló antes de registrar proveedor.", durableSubscription.CancellationNote);
        Assert.Equal(EnrollmentStatus.Cancelled, (await verificationDb.Enrollments.SingleAsync(item => item.Id == enrollment.Id)).Status);
        var notification = await verificationDb.UserNotifications.SingleAsync(item => item.RecipientUserId == student.Id && item.Type == "subscription.cancelled_by_academy");
        Assert.Single(await verificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
    }

    [Fact]
    public async Task PublicOfferingEnrollment_ExplainsAndBlocksAcademyOwnerEnrollment()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"owner-enrollment-block-{Guid.NewGuid():N}@local.test", "Owner blocked", now);
        var academy = Academy.Create($"OWNER-BLOCK-{Guid.NewGuid():N}", "Academia propia", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"OWNER-BLOCK-C-{Guid.NewGuid():N}", "Curso propio", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Grupo propio", null, now.AddDays(1), now.AddDays(30), 0m, 3, 5, null);
        offering.SetPublication(true);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(owner); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }

        async Task<HttpResponseMessage> SendAsOwnerAsync(HttpMethod method, string path)
        {
            var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
            return await _client.SendAsync(request);
        }

        using var stateResponse = await SendAsOwnerAsync(HttpMethod.Get, $"/api/v1/learning/academy-offerings/{offering.Id}/enrollment-state");
        Assert.True(stateResponse.IsSuccessStatusCode, await stateResponse.Content.ReadAsStringAsync());
        Assert.Equal("Owner", (await stateResponse.Content.ReadFromJsonAsync<PublicAcademyOfferingEnrollmentStateDto>())!.State);

        using var enrollmentResponse = await SendAsOwnerAsync(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/enroll");
        Assert.Equal(HttpStatusCode.BadRequest, enrollmentResponse.StatusCode);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Empty(await verificationDb.Enrollments.Where(item => item.OfferingId == offering.Id && item.StudentUserId == owner.Id).ToArrayAsync());
    }

    [Fact]
    public async Task PublicOfferingEnrollment_RejectsASecondStudentWhenCapacityIsReached()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"capacity-owner-{Guid.NewGuid():N}@local.test", "Capacity owner", now);
        var firstStudent = UserAccount.Create($"capacity-first-{Guid.NewGuid():N}@local.test", "First student", now);
        var secondStudent = UserAccount.Create($"capacity-second-{Guid.NewGuid():N}@local.test", "Second student", now);
        var academy = Academy.Create($"CAP-{Guid.NewGuid():N}", "Academia con cupo", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"CAP-C-{Guid.NewGuid():N}", "Curso con cupo", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta con cupo", null, now.AddDays(1), now.AddDays(30), 0m, 3, 1, null);
        offering.SetPublication(true);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, firstStudent, secondStudent); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }
        async Task<HttpResponseMessage> EnrollAsync(Guid userId)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/enroll");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, userId));
            return await _client.SendAsync(request);
        }
        using var first = await EnrollAsync(firstStudent.Id);
        Assert.True(first.IsSuccessStatusCode, await first.Content.ReadAsStringAsync());
        using var second = await EnrollAsync(secondStudent.Id);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var enrollments = await verificationDb.Enrollments.Where(item => item.OfferingId == offering.Id).ToArrayAsync();
        Assert.Single(enrollments); Assert.Equal(firstStudent.Id, enrollments[0].StudentUserId);
    }

    [Fact]
    public async Task PublicOfferingEnrollment_IsIdempotentForTheSameStudent()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"idem-owner-{Guid.NewGuid():N}@local.test", "Idempotent owner", now);
        var student = UserAccount.Create($"idem-student-{Guid.NewGuid():N}@local.test", "Idempotent student", now);
        var academy = Academy.Create($"IDEM-{Guid.NewGuid():N}", "Academia idempotente", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"IDEM-C-{Guid.NewGuid():N}", "Curso idempotente", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta idempotente", null, now.AddDays(1), now.AddDays(30), 0m, 3, 1, null);
        offering.SetPublication(true);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
            await db.SaveChangesAsync();
        }
        async Task<EnrollmentDto> EnrollAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/enroll");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<EnrollmentDto>())!;
        }
        var first = await EnrollAsync(); var replay = await EnrollAsync();
        Assert.Equal(first.Id, replay.Id);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.Enrollments.Where(item => item.OfferingId == offering.Id && item.StudentUserId == student.Id).ToArrayAsync());
        Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == owner.Id && item.Type == "academy.enrollment_created").ToArrayAsync());
    }

    [Fact]
    public async Task StudentPaymentSubmission_IsIdempotentAndPreservesTheFirstReference()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"payment-idempotency-owner-{Guid.NewGuid():N}@local.test", "Payment idempotency owner", now);
        var student = UserAccount.Create($"payment-idempotency-student-{Guid.NewGuid():N}@local.test", "Payment idempotency student", now);
        var academy = Academy.Create($"PAY-IDEM-{Guid.NewGuid():N}", "Academia pago idempotente", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PAY-IDEM-C-{Guid.NewGuid():N}", "Curso pago idempotente", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta pago idempotente", null, now.AddDays(1), now.AddDays(30), 75m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
        }

        async Task<StudentPaymentDto> SubmitAsync(string reference)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/learning/payments") { Content = JsonContent.Create(new SubmitEnrollmentPaymentRequest(enrollment.Id, reference, null)) };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
            var response = await _client.SendAsync(request);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<StudentPaymentDto>())!;
        }

        var first = await SubmitAsync("PAGO-IDEM-ORIGINAL");
        var replay = await SubmitAsync("PAGO-IDEM-IGNORADO");

        Assert.Equal(first.PaymentId, replay.PaymentId);
        Assert.Equal("PAGO-IDEM-ORIGINAL", replay.Reference);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var payments = await verificationDb.EnrollmentPayments.Where(item => item.EnrollmentId == enrollment.Id).ToArrayAsync();
        var payment = Assert.Single(payments);
        Assert.Equal(PaymentStatus.Submitted, payment.Status); Assert.Equal("PAGO-IDEM-ORIGINAL", payment.Reference);
        var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == "/api/v1/learning/payments" && item.ActorUserId == student.Id).ToArrayAsync();
        Assert.Equal(2, audits.Count(item => item.Method == "POST" && item.StatusCode == StatusCodes.Status200OK));
    }

    [Fact]
    public async Task StudentCannotSubmitPaymentForAnotherStudentsEnrollment()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"payment-owner-{Guid.NewGuid():N}@local.test", "Payment owner", now);
        var enrolledStudent = UserAccount.Create($"payment-enrolled-{Guid.NewGuid():N}@local.test", "Enrolled student", now);
        var outsider = UserAccount.Create($"payment-outsider-{Guid.NewGuid():N}@local.test", "Payment outsider", now);
        var academy = Academy.Create($"PAY-PRIVATE-{Guid.NewGuid():N}", "Academia pago privado", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PAY-PRIVATE-C-{Guid.NewGuid():N}", "Curso pago privado", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta pago privada", null, now.AddDays(1), now.AddDays(30), 40m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, enrolledStudent.Id, offering.Amount, offering.SessionCount, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, enrolledStudent, outsider); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/learning/payments") { Content = JsonContent.Create(new SubmitEnrollmentPaymentRequest(enrollment.Id, "PAGO-AJENO", null)) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, outsider.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(request)).StatusCode);

        using var verificationScope = _factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Empty(await verificationDb.EnrollmentPayments.Where(item => item.EnrollmentId == enrollment.Id).ToArrayAsync());
        var audits = await verificationDb.AuditEvents.AsNoTracking().Where(item => item.Route == "/api/v1/learning/payments" && item.ActorUserId == outsider.Id).ToArrayAsync();
        Assert.Contains(audits, item => item.Method == "POST" && item.StatusCode == StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task StudentPaymentSubmission_RejectsAnInsecureProofLinkWithoutCreatingAPayment()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"payment-proof-owner-{Guid.NewGuid():N}@local.test", "Payment proof owner", now);
        var student = UserAccount.Create($"payment-proof-student-{Guid.NewGuid():N}@local.test", "Payment proof student", now);
        var academy = Academy.Create($"PAY-PROOF-{Guid.NewGuid():N}", "Academia comprobante", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PAY-PROOF-C-{Guid.NewGuid():N}", "Curso comprobante", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta comprobante", null, now.AddDays(1), now.AddDays(30), 55m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/learning/payments") { Content = JsonContent.Create(new SubmitEnrollmentPaymentRequest(enrollment.Id, "REF-HTTP-REJECT", "http://proof.example.test/receipt")) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(Chess.Domain.Identity.SystemRole.Player, student.Id));
        var rejected = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Contains("payment.invalid_proof_url", await rejected.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        using var verificationScope = _factory.Services.CreateScope();
        Assert.Empty(await verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>().EnrollmentPayments.Where(item => item.EnrollmentId == enrollment.Id).ToArrayAsync());
    }

    [Fact]
    public async Task AcademyOwner_CannotDownloadAnotherAcademysManagedPaymentProof()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"proof-scope-owner-{Guid.NewGuid():N}@local.test", "Propietario del comprobante", now);
        var foreignOwner = UserAccount.Create($"proof-scope-foreign-{Guid.NewGuid():N}@local.test", "Propietario ajeno", now);
        var student = UserAccount.Create($"proof-scope-student-{Guid.NewGuid():N}@local.test", "Alumno del comprobante", now);
        var academy = Academy.Create($"PROOF-SCOPE-{Guid.NewGuid():N}", "Academia de comprobante", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PROOF-SCOPE-C-{Guid.NewGuid():N}", "Curso de comprobante", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta de comprobante", null, now.AddDays(1), now.AddDays(30), 35m, 2, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        var payment = EnrollmentPayment.Submit(enrollment.Id, academy.Id, student.Id, enrollment.Amount, "PROOF-SCOPE-001", null, now, $"{student.Id:N}/{enrollment.Id:N}/{Guid.NewGuid():N}.pdf");
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, foreignOwner, student);
            db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment); db.EnrollmentPayments.Add(payment);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/payments/{payment.Id}/proof");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, foreignOwner.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task StudentPaymentProofUpload_IsPrivateAndCanBeAttachedToTheStudentsPendingPayment()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"managed-proof-owner-{Guid.NewGuid():N}@local.test", "Responsable de comprobante", now);
        var student = UserAccount.Create($"managed-proof-student-{Guid.NewGuid():N}@local.test", "Alumno con comprobante", now);
        var academy = Academy.Create($"MAN-PROOF-{Guid.NewGuid():N}", "Academia comprobante privado", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"MAN-PROOF-C-{Guid.NewGuid():N}", "Curso comprobante privado", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta comprobante privado", null, now.AddDays(1), now.AddDays(30), 55m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
        }

        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent("%PDF-1.7\nlocal proof"u8.ToArray());
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "comprobante.pdf");
        using var upload = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/payments/{enrollment.Id}/proof") { Content = form };
        upload.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        var uploaded = await _client.SendAsync(upload);
        Assert.True(uploaded.IsSuccessStatusCode, await uploaded.Content.ReadAsStringAsync());
        var proof = (await uploaded.Content.ReadFromJsonAsync<ManagedPaymentProofDto>())!;
        Assert.StartsWith($"{student.Id:N}/{enrollment.Id:N}/", proof.Key, StringComparison.Ordinal);

        using var payment = new HttpRequestMessage(HttpMethod.Post, "/api/v1/learning/payments") { Content = JsonContent.Create(new SubmitEnrollmentPaymentRequest(enrollment.Id, "MANAGED-PROOF-REF", null, proof.Key)) };
        payment.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        var submitted = await _client.SendAsync(payment);
        Assert.True(submitted.IsSuccessStatusCode, await submitted.Content.ReadAsStringAsync());
        Assert.True((await submitted.Content.ReadFromJsonAsync<StudentPaymentDto>())!.HasManagedProof);

        using var verificationScope = _factory.Services.CreateScope();
        Assert.Equal(proof.Key, (await verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>().EnrollmentPayments.SingleAsync(item => item.EnrollmentId == enrollment.Id)).ManagedProofKey);
    }

    [Fact]
    public async Task PaymentProofProjections_SuppressAnUnsafeHistoricLinkForStudentAndReviewer()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"payment-projection-owner-{Guid.NewGuid():N}@local.test", "Propietaria comprobante", now);
        var student = UserAccount.Create($"payment-projection-student-{Guid.NewGuid():N}@local.test", "Alumno comprobante", now);
        var academy = Academy.Create($"PAY-PROJECTION-{Guid.NewGuid():N}", "Academia comprobante histórico", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"PAY-PROJECTION-C-{Guid.NewGuid():N}", "Curso comprobante histórico", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta comprobante histórico", null, now.AddDays(1), now.AddDays(30), 55m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        var payment = EnrollmentPayment.Submit(enrollment.Id, academy.Id, student.Id, enrollment.Amount, "REF-HISTORICA", "https://proof.example.test/receipt", now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment); db.EnrollmentPayments.Add(payment);
            await db.SaveChangesAsync();
            db.Entry(payment).Property(item => item.ProofUrl).CurrentValue = "http://historical-proof.example.test/receipt";
            await db.SaveChangesAsync();
        }

        using var studentRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/payments");
        studentRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        var studentResponse = await _client.SendAsync(studentRequest);
        Assert.Equal(HttpStatusCode.OK, studentResponse.StatusCode);
        Assert.Null(Assert.Single((await studentResponse.Content.ReadFromJsonAsync<StudentPaymentDto[]>()) ?? [], item => item.PaymentId == payment.Id).ProofUrl);

        using var reviewerRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/payments");
        reviewerRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
        var reviewerResponse = await _client.SendAsync(reviewerRequest);
        Assert.Equal(HttpStatusCode.OK, reviewerResponse.StatusCode);
        Assert.Null(Assert.Single((await reviewerResponse.Content.ReadFromJsonAsync<AcademyPaymentDto[]>()) ?? [], item => item.Id == payment.Id).ProofUrl);
    }

    [Fact]
    public async Task EnrollmentCancellation_RejectsAnEnrollmentWithSubmittedManualPayment()
    {
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"cancel-payment-owner-{Guid.NewGuid():N}@local.test", "Propietario de pago", now);
        var student = UserAccount.Create($"cancel-payment-student-{Guid.NewGuid():N}@local.test", "Alumno de pago", now);
        var academy = Academy.Create($"CAN-PAY-{Guid.NewGuid():N}", "Academia pago pendiente", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"CAN-PAY-C-{Guid.NewGuid():N}", "Curso pago pendiente", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta pago pendiente", null, now.AddDays(1), now.AddDays(30), 50m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, offering.Amount, offering.SessionCount, now);
        var payment = EnrollmentPayment.Submit(enrollment.Id, academy.Id, student.Id, enrollment.Amount, "CANCEL-PAYMENT-REF", null, now);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment); db.EnrollmentPayments.Add(payment);
            await db.SaveChangesAsync();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offering.Id}/cancel-enrollment");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("learning.enrollment_cannot_cancel", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(EnrollmentStatus.Pending, (await verificationDb.Enrollments.SingleAsync(item => item.Id == enrollment.Id)).Status);
        Assert.Equal(PaymentStatus.Submitted, (await verificationDb.EnrollmentPayments.SingleAsync(item => item.Id == payment.Id)).Status);
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == student.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == $"/api/v1/learning/academy-offerings/{offering.Id}/cancel-enrollment" && item.StatusCode == StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task EnrollmentCancellation_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/learning/academy-offerings/{Guid.NewGuid()}/cancel-enrollment", UriKind.Relative), null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task EnrollmentCancellation_HidesAnOfferingWithoutThePlayersEnrollment()
    {
        var student = UserAccount.Create($"cancel-missing-{Guid.NewGuid():N}@local.test", "Alumno sin matrícula", DateTimeOffset.UtcNow);
        using (var setup = _factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(student);
            await db.SaveChangesAsync();
        }

        var offeringId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/academy-offerings/{offeringId}/cancel-enrollment");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var verification = _factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == student.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == $"/api/v1/learning/academy-offerings/{offeringId}/cancel-enrollment" && item.StatusCode == StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task StudentPayments_RequireAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/learning/payments", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AcademyPaymentReview_RequiresAuthentication()
    {
        var response = await _client.PutAsJsonAsync(new Uri($"/api/v1/admin/payments/{Guid.NewGuid()}/review", UriKind.Relative), new { approve = true });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AcademySubscriptionList_RequiresAuthentication()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/admin/payments/subscriptions", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ClassroomCancellation_RequiresAuthentication()
    {
        var response = await _client.PostAsync(new Uri($"/api/v1/admin/academies/{Guid.NewGuid()}/offerings/{Guid.NewGuid()}/classroom-sessions/{Guid.NewGuid()}/cancel", UriKind.Relative), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

internal sealed class StartupRetentionService(TaskCompletionSource<int> completed) : IClassroomRecordingRetentionService
{
    public Task<int> PurgeExpiredAsync(CancellationToken ct)
    {
        completed.TrySetResult(1);
        return Task.FromResult(1);
    }
}

internal sealed class RecordingChessRulesEngine : IChessRulesEngine
{
    public bool WasAskedToAnalyze { get; private set; }

    public bool IsValidFen(string fen) => true;

    public bool IsValidPgn(string pgn, string? initialFen = null) => true;

    public ChessPgnLoadResult LoadPgn(string pgn, string? initialFen = null) =>
        throw new NotSupportedException("This test double is only used by the analysis boundary.");

    public ChessMoveResult ApplyMove(string fen, string fromSquare, string toSquare, string? promotion, string variant = "standard") =>
        throw new NotSupportedException("This test double is only used by the analysis boundary.");

    public ChessPositionAnalysisResult AnalyzePosition(string fen, int maximumLines, CancellationToken cancellationToken = default)
    {
        WasAskedToAnalyze = true;
        return new ChessPositionAnalysisResult("test", 1, 0, []);
    }
}

internal sealed class CancellationAwareChessRulesEngine : IChessRulesEngine
{
    public bool WasAskedToAnalyze { get; private set; }
    public bool ObservedCancellation { get; private set; }

    public bool IsValidFen(string fen) => true;

    public bool IsValidPgn(string pgn, string? initialFen = null) => true;

    public ChessPgnLoadResult LoadPgn(string pgn, string? initialFen = null) =>
        throw new NotSupportedException("This test double is only used by the analysis boundary.");

    public ChessMoveResult ApplyMove(string fen, string fromSquare, string toSquare, string? promotion, string variant = "standard") =>
        throw new NotSupportedException("This test double is only used by the analysis boundary.");

    public ChessPositionAnalysisResult AnalyzePosition(string fen, int maximumLines, CancellationToken cancellationToken = default)
    {
        WasAskedToAnalyze = true;
        cancellationToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(1));
        ObservedCancellation = cancellationToken.IsCancellationRequested;
        cancellationToken.ThrowIfCancellationRequested();
        return new ChessPositionAnalysisResult("test", 1, 0, []);
    }
}

public sealed class PublicApiFactory : WebApplicationFactory<Program>
{
    private readonly bool _recordClassroomRealtime;
    private readonly bool _recordNotificationRealtime;
    private readonly bool _recordTrainingRealtime;
    private readonly string _databaseName = $"ChessApiIntegrationTests-{Guid.NewGuid():N}";

    public PublicApiFactory() : this(recordClassroomRealtime: true, recordNotificationRealtime: true, recordTrainingRealtime: true)
    {
    }

    internal PublicApiFactory(bool recordClassroomRealtime, bool recordNotificationRealtime = true, bool recordTrainingRealtime = true)
    {
        _recordClassroomRealtime = recordClassroomRealtime;
        _recordNotificationRealtime = recordNotificationRealtime;
        _recordTrainingRealtime = recordTrainingRealtime;
        Environment.SetEnvironmentVariable("ConnectionStrings__ChessDatabase", "Server=(local);Database=unused;Integrated Security=True;TrustServerCertificate=True");
        Environment.SetEnvironmentVariable("Jwt__SigningKey", "integration-test-signing-key-with-at-least-32-bytes");
    }

    public new HttpClient CreateClient() => base.CreateDefaultClient(new IntegrationRateLimitPartitionHandler());

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Database.EnsureCreated();
        if (!db.GameModes.Any())
        {
            var now = new DateTimeOffset(2026, 11, 11, 0, 0, 0, TimeSpan.Zero);
            var bullet = GameModeCatalog.Create("bullet", "Bullet", "Partidas ultrarrápidas.", PublicationStatus.Active, now);
            var blitz = GameModeCatalog.Create("blitz", "Blitz", "Partidas rápidas.", PublicationStatus.Active, now);
            var rapid = GameModeCatalog.Create("rapid", "Rapid", "Partidas de ritmo rápido.", PublicationStatus.Active, now);
            db.GameModes.AddRange(bullet, blitz, rapid);
            foreach (var (modeId, minutes, increment) in new[] { (bullet.Id, 1, 0), (bullet.Id, 1, 1), (blitz.Id, 3, 0), (blitz.Id, 3, 2), (blitz.Id, 5, 0), (blitz.Id, 5, 3), (blitz.Id, 5, 5), (rapid.Id, 7, 4), (rapid.Id, 10, 0), (rapid.Id, 15, 5), (rapid.Id, 15, 10), (rapid.Id, 30, 0) })
                db.GameTimeControls.Add(GameTimeControlCatalog.Create(modeId, minutes, increment, PublicationStatus.Active, now));
            foreach (var code in new[] { "standard", "kingofthehill", "chess960", "threecheck", "handicap", "blind", "ghost" })
                db.GameVariantCatalogs.Add(GameVariantCatalog.Create(code, code, "Variante activa para contratos de integración.", PublicationStatus.Active, now));
            db.SaveChanges();
        }
        return host;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ChessDatabase"] = "Server=(local);Database=unused;Integrated Security=True;TrustServerCertificate=True",
                ["Jwt:SigningKey"] = "integration-test-signing-key-with-at-least-32-bytes"
            }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<DbContextOptions<ChessDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<IDbContextOptionsConfiguration<ChessDbContext>>();
            services.AddDbContext<ChessDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.RemoveAll<IIdentityStore>();
            services.AddScoped<IIdentityStore, TestingIdentityStore>();
            services.RemoveAll<ITransactionalEmailSender>();
            services.AddSingleton<RecordingTransactionalEmailSender>();
            services.AddSingleton<ITransactionalEmailSender>(provider => provider.GetRequiredService<RecordingTransactionalEmailSender>());
            if (_recordClassroomRealtime)
            {
                services.RemoveAll<IClassroomRealtimePublisher>();
                services.AddSingleton<RecordingClassroomRealtimePublisher>();
                services.AddSingleton<IClassroomRealtimePublisher>(provider => provider.GetRequiredService<RecordingClassroomRealtimePublisher>());
            }
            if (_recordNotificationRealtime)
            {
                services.RemoveAll<IRealtimeNotificationPublisher>();
                services.AddSingleton<RecordingNotificationPublisher>();
                services.AddSingleton<IRealtimeNotificationPublisher>(provider => provider.GetRequiredService<RecordingNotificationPublisher>());
            }
            if (_recordTrainingRealtime)
            {
                services.RemoveAll<ITrainingRealtimePublisher>();
                services.AddSingleton<RecordingTrainingRealtimePublisher>();
                services.AddSingleton<ITrainingRealtimePublisher>(provider => provider.GetRequiredService<RecordingTrainingRealtimePublisher>());
            }
        });
    }
}

public sealed class RecordingTransactionalEmailSender : ITransactionalEmailSender
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<(string RecipientEmail, string RawResetToken)> _passwordResets = new();
    public IReadOnlyCollection<(string RecipientEmail, string RawResetToken)> PasswordResets => _passwordResets.ToArray();

    public Task SendPasswordResetAsync(string recipientEmail, string rawResetToken, CancellationToken cancellationToken)
    {
        _passwordResets.Enqueue((recipientEmail, rawResetToken));
        return Task.CompletedTask;
    }
    public Task SendEmailVerificationAsync(string recipientEmail, string rawVerificationToken, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task SendTestAsync(string recipientEmail, CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class IntegrationRateLimitPartitionHandler : DelegatingHandler
{
    private readonly string _partition = Guid.NewGuid().ToString("N");

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.TryAddWithoutValidation("X-Integration-Test-Rate-Limit-Partition", _partition);
        return base.SendAsync(request, cancellationToken);
    }
}

public sealed class RecordingClassroomRealtimePublisher : IClassroomRealtimePublisher
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<ClassroomMessageDto> _messages = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<ClassroomBoardDto> _boards = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<ClassroomBoardAnnotationsDto> _annotations = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<ClassroomBoardSynchronizationDto> _synchronizations = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<ClassroomRecordingDto> _recordings = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<CourseActivityVisibilityChangedDto> _contentVisibilityChanges = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<ClassroomSessionStatusChangedDto> _statusChanges = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<ClassroomAssignmentCreatedDto> _assignmentChanges = new();
    public System.Collections.Concurrent.ConcurrentQueue<ClassroomMessageDto> Messages => _messages;
    public System.Collections.Concurrent.ConcurrentQueue<ClassroomBoardDto> Boards => _boards;
    public System.Collections.Concurrent.ConcurrentQueue<ClassroomBoardAnnotationsDto> Annotations => _annotations;
    public System.Collections.Concurrent.ConcurrentQueue<ClassroomBoardSynchronizationDto> Synchronizations => _synchronizations;
    public System.Collections.Concurrent.ConcurrentQueue<ClassroomRecordingDto> Recordings => _recordings;
    public System.Collections.Concurrent.ConcurrentQueue<CourseActivityVisibilityChangedDto> ContentVisibilityChanges => _contentVisibilityChanges;
    public System.Collections.Concurrent.ConcurrentQueue<ClassroomSessionStatusChangedDto> StatusChanges => _statusChanges;
    public System.Collections.Concurrent.ConcurrentQueue<ClassroomAssignmentCreatedDto> AssignmentChanges => _assignmentChanges;
    public Task PublishMessageAsync(ClassroomMessageDto message, CancellationToken cancellationToken)
    {
        _messages.Enqueue(message);
        return Task.CompletedTask;
    }
    public Task PublishBoardUpdatedAsync(ClassroomBoardDto board, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken)
    {
        _boards.Enqueue(board);
        return Task.CompletedTask;
    }
    public Task PublishBoardAnnotationsUpdatedAsync(ClassroomBoardAnnotationsDto annotations, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken)
    {
        _annotations.Enqueue(annotations);
        return Task.CompletedTask;
    }
    public Task PublishBoardSynchronizedAsync(ClassroomBoardSynchronizationDto synchronization, CancellationToken cancellationToken)
    {
        _synchronizations.Enqueue(synchronization);
        return Task.CompletedTask;
    }
    public Task PublishRecordingUpdatedAsync(ClassroomRecordingDto recording, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken)
    {
        _recordings.Enqueue(recording);
        return Task.CompletedTask;
    }
    public Task PublishCourseActivityVisibilityUpdatedAsync(CourseActivityVisibilityChangedDto change, CancellationToken cancellationToken)
    {
        _contentVisibilityChanges.Enqueue(change);
        return Task.CompletedTask;
    }
    public Task PublishSessionStatusUpdatedAsync(ClassroomSessionStatusChangedDto change, CancellationToken cancellationToken)
    {
        _statusChanges.Enqueue(change);
        return Task.CompletedTask;
    }
    public Task PublishAssignmentCreatedAsync(ClassroomAssignmentCreatedDto assignment, CancellationToken cancellationToken)
    {
        _assignmentChanges.Enqueue(assignment);
        return Task.CompletedTask;
    }
    public void Reset()
    {
        while (_messages.TryDequeue(out _)) { }
        while (_boards.TryDequeue(out _)) { }
        while (_annotations.TryDequeue(out _)) { }
        while (_synchronizations.TryDequeue(out _)) { }
        while (_recordings.TryDequeue(out _)) { }
        while (_contentVisibilityChanges.TryDequeue(out _)) { }
        while (_statusChanges.TryDequeue(out _)) { }
        while (_assignmentChanges.TryDequeue(out _)) { }
    }
}

public sealed class RecordingTrainingRealtimePublisher : ITrainingRealtimePublisher
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<BattleRushDto> _battles = new();
    public System.Collections.Concurrent.ConcurrentQueue<BattleRushDto> Battles => _battles;
    public Task PublishBattleUpdatedAsync(BattleRushDto battle, CancellationToken cancellationToken) { _battles.Enqueue(battle); return Task.CompletedTask; }
}

public sealed class RecordingNotificationPublisher : IRealtimeNotificationPublisher
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<(Guid RecipientUserId, UserNotificationDto Notification)> _messages = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, byte> _failNotificationIds = new();
    private int _failNextPublish;
    public System.Collections.Concurrent.ConcurrentQueue<(Guid RecipientUserId, UserNotificationDto Notification)> Messages => _messages;
    public Task PublishCreatedAsync(Guid recipientUserId, UserNotificationDto notification, CancellationToken ct)
    {
        if (_failNotificationIds.TryRemove(notification.Id, out _)) throw new InvalidOperationException("Planned delivery failure.");
        if (Interlocked.Exchange(ref _failNextPublish, 0) == 1) throw new InvalidOperationException("Planned delivery failure.");
        _messages.Enqueue((recipientUserId, notification));
        return Task.CompletedTask;
    }
    public void FailNextPublish(Guid? notificationId = null)
    {
        if (notificationId is Guid id) _failNotificationIds.TryAdd(id, 0);
        else Interlocked.Exchange(ref _failNextPublish, 1);
    }
    public void Reset()
    {
        while (_messages.TryDequeue(out _)) { }
        _failNotificationIds.Clear();
        Interlocked.Exchange(ref _failNextPublish, 0);
    }
}
