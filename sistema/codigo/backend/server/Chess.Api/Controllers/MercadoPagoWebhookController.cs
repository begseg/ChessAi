using Chess.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/payments/mercadopago")]
public sealed class MercadoPagoWebhookController(IMercadoPagoGateway gateway) : ControllerBase
{
    /// <summary>Legacy WFJson1 equivalent. Mercado Pago notifies, then the server fetches the authoritative payment resource.</summary>
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook([FromQuery(Name = "topic")] string? topic, [FromQuery(Name = "type")] string? type, [FromQuery(Name = "data.id")] string? dataId, CancellationToken ct)
    {
        await gateway.ProcessNotificationAsync(topic, type, dataId, Request.Headers["x-signature"], Request.Headers["x-request-id"], ct);
        return Ok();
    }
}
