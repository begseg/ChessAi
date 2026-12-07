using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IAcademyPaymentService
{
    Task<IReadOnlyCollection<AcademyPaymentDto>> ListForReviewerAsync(Guid actorUserId, CancellationToken ct);
    Task<IReadOnlyCollection<AcademyPaymentDto>> ListForEnrollmentAsync(Guid academyId, Guid enrollmentId, Guid actorUserId, CancellationToken ct);
    Task<IReadOnlyCollection<AcademySubscriptionDto>> ListSubscriptionsForReviewerAsync(Guid actorUserId, CancellationToken ct);
    Task<AcademySubscriptionDto> CancelSubscriptionAsync(Guid subscriptionId, CancelEnrollmentSubscriptionRequest request, Guid actorUserId, CancellationToken ct);
    Task<AcademyPaymentDto> ReviewAsync(Guid paymentId, ReviewEnrollmentPaymentRequest request, Guid actorUserId, CancellationToken ct);
}
