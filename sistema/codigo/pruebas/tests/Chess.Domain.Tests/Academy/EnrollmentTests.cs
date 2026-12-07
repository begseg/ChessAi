using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class EnrollmentTests
{
    [Fact]
    public void Create_FreeOffering_ActivatesAndCreditsAllSessions()
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 0m, 8, DateTimeOffset.UtcNow);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Equal(8, enrollment.AvailableSessions);
    }

    [Fact]
    public void Create_PaidOffering_RemainsPendingUntilPaymentIsConfirmed()
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 49.90m, 8, DateTimeOffset.UtcNow);
        Assert.Equal(EnrollmentStatus.Pending, enrollment.Status);
        Assert.Equal(0, enrollment.AvailableSessions);
    }

    [Fact]
    public void Create_InvalidTerms_Throws()
    {
        Assert.Throws<DomainException>(() => Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), -1m, 1, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void PaymentApproval_ActivatesPendingEnrollmentWithPurchasedSessions()
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 49.90m, 8, DateTimeOffset.UtcNow);
        enrollment.Activate(8);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.Equal(8, enrollment.AvailableSessions);
    }

    [Fact]
    public void SubscriptionRenewal_CreditsAnotherSetOfSessions()
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 49.90m, 8, DateTimeOffset.UtcNow);
        enrollment.Activate(8);
        enrollment.ConsumeSession();

        enrollment.CreditSessions(8);

        Assert.Equal(15, enrollment.AvailableSessions);
    }

    [Fact]
    public void ProviderPaymentIdentifier_IsImmutableAfterRegistration()
    {
        var payment = EnrollmentPayment.Submit(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 49.90m, "MP-12345", null, DateTimeOffset.UtcNow);
        payment.RegisterProviderPayment("provider-payment-123");
        payment.RegisterProviderPayment("provider-payment-123");

        Assert.Throws<DomainException>(() => payment.RegisterProviderPayment("provider-payment-456"));
    }

    [Fact]
    public void RejectedPayment_CanBeResubmittedButApprovedPaymentCannot()
    {
        var payment = EnrollmentPayment.Submit(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 49.90m, "OP-12345", null, DateTimeOffset.UtcNow);
        payment.Reject(Guid.NewGuid(), "Referencia no localizada", DateTimeOffset.UtcNow);
        payment.Resubmit("OP-67890", "https://example.test/proof", DateTimeOffset.UtcNow);
        Assert.Equal(PaymentStatus.Submitted, payment.Status);
        payment.Approve(Guid.NewGuid(), null, DateTimeOffset.UtcNow);
        Assert.Throws<DomainException>(() => payment.Resubmit("OP-99999", null, DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData("http://proof.example.test/receipt")]
    [InlineData("https://student:secret@proof.example.test/receipt")]
    public void PaymentProofLink_RequiresHttpsWithoutEmbeddedCredentials(string proofUrl)
    {
        var exception = Assert.Throws<DomainException>(() => EnrollmentPayment.Submit(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 49.90m, "OP-12345", proofUrl, DateTimeOffset.UtcNow));

        Assert.Equal("payment.invalid_proof_url", exception.Code);
    }

    [Fact]
    public void PaymentProofLink_PublicProjectionPreservesAValidHttpsLink()
    {
        var payment = EnrollmentPayment.Submit(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 49.90m, "OP-12345", "https://proof.example.test/receipt?document=1", DateTimeOffset.UtcNow);

        Assert.Equal("https://proof.example.test/receipt?document=1", payment.PublicProofUrl);
    }
}
