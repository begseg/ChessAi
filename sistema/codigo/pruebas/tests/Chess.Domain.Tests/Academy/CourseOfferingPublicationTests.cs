using Chess.Domain.Academy;

namespace Chess.Domain.Tests.Academy;

public sealed class CourseOfferingPublicationTests
{
    [Fact]
    public void Create_IsPrivateUntilOwnerPublishesIt()
    {
        var offering = CreateOffering();

        Assert.False(offering.IsPublic);

        offering.SetPublication(true);

        Assert.True(offering.IsPublic);
    }

    [Fact]
    public void Create_NegativeCapacity_Throws()
    {
        Assert.Throws<Chess.Domain.Common.DomainException>(() => CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Oferta", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(30), 0m, 4, -1, null));
    }

    [Fact]
    public void AssignTeacher_ChangesOnlyTheTeacherReference()
    {
        var offering = CreateOffering();
        var originalName = offering.Name;
        var originalAmount = offering.Amount;
        var teacher = Guid.NewGuid();

        offering.AssignTeacher(teacher);

        Assert.Equal(teacher, offering.TeacherUserId);
        Assert.Equal(originalName, offering.Name);
        Assert.Equal(originalAmount, offering.Amount);
        Assert.Equal("offering.teacher_required", Assert.Throws<Chess.Domain.Common.DomainException>(() => offering.AssignTeacher(Guid.Empty)).Code);
    }

    [Fact]
    public void Subscription_RequiresPositiveAmountAndRecurrence()
    {
        Assert.Throws<Chess.Domain.Common.DomainException>(() => CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Suscripción", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(30), 0m, 4, 0, null, OfferingPaymentMode.Subscription, 1, PaymentFrequencyUnit.Months));
        Assert.Throws<Chess.Domain.Common.DomainException>(() => CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Suscripción", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(30), 25m, 4, 0, null, OfferingPaymentMode.Subscription, null, null));
    }

    [Fact]
    public void Subscription_PreservesExplicitRecurrence()
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Suscripción", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(30), 25m, 4, 0, null, OfferingPaymentMode.Subscription, 1, PaymentFrequencyUnit.Months);

        Assert.Equal(OfferingPaymentMode.Subscription, offering.PaymentMode);
        Assert.Equal(1, offering.PaymentFrequency);
        Assert.Equal(PaymentFrequencyUnit.Months, offering.PaymentFrequencyUnit);
    }

    [Fact]
    public void Subscription_StartsPendingProvider_AndAcceptsOneProviderReference()
    {
        var subscription = EnrollmentSubscription.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 25m, 1, PaymentFrequencyUnit.Months, DateTimeOffset.UtcNow);

        Assert.Equal(SubscriptionStatus.PendingProvider, subscription.Status);
        subscription.RegisterProviderReference("provider-subscription-001", DateTimeOffset.UtcNow);
        Assert.Equal(SubscriptionStatus.PendingAuthorization, subscription.Status);
        Assert.Throws<Chess.Domain.Common.DomainException>(() => subscription.RegisterProviderReference("provider-subscription-002", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Subscription_CanBeCancelledOnlyBeforeProviderRegistration()
    {
        var now = DateTimeOffset.UtcNow;
        var pending = EnrollmentSubscription.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 25m, 1, PaymentFrequencyUnit.Months, now);
        pending.CancelBeforeProviderRegistration(now.AddMinutes(1));

        Assert.Equal(SubscriptionStatus.Cancelled, pending.Status);
        Assert.Equal(now.AddMinutes(1), pending.UpdatedAtUtc);

        var registered = EnrollmentSubscription.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 25m, 1, PaymentFrequencyUnit.Months, now);
        registered.RegisterProviderReference("provider-subscription-001", now);
        var error = Assert.Throws<Chess.Domain.Common.DomainException>(() => registered.CancelBeforeProviderRegistration(now.AddMinutes(1)));
        Assert.Equal("subscription.provider_cancellation_required", error.Code);
    }

    [Fact]
    public void Subscription_LocalCancellation_PersistsTheActorAndReason()
    {
        var now = DateTimeOffset.UtcNow;
        var actor = Guid.NewGuid();
        var subscription = EnrollmentSubscription.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 25m, 1, PaymentFrequencyUnit.Months, now);
        subscription.CancelLocally(actor, "La academia retiró la oferta.", now.AddMinutes(1));
        Assert.Equal(SubscriptionStatus.Cancelled, subscription.Status);
        Assert.Equal(actor, subscription.CancelledByUserId);
        Assert.Equal("La academia retiró la oferta.", subscription.CancellationNote);
        Assert.Throws<Chess.Domain.Common.DomainException>(() => subscription.CancelLocally(Guid.NewGuid(), "no", now.AddMinutes(2)));
    }

    [Fact]
    public void ConfigureClassroom_Free_AllowsImmediateAvailabilityBeforeOfferingStart()
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Oferta", null, startsAt, startsAt.AddDays(30), 0m, 4, 0, null);

        offering.ConfigureClassroom(OfferingClassroomMode.Free, startsAt.AddHours(2));

        Assert.Equal(OfferingClassroomMode.Free, offering.ClassroomMode);
        Assert.Equal(startsAt.AddHours(2), offering.ClassroomAvailableFromUtc);
        offering.ConfigureClassroom(OfferingClassroomMode.Free, startsAt.AddMinutes(-1));
        Assert.Equal(startsAt.AddMinutes(-1), offering.ClassroomAvailableFromUtc);
        Assert.Equal("classroom.invalid_availability", Assert.Throws<Chess.Domain.Common.DomainException>(() => offering.ConfigureClassroom(OfferingClassroomMode.Free, offering.EndsAtUtc)).Code);
    }

    [Fact]
    public void ConfigureClassroom_Scheduled_ClearsFreeAvailability()
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Oferta", null, startsAt, startsAt.AddDays(30), 0m, 4, 0, null);
        offering.ConfigureClassroom(OfferingClassroomMode.Free, startsAt);

        offering.ConfigureClassroom(OfferingClassroomMode.Scheduled, null);

        Assert.Equal(OfferingClassroomMode.Scheduled, offering.ClassroomMode);
        Assert.Null(offering.ClassroomAvailableFromUtc);
    }

    private static CourseOffering CreateOffering() => CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Oferta", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(30), 0m, 4, 0, null);
}
