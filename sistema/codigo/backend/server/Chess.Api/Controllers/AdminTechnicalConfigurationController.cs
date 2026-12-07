using System.Runtime.InteropServices;
using Chess.Api.Infrastructure;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

/// <summary>Safe replacement for the legacy generic entity browser and environment editor.</summary>
[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = ChessAuthorizationPolicies.TechnicalOperations)]
[Route("api/v1/admin/system")]
public sealed class AdminTechnicalConfigurationController(IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("application")]
    public ActionResult<TechnicalApplicationStatusDto> Application() => Ok(new TechnicalApplicationStatusDto(
        environment.EnvironmentName,
        typeof(AdminTechnicalConfigurationController).Assembly.GetName().Version?.ToString() ?? "unknown",
        RuntimeInformation.FrameworkDescription,
        environment.IsDevelopment()));

    [HttpGet("entities")]
    public ActionResult<IReadOnlyCollection<TechnicalEntityCatalogItemDto>> Entities() => Ok(Items);

    private static readonly TechnicalEntityCatalogItemDto[] Items =
    [
        new("identity", "Identidad", "Usuarios, roles y sesiones administrados mediante rutas con autorización.", "Seguridad y alcance por rol", "/admin/usuarios"),
        new("academy", "Academias", "Academias, cursos, ofertas, matrículas y aula virtual.", "Propiedad de academia o administración global", "/admin/academias"),
        new("content", "Contenido", "Lecciones, estudios, entrenamiento, anuncios y transmisiones.", "Administración global", "/admin/aprendizaje/categorias"),
        new("game", "Juego", "Bots, desafíos, torneos, partidas y apariencia del tablero.", "Administración global / arbitraje", "/admin/bots"),
        new("operations", "Operación", "Outbox, salud, recuperación y estado de la base de datos.", "Solo lectura técnica", "/admin/operacion-tecnica"),
    ];
}
