using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Application.Authorization;
using Chess.Api.Infrastructure;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.Backoffice)]
[Route("api/v1/admin/payments")]
public sealed class AcademyPaymentsController(IAcademyPaymentService service, ChessDbContext db, PaymentProofStorage proofs, IAcademyScopeAccessService academyAccess) : ControllerBase
{
    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [HttpGet]
    public Task<IReadOnlyCollection<AcademyPaymentDto>> List(CancellationToken ct) => service.ListForReviewerAsync(Actor(), ct);

    [HttpGet("academies/{academyId:guid}/enrollments/{enrollmentId:guid}")]
    public Task<IReadOnlyCollection<AcademyPaymentDto>> ListForEnrollment(Guid academyId, Guid enrollmentId, CancellationToken ct) => service.ListForEnrollmentAsync(academyId, enrollmentId, Actor(), ct);

    [HttpGet("subscriptions")]
    public Task<IReadOnlyCollection<AcademySubscriptionDto>> ListSubscriptions(CancellationToken ct) => service.ListSubscriptionsForReviewerAsync(Actor(), ct);

    [HttpPut("subscriptions/{subscriptionId:guid}/cancel")]
    public Task<AcademySubscriptionDto> CancelSubscription(Guid subscriptionId, CancelEnrollmentSubscriptionRequest request, CancellationToken ct) => service.CancelSubscriptionAsync(subscriptionId, request, Actor(), ct);

    [HttpPut("{paymentId:guid}/review")]
    public Task<AcademyPaymentDto> Review(Guid paymentId, ReviewEnrollmentPaymentRequest request, CancellationToken ct) => service.ReviewAsync(paymentId, request, Actor(), ct);

    [HttpGet("{paymentId:guid}/proof")]
    public async Task<IActionResult> DownloadProof(Guid paymentId, CancellationToken ct)
    {
        var actor = Actor();
        var payment = await db.EnrollmentPayments.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == paymentId, ct);
        if (payment is null || string.IsNullOrEmpty(payment.ManagedProofKey)) throw new DomainException("payment.proof_not_found", "Payment proof was not found.");
        await academyAccess.EnsureCanPerformAcademyActionAsync(payment.AcademyId, actor, BackofficeResource.Payment, BackofficeAction.Read, ct);
        var proof = proofs.Open(payment.ManagedProofKey);
        return File(proof.Stream, proof.ContentType, proof.FileName, enableRangeProcessing: true);
    }
}
