using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration)]
[Route("api/v1/admin/contacts")]
public sealed class AdminContactsController(IAdministrativeContactService service) : ControllerBase
{
    [HttpGet] public Task<IReadOnlyCollection<AdministrativeContactDto>> List(CancellationToken ct) => service.ListAsync(ct);
    [HttpGet("{id:guid}")] public Task<AdministrativeContactDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);
    [HttpPost] public Task<AdministrativeContactDto> Create(SaveAdministrativeContactRequest request, CancellationToken ct) => service.CreateAsync(request, ct);
    [HttpPut("{id:guid}")] public Task<AdministrativeContactDto> Update(Guid id, SaveAdministrativeContactRequest request, CancellationToken ct) => service.UpdateAsync(id, request, ct);
}
