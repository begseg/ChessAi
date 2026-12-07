using System.Globalization;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http;

namespace Chess.Infrastructure.Integrations;

/// <summary>
/// Modern equivalent of legacy WFJson1: it creates Checkout Pro/preapproval
/// resources, then always reads the definitive provider record before changing local state.
/// </summary>
internal sealed class MercadoPagoGateway(ChessDbContext db, IClock clock, IHttpClientFactory clients, IOptions<MercadoPagoOptions> options, IFieldProtector protector, ILogger<MercadoPagoGateway> logger) : IMercadoPagoGateway
{
    private const string Provider = "MercadoPago";
    private static readonly Action<ILogger, string, Exception?> LogIgnoredNotification = LoggerMessage.Define<string>(LogLevel.Information, new EventId(2101, "MercadoPagoNotificationIgnored"), "Ignored Mercado Pago notification type {Type}.");
    private readonly MercadoPagoOptions fallbackSettings = options.Value;

    public async Task<ProviderCheckoutDto> CreateCheckoutAsync(Guid enrollmentId, Guid studentUserId, CancellationToken ct)
    {
        var settings = await MercadoPagoRuntimeSettingsResolver.ResolveAsync(db, protector, fallbackSettings, ct);
        EnsureEnabled(settings);
        var row = await (from enrollment in db.Enrollments
                         join offering in db.CourseOfferings on enrollment.OfferingId equals offering.Id
                         join academy in db.Academies on enrollment.AcademyId equals academy.Id
                         join student in db.Users on enrollment.StudentUserId equals student.Id
                         join subscription in db.EnrollmentSubscriptions on enrollment.Id equals subscription.EnrollmentId into subscriptions
                         from subscription in subscriptions.DefaultIfEmpty()
                         where enrollment.Id == enrollmentId && enrollment.StudentUserId == studentUserId
                         select new { Enrollment = enrollment, Offering = offering, Academy = academy, Student = student, Subscription = subscription }).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("payment.enrollment_not_found", "The enrollment was not found.");
        if (row.Enrollment.Status != EnrollmentStatus.Pending || row.Enrollment.Amount <= 0) throw new DomainException("payment.enrollment_not_payable", "Only a pending paid enrollment can start checkout.");

        var baseUrl = settings.PublicWebBaseUrl.TrimEnd('/');
        var client = clients.CreateClient(nameof(MercadoPagoGateway));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.AccessToken);
        if (row.Subscription is not null)
        {
            if (row.Subscription.Status == SubscriptionStatus.PendingProvider)
            {
                var payload = new
                {
                    reason = row.Offering.Name,
                    external_reference = SubscriptionReference(row.Subscription.Id),
                    payer_email = row.Student.Email,
                    auto_recurring = new { frequency = row.Subscription.Frequency, frequency_type = row.Subscription.FrequencyUnit == PaymentFrequencyUnit.Months ? "months" : "days", transaction_amount = row.Subscription.Amount, currency_id = "PEN" },
                    back_url = $"{baseUrl}/pagos?provider=mercadopago"
                };
                var created = await PostAsync(client, "https://api.mercadopago.com/preapproval", payload, ct);
                var subscriptionId = ReadString(created, "id") ?? throw new DomainException("mercadopago.invalid_response", "Mercado Pago did not return a subscription id.");
                var checkout = ReadString(created, "init_point") ?? ReadString(created, "sandbox_init_point") ?? throw new DomainException("mercadopago.invalid_response", "Mercado Pago did not return a checkout URL.");
                row.Subscription.RegisterProviderReference(subscriptionId, clock.UtcNow);
                await db.SaveChangesAsync(ct);
                return new ProviderCheckoutDto(Provider, checkout, SubscriptionReference(row.Subscription.Id), "Subscription");
            }
            throw new DomainException("mercadopago.subscription_already_started", "The subscription has already been registered with Mercado Pago.");
        }

        var reference = PaymentReference(row.Enrollment.Id);
        var preferencePayload = new
        {
            external_reference = reference,
            notification_url = $"{baseUrl}/api/v1/payments/mercadopago/webhook",
            back_urls = new { success = $"{baseUrl}/pagos?provider=mercadopago", pending = $"{baseUrl}/pagos?provider=mercadopago", failure = $"{baseUrl}/pagos/rechazado?provider=mercadopago" },
            auto_return = "approved",
            items = new[] { new { title = row.Offering.Name, quantity = 1, currency_id = "PEN", unit_price = row.Enrollment.Amount } },
            payer = new { email = row.Student.Email }
        };
        var preference = await PostAsync(client, "https://api.mercadopago.com/checkout/preferences", preferencePayload, ct);
        var initPoint = ReadString(preference, "init_point") ?? ReadString(preference, "sandbox_init_point") ?? throw new DomainException("mercadopago.invalid_response", "Mercado Pago did not return a checkout URL.");
        return new ProviderCheckoutDto(Provider, initPoint, reference, "OneTime");
    }

    public async Task ProcessNotificationAsync(string? topic, string? type, string? dataId, string? signature, string? requestId, CancellationToken ct)
    {
        var settings = await MercadoPagoRuntimeSettingsResolver.ResolveAsync(db, protector, fallbackSettings, ct);
        if (!settings.Enabled) return;
        var id = (dataId ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(id)) return;
        VerifySignature(id, signature, requestId, settings.WebhookSecret);
        var resolvedType = (type ?? topic ?? string.Empty).Trim().ToLowerInvariant();
        var client = clients.CreateClient(nameof(MercadoPagoGateway));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.AccessToken);
        if (resolvedType is "payment" or "payment.updated") await ProcessPaymentAsync(client, id, ct);
        else if (resolvedType is "subscription_preapproval" or "preapproval") await ProcessPreapprovalAsync(client, id, ct);
        else if (resolvedType is "subscription_authorized_payment" or "authorized_payment") await ProcessAuthorizedPaymentAsync(client, id, ct);
        else LogIgnoredNotification(logger, resolvedType, null);
    }

    private async Task ProcessPaymentAsync(HttpClient client, string providerId, CancellationToken ct)
    {
        var payment = await GetAsync(client, $"https://api.mercadopago.com/v1/payments/{Uri.EscapeDataString(providerId)}", ct);
        if (!IsApproved(payment) || !string.Equals(ReadString(payment, "currency_id"), "PEN", StringComparison.OrdinalIgnoreCase)) return;
        var reference = ReadString(payment, "external_reference");
        if (TryEnrollmentReference(reference, out var enrollmentId))
        {
            await ApplyApprovedPaymentAsync(enrollmentId, providerId, ReadDecimal(payment, "transaction_amount"), false, ct);
            return;
        }
        if (!TrySubscriptionReference(reference, out var subscriptionId)) return;
        var subscription = await db.EnrollmentSubscriptions.SingleOrDefaultAsync(x => x.Id == subscriptionId, ct);
        if (subscription is null) return;
        subscription.ApplyProviderStatus("authorized", clock.UtcNow);
        await ApplyApprovedPaymentAsync(subscription.EnrollmentId, providerId, ReadDecimal(payment, "transaction_amount"), true, ct);
    }

    private async Task ProcessAuthorizedPaymentAsync(HttpClient client, string providerId, CancellationToken ct)
    {
        var payment = await GetAsync(client, $"https://api.mercadopago.com/authorized_payments/{Uri.EscapeDataString(providerId)}", ct);
        var reference = ReadString(payment, "external_reference");
        if (!TrySubscriptionReference(reference, out var subscriptionId)) return;
        var remotePaymentId = ReadString(payment, "payment", "id") ?? providerId;
        var approved = string.Equals(ReadString(payment, "status"), "processed", StringComparison.OrdinalIgnoreCase) || string.Equals(ReadString(payment, "payment", "status"), "approved", StringComparison.OrdinalIgnoreCase);
        if (!approved || !string.Equals(ReadString(payment, "currency_id"), "PEN", StringComparison.OrdinalIgnoreCase)) return;
        var subscription = await db.EnrollmentSubscriptions.SingleOrDefaultAsync(x => x.Id == subscriptionId, ct);
        if (subscription is null) return;
        subscription.ApplyProviderStatus("authorized", clock.UtcNow);
        await ApplyApprovedPaymentAsync(subscription.EnrollmentId, remotePaymentId, ReadDecimal(payment, "transaction_amount"), true, ct);
    }

    private async Task ProcessPreapprovalAsync(HttpClient client, string providerId, CancellationToken ct)
    {
        var remote = await GetAsync(client, $"https://api.mercadopago.com/preapproval/{Uri.EscapeDataString(providerId)}", ct);
        var subscription = await db.EnrollmentSubscriptions.SingleOrDefaultAsync(x => x.ExternalSubscriptionId == providerId, ct);
        if (subscription is null) return;
        subscription.ApplyProviderStatus(ReadString(remote, "status"), clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyApprovedPaymentAsync(Guid enrollmentId, string paymentId, decimal amount, bool isSubscriptionPayment, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.Id == enrollmentId, ct);
        if (enrollment is null || enrollment.Amount != amount) return;
        var existing = await db.EnrollmentPayments.SingleOrDefaultAsync(x => x.ProviderPaymentId == paymentId, ct);
        if (existing is not null) { if (transaction is not null) await transaction.CommitAsync(ct); return; }
        if (enrollment.Status != EnrollmentStatus.Pending && (!isSubscriptionPayment || enrollment.Status != EnrollmentStatus.Active)) return;
        var offering = await db.CourseOfferings.SingleAsync(x => x.Id == enrollment.OfferingId, ct);
        var payment = EnrollmentPayment.Submit(enrollment.Id, enrollment.AcademyId, enrollment.StudentUserId, amount, paymentId, null, clock.UtcNow);
        payment.RegisterProviderPayment(paymentId);
        payment.ApproveByProvider("Mercado Pago: pago aprobado.", clock.UtcNow);
        if (enrollment.Status == EnrollmentStatus.Pending) enrollment.Activate(offering.SessionCount);
        else enrollment.CreditSessions(offering.SessionCount);
        db.EnrollmentPayments.Add(payment);
        var notification = UserNotification.Create(enrollment.StudentUserId, "payment.approved", "Pago aprobado", "Tu matrícula fue activada después de confirmar el pago en Mercado Pago.", "/pagos", clock.UtcNow);
        db.UserNotifications.Add(notification);
        db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    private static void VerifySignature(string dataId, string? signature, string? requestId, string webhookSecret)
    {
        var values = (signature ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => value.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .GroupBy(parts => parts[0], StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First()[1], StringComparer.OrdinalIgnoreCase);
        if (!values.TryGetValue("ts", out var timestamp) || !values.TryGetValue("v1", out var received) || string.IsNullOrWhiteSpace(requestId)) throw new DomainException("mercadopago.invalid_signature", "Mercado Pago webhook signature is missing.");
        var manifest = $"id:{dataId.ToLowerInvariant()};request-id:{requestId};ts:{timestamp};";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(webhookSecret));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(manifest))).ToLowerInvariant();
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(received.ToLowerInvariant()))) throw new DomainException("mercadopago.invalid_signature", "Mercado Pago webhook signature is invalid.");
    }

    private static async Task<JsonElement> PostAsync(HttpClient client, string url, object payload, CancellationToken ct)
    {
        using var response = await client.PostAsJsonAsync(url, payload, ct); var content = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw new DomainException("mercadopago.request_failed", "Mercado Pago rejected the checkout request.");
        return JsonDocument.Parse(content).RootElement.Clone();
    }
    private static async Task<JsonElement> GetAsync(HttpClient client, string url, CancellationToken ct)
    { using var response = await client.GetAsync(url, ct); var content = await response.Content.ReadAsStringAsync(ct); if (!response.IsSuccessStatusCode) throw new DomainException("mercadopago.request_failed", "Mercado Pago payment verification failed."); return JsonDocument.Parse(content).RootElement.Clone(); }
    private static string? ReadString(JsonElement value, params string[] path) { foreach (var part in path) { if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(part, out value)) return null; } return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ValueKind is JsonValueKind.Number ? value.GetRawText() : null; }
    private static decimal ReadDecimal(JsonElement value, string property) => value.TryGetProperty(property, out var result) && result.TryGetDecimal(out var amount) ? amount : -1m;
    private static bool IsApproved(JsonElement value) => string.Equals(ReadString(value, "status"), "approved", StringComparison.OrdinalIgnoreCase);
    private static string PaymentReference(Guid enrollmentId) => $"cob_{enrollmentId:N}";
    private static string SubscriptionReference(Guid subscriptionId) => $"ins_{subscriptionId:N}";
    private static bool TryEnrollmentReference(string? value, out Guid id) => Guid.TryParseExact((value ?? string.Empty).Replace("cob_", string.Empty, StringComparison.OrdinalIgnoreCase), "N", out id);
    private static bool TrySubscriptionReference(string? value, out Guid id) => Guid.TryParseExact((value ?? string.Empty).Replace("ins_", string.Empty, StringComparison.OrdinalIgnoreCase), "N", out id);
    private static void EnsureEnabled(MercadoPagoRuntimeSettings settings) { if (!settings.Enabled) throw new DomainException("mercadopago.unavailable", "Mercado Pago is not configured for this environment."); }
}
