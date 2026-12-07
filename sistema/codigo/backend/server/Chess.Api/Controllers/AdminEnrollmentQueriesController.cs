using Chess.Api.Infrastructure;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chess.Api.Controllers;

/// <summary>Read-only administrative projection of academy enrollments.</summary>
[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration)]
[Route("api/v1/admin/enrollment-queries")]
public sealed class AdminEnrollmentQueriesController(ChessDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyCollection<EnrollmentQueryItem>> List(CancellationToken ct)
    {
        var payments = db.EnrollmentPayments.AsNoTracking();
        var rows = await (
            from enrollment in db.Enrollments.AsNoTracking()
            join academy in db.Academies.AsNoTracking() on enrollment.AcademyId equals academy.Id
            join offering in db.CourseOfferings.AsNoTracking() on enrollment.OfferingId equals offering.Id
            join student in db.Users.AsNoTracking() on enrollment.StudentUserId equals student.Id
            select new
            {
                enrollment.Id,
                AcademyName = academy.Name,
                OfferingName = offering.Name,
                StudentName = student.DisplayName,
                StudentEmail = student.Email,
                enrollment.Status,
                enrollment.Amount,
                enrollment.AvailableSessions,
                enrollment.CreatedAtUtc,
                PaymentStatus = payments.Where(payment => payment.EnrollmentId == enrollment.Id)
                    .OrderByDescending(payment => payment.SubmittedAtUtc)
                    .Select(payment => (Chess.Domain.Academy.PaymentStatus?)payment.Status)
                    .FirstOrDefault(),
                PaymentReference = payments.Where(payment => payment.EnrollmentId == enrollment.Id)
                    .OrderByDescending(payment => payment.SubmittedAtUtc)
                    .Select(payment => payment.Reference)
                    .FirstOrDefault(),
                SubscriptionStatus = db.EnrollmentSubscriptions.AsNoTracking().Where(subscription => subscription.EnrollmentId == enrollment.Id)
                    .OrderByDescending(subscription => subscription.CreatedAtUtc)
                    .Select(subscription => (Chess.Domain.Academy.SubscriptionStatus?)subscription.Status)
                    .FirstOrDefault()
            })
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToArrayAsync(ct);
        return rows.Select(item => new EnrollmentQueryItem(item.Id, item.AcademyName, item.OfferingName, item.StudentName, item.StudentEmail, item.Status.ToString(), item.Amount, item.AvailableSessions, item.CreatedAtUtc, item.PaymentStatus?.ToString(), item.PaymentReference, item.SubscriptionStatus?.ToString())).ToArray();
    }
}

public sealed record EnrollmentQueryItem(
    Guid Id,
    string AcademyName,
    string OfferingName,
    string StudentName,
    string StudentEmail,
    string Status,
    decimal Amount,
    int AvailableSessions,
    DateTimeOffset CreatedAtUtc,
    string? PaymentStatus,
    string? PaymentReference = null,
    string? SubscriptionStatus = null);
