using System.Reflection;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Chess.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/version")]
public sealed class VersionController(
    IConfiguration configuration,
    IHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public ActionResult<ApplicationVersionResponse> Get()
    {
        var assembly = Assembly.GetEntryAssembly() ?? typeof(VersionController).Assembly;
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        var commit = configuration["Build:Commit"];
        if (string.IsNullOrWhiteSpace(commit) && informationalVersion?.Split('+') is [_, var sourceRevision])
            commit = sourceRevision;

        var latestModelMigration = typeof(ChessDbContext).Assembly.GetTypes()
            .Select(type => type.GetCustomAttribute<MigrationAttribute>()?.Id)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .OrderBy(id => id, StringComparer.Ordinal)
            .LastOrDefault() ?? "none";

        return Ok(new ApplicationVersionResponse(
            configuration["Build:Version"] ?? assembly.GetName().Version?.ToString() ?? "unknown",
            commit ?? "local",
            configuration["Build:BuiltAtUtc"],
            environment.EnvironmentName,
            latestModelMigration));
    }
}

public sealed record ApplicationVersionResponse(
    string Version,
    string Commit,
    string? BuiltAtUtc,
    string Environment,
    string LatestModelMigration);
