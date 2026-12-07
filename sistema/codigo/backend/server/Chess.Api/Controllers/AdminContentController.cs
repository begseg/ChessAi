using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Chess.Api.Controllers;
[ApiController, Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), Route("api/v1/admin/content")]
public sealed class AdminContentController(IContentCatalogService service) : ControllerBase
{ [HttpGet] public Task<IReadOnlyCollection<ContentCatalogItemDto>> List([FromQuery] string? kind, CancellationToken ct) => service.ListAsync(kind,ct); [HttpPost] public Task<ContentCatalogItemDto> Create(SaveContentCatalogItemRequest request, CancellationToken ct) => service.CreateAsync(request,ct); [HttpPut("{id:guid}")] public Task<ContentCatalogItemDto> Update(Guid id, SaveContentCatalogItemRequest request, CancellationToken ct) => service.UpdateAsync(id,request,ct); }
