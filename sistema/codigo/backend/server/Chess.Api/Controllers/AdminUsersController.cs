using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

/// <summary>
/// Read-only user directory. It intentionally has a narrower policy than the
/// endpoints that alter roles or account state.
/// </summary>
[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.UserDirectoryRead)]
[Route("api/v1/admin/users")]
public sealed class AdminUsersController(IAdminQueryService queryService) : ControllerBase
{
    private static readonly byte[] Utf8Bom = System.Text.Encoding.UTF8.GetPreamble();
    private static readonly string[] CsvHeader = ["Nombre,Correo,Estado,Roles,Registro UTC"];

    [HttpGet]
    public Task<AdminUserPageDto> Users([FromQuery] string? search, [FromQuery] string? role, [FromQuery] bool? active, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, [FromQuery] string? sort = null, CancellationToken cancellationToken = default) =>
        queryService.GetUsersAsync(search, role, active, page, pageSize, sort, cancellationToken);

    [HttpGet("export")]
    public async Task<FileContentResult> ExportUsers([FromQuery] string? search, [FromQuery] string? role, [FromQuery] bool? active, CancellationToken cancellationToken)
    {
        var users = await queryService.ExportUsersAsync(search, role, active, cancellationToken);
        static string Escape(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
        var lines = CsvHeader.Concat(users.Select(item => string.Join(',', Escape(item.DisplayName), Escape(item.Email), item.IsActive ? "Activo" : "Inactivo", Escape(string.Join(";", item.Roles)), item.CreatedAtUtc.ToString("O"))));
        return File(Utf8Bom.Concat(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n", lines))).ToArray(), "text/csv; charset=utf-8", "usuarios-chessface.csv");
    }
}
