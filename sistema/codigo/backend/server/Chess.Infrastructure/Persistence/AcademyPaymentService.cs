using Chess.Application.Abstractions;
using Chess.Application.Authorization;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Chess.Infrastructure.Persistence;

internal sealed class AcademyPaymentService(ChessDbContext db, IClock clock, IAcademyScopeAccessService academyAccess) : IAcademyPaymentService
{
    public async Task<IReadOnlyCollection<AcademyPaymentDto>> ListForReviewerAsync(Guid actorUserId, CancellationToken ct)
    {
        var isAdministrator = await academyAccess.IsAdministratorAsync(actorUserId, ct);
        return (await QueryForReviewer(actorUserId, isAdministrator).ToListAsync(ct)).Select(Map).ToArray();
    }

    public async Task<IReadOnlyCollection<AcademyPaymentDto>> ListForEnrollmentAsync(Guid academyId, Guid enrollmentId, Guid actorUserId, CancellationToken ct)
    {
        await academyAccess.EnsureCanPerformAcademyActionAsync(academyId, actorUserId, BackofficeResource.Payment, BackofficeAction.Read, ct);
        var isAdministrator = await academyAccess.IsAdministratorAsync(actorUserId, ct);
        var enrollmentExists = await db.Enrollments.AsNoTracking().AnyAsync(x => x.Id == enrollmentId && x.AcademyId == academyId, ct);
        if (!enrollmentExists) throw new DomainException("enrollment.not_found", "Enrollment was not found.");
        return (await QueryForReviewer(actorUserId, isAdministrator)
            .Where(item => item.EnrollmentId == enrollmentId && item.Payment.AcademyId == academyId)
            .ToListAsync(ct)).Select(Map).ToArray();
    }

    public async Task<IReadOnlyCollection<AcademySubscriptionDto>> ListSubscriptionsForReviewerAsync(Guid actorUserId, CancellationToken ct)
    {
        var isAdministrator = await academyAccess.IsAdministratorAsync(actorUserId, ct);
        return (await QuerySubscriptionsForReviewer(actorUserId, isAdministrator).ToListAsync(ct)).Select(Map).ToArray();
    }

    public Task<AcademySubscriptionDto> CancelSubscriptionAsync(Guid subscriptionId, CancelEnrollmentSubscriptionRequest request, Guid actorUserId, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => CancelSubscriptionCoreAsync(subscriptionId, request, actorUserId, ct), ct);

    private async Task<AcademySubscriptionDto> CancelSubscriptionCoreAsync(Guid subscriptionId, CancelEnrollmentSubscriptionRequest request, Guid actorUserId, CancellationToken ct)
    {
        var isAdministrator = await academyAccess.IsAdministratorAsync(actorUserId, ct);
        var academyId = await db.EnrollmentSubscriptions.AsNoTracking().Where(x => x.Id == subscriptionId).Select(x => (Guid?)x.AcademyId).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("subscription.not_found", "Subscription was not found.");
        await academyAccess.EnsureCanPerformAcademyActionAsync(academyId, actorUserId, BackofficeResource.Enrollment, BackofficeAction.Edit, ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var subscription = await db.EnrollmentSubscriptions.SingleOrDefaultAsync(x => x.Id == subscriptionId, ct)
            ?? throw new DomainException("subscription.not_found", "Subscription was not found.");
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.Id == subscription.EnrollmentId && x.AcademyId == academyId, ct)
            ?? throw new DomainException("subscription.enrollment_not_found", "Subscription enrollment was not found.");
        if (enrollment.Status != EnrollmentStatus.Pending) throw new DomainException("subscription.enrollment_not_cancellable", "Only a pending enrollment can be cancelled with a local subscription intent.");
        subscription.CancelLocally(actorUserId, request.Note, clock.UtcNow);
        enrollment.Cancel();
        var student = await db.Users.AsNoTracking().SingleAsync(x => x.Id == subscription.StudentUserId, ct);
        var notification = UserNotification.Create(subscription.StudentUserId, "subscription.cancelled_by_academy", "Suscripción cancelada", $"La suscripción de {student.DisplayName} fue cancelada antes de registrarse con un proveedor.", "/pagos", clock.UtcNow);
        db.UserNotifications.Add(notification);
        db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await SubscriptionForReviewerAsync(actorUserId, isAdministrator, subscription.Id, ct);
    }

    public Task<AcademyPaymentDto> ReviewAsync(Guid paymentId, ReviewEnrollmentPaymentRequest request, Guid actorUserId, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => ReviewCoreAsync(paymentId, request, actorUserId, ct), ct);

    private async Task<AcademyPaymentDto> ReviewCoreAsync(Guid paymentId, ReviewEnrollmentPaymentRequest request, Guid actorUserId, CancellationToken ct)
    {
        var isAdministrator = await academyAccess.IsAdministratorAsync(actorUserId, ct);
        var academyId = await db.EnrollmentPayments.AsNoTracking().Where(x => x.Id == paymentId).Select(x => (Guid?)x.AcademyId).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("payment.not_found", "Payment was not found.");
        await academyAccess.EnsureCanPerformAcademyActionAsync(academyId, actorUserId, BackofficeResource.Payment, BackofficeAction.Review, ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var payment = await db.EnrollmentPayments.SingleOrDefaultAsync(x => x.Id == paymentId, ct)
            ?? throw new DomainException("payment.not_found", "Payment was not found.");
        var academy = await db.Academies.SingleOrDefaultAsync(x => x.Id == payment.AcademyId && (isAdministrator || x.OwnerUserId == actorUserId), ct)
            ?? throw new DomainException("payment.not_found", "Payment was not found.");
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.Id == payment.EnrollmentId && x.AcademyId == academy.Id, ct)
            ?? throw new DomainException("payment.enrollment_not_found", "Payment enrollment was not found.");
        if ((payment.Status == PaymentStatus.Approved && request.Approve) || (payment.Status == PaymentStatus.Rejected && !request.Approve))
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return await PaymentForReviewerAsync(actorUserId, isAdministrator, payment.Id, ct);
        }
        if (request.Approve)
        {
            if (enrollment.Status != EnrollmentStatus.Pending || enrollment.Amount != payment.Amount) throw new DomainException("payment.enrollment_not_payable", "The payment no longer matches a pending enrollment.");
            var offering = await db.CourseOfferings.SingleOrDefaultAsync(x => x.Id == enrollment.OfferingId && x.AcademyId == academy.Id, ct)
                ?? throw new DomainException("payment.offering_not_found", "Payment offering was not found.");
            payment.Approve(actorUserId, request.Note, clock.UtcNow);
            enrollment.Activate(offering.SessionCount);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Note)) throw new DomainException("payment.rejection_note_required", "A review note is required when rejecting a payment.");
            payment.Reject(actorUserId, request.Note, clock.UtcNow);
        }

        var notification = UserNotification.Create(payment.StudentUserId, request.Approve ? "payment.approved" : "payment.rejected", request.Approve ? "Pago aprobado" : "Pago observado", request.Approve ? "Tu matrícula fue activada después de validar tu pago." : "Revisa la observación de tu pago y vuelve a enviar la referencia.", "/pagos", clock.UtcNow);
        db.UserNotifications.Add(notification);
        db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await PaymentForReviewerAsync(actorUserId, isAdministrator, payment.Id, ct);
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await action(); }
            catch (Exception exception) when (db.Database.IsSqlServer() && attempt < maximumAttempts && IsSqlDeadlock(exception))
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
        }
    }

    private static bool IsSqlDeadlock(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 }) return true;
        }
        return false;
    }

    private async Task<AcademyPaymentDto> PaymentForReviewerAsync(Guid actorUserId, bool isAdministrator, Guid paymentId, CancellationToken ct)
    {
        var row = await (from payment in db.EnrollmentPayments.AsNoTracking()
                         join enrollment in db.Enrollments.AsNoTracking() on payment.EnrollmentId equals enrollment.Id
                         join academy in db.Academies.AsNoTracking() on payment.AcademyId equals academy.Id
                         join student in db.Users.AsNoTracking() on payment.StudentUserId equals student.Id
                         join offering in db.CourseOfferings.AsNoTracking() on enrollment.OfferingId equals offering.Id
                         join reviewer in db.Users.AsNoTracking() on payment.ReviewedByUserId equals reviewer.Id into reviewers
                         from reviewer in reviewers.DefaultIfEmpty()
                         where payment.Id == paymentId && (isAdministrator || academy.OwnerUserId == actorUserId)
                         select new PaymentRow(payment, academy.Name, enrollment.Id, enrollment.AvailableSessions, student.DisplayName, student.Email, offering.Name, reviewer == null ? null : reviewer.DisplayName)).SingleAsync(ct);
        return Map(row);
    }

    private async Task<AcademySubscriptionDto> SubscriptionForReviewerAsync(Guid actorUserId, bool isAdministrator, Guid subscriptionId, CancellationToken ct) =>
        Map(await QuerySubscriptionsForReviewer(actorUserId, isAdministrator, subscriptionId).SingleAsync(ct));

    private IQueryable<PaymentRow> QueryForReviewer(Guid actorUserId, bool isAdministrator) =>
        from payment in db.EnrollmentPayments.AsNoTracking()
        join enrollment in db.Enrollments.AsNoTracking() on payment.EnrollmentId equals enrollment.Id
        join academy in db.Academies.AsNoTracking() on payment.AcademyId equals academy.Id
        join student in db.Users.AsNoTracking() on payment.StudentUserId equals student.Id
        join offering in db.CourseOfferings.AsNoTracking() on enrollment.OfferingId equals offering.Id
        join reviewer in db.Users.AsNoTracking() on payment.ReviewedByUserId equals reviewer.Id into reviewers
        from reviewer in reviewers.DefaultIfEmpty()
        where isAdministrator || academy.OwnerUserId == actorUserId
        orderby payment.Status, payment.SubmittedAtUtc descending
        select new PaymentRow(payment, academy.Name, enrollment.Id, enrollment.AvailableSessions, student.DisplayName, student.Email, offering.Name, reviewer == null ? null : reviewer.DisplayName);

    private IQueryable<SubscriptionRow> QuerySubscriptionsForReviewer(Guid actorUserId, bool isAdministrator, Guid? subscriptionId = null) =>
        from subscription in db.EnrollmentSubscriptions.AsNoTracking()
        join enrollment in db.Enrollments.AsNoTracking() on subscription.EnrollmentId equals enrollment.Id
        join academy in db.Academies.AsNoTracking() on subscription.AcademyId equals academy.Id
        join student in db.Users.AsNoTracking() on subscription.StudentUserId equals student.Id
        join offering in db.CourseOfferings.AsNoTracking() on enrollment.OfferingId equals offering.Id
        join cancelledBy in db.Users.AsNoTracking() on subscription.CancelledByUserId equals cancelledBy.Id into cancellers
        from cancelledBy in cancellers.DefaultIfEmpty()
        where (isAdministrator || academy.OwnerUserId == actorUserId) && (!subscriptionId.HasValue || subscription.Id == subscriptionId.Value)
        orderby subscription.Status, subscription.CreatedAtUtc descending
        select new SubscriptionRow(subscription, academy.Name, enrollment.Id, student.DisplayName, student.Email, offering.Name, cancelledBy == null ? null : cancelledBy.DisplayName);

    private static AcademyPaymentDto Map(PaymentRow row) => new(row.Payment.Id, row.Payment.AcademyId, row.AcademyName, row.EnrollmentId, row.Payment.StudentUserId, row.StudentName, row.StudentEmail, row.OfferingName, row.Payment.Amount, row.Payment.Reference, row.Payment.PublicProofUrl, row.Payment.Status.ToString(), row.Payment.ReviewNote, row.Payment.SubmittedAtUtc, row.Payment.ReviewedAtUtc, !string.IsNullOrEmpty(row.Payment.ManagedProofKey), row.ReviewerName, row.AvailableSessions);
    private static AcademySubscriptionDto Map(SubscriptionRow row) => new(row.Subscription.Id, row.Subscription.AcademyId, row.AcademyName, row.EnrollmentId, row.Subscription.StudentUserId, row.StudentName, row.StudentEmail, row.OfferingName, row.Subscription.Amount, row.Subscription.Frequency, row.Subscription.FrequencyUnit.ToString(), row.Subscription.Status.ToString(), row.Subscription.CreatedAtUtc, row.Subscription.UpdatedAtUtc, row.Subscription.Status == SubscriptionStatus.Cancelled ? row.Subscription.UpdatedAtUtc : null, row.Subscription.CancellationNote, row.CancelledByName, row.Subscription.Status == SubscriptionStatus.PendingProvider && string.IsNullOrEmpty(row.Subscription.ExternalSubscriptionId));
    private sealed record PaymentRow(EnrollmentPayment Payment, string AcademyName, Guid EnrollmentId, int AvailableSessions, string StudentName, string StudentEmail, string OfferingName, string? ReviewerName);
    private sealed record SubscriptionRow(EnrollmentSubscription Subscription, string AcademyName, Guid EnrollmentId, string StudentName, string StudentEmail, string OfferingName, string? CancelledByName);
}
