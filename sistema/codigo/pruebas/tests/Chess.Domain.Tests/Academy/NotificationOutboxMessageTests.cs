using Chess.Domain.Academy;

namespace Chess.Domain.Tests.Academy;

public sealed class NotificationOutboxMessageTests
{
    [Fact]
    public void PublicTargetPath_ProjectsOnlyKnownInternalNotificationRoutes()
    {
        var now = DateTimeOffset.UtcNow;
        var gameId = Guid.NewGuid();
        var enrollmentId = Guid.NewGuid();

        Assert.Equal("/academias", UserNotification.Create(Guid.NewGuid(), "classroom.open", "Aula", "Disponible", "/academias", now).PublicTargetPath);
        Assert.Equal($"/academias/aula/{enrollmentId}", UserNotification.Create(Guid.NewGuid(), "classroom.open", "Aula", "Disponible", $"/academias/aula/{enrollmentId}", now).PublicTargetPath);
        Assert.Equal($"/jugar/partidas/{gameId}", UserNotification.Create(Guid.NewGuid(), "game.matched", "Partida", "Lista", $"/jugar/partidas/{gameId}", now).PublicTargetPath);
        Assert.Null(UserNotification.Create(Guid.NewGuid(), "historic", "Histórica", "Ruta no confiable", "https://untrusted.example/next", now).PublicTargetPath);
        Assert.Null(UserNotification.Create(Guid.NewGuid(), "historic", "Histórica", "Ruta no confiable", "/jugar/partidas/not-a-guid", now).PublicTargetPath);
        Assert.Null(UserNotification.Create(Guid.NewGuid(), "historic", "Histórica", "Ruta no confiable", "/academias/aula/not-a-guid", now).PublicTargetPath);
        Assert.Null(UserNotification.Create(Guid.NewGuid(), "historic", "Histórica", "Ruta no confiable", $"/academias/aula/{enrollmentId}/extra", now).PublicTargetPath);
    }

    [Fact]
    public void DeliveryFailureThenSuccess_PreservesRetryAudit()
    {
        var now = DateTimeOffset.UtcNow;
        var notification = UserNotification.Create(Guid.NewGuid(), "classroom.open", "Aula", "Disponible", "/academias", now);
        var message = NotificationOutboxMessage.Create(notification, now);

        var firstLease = Guid.NewGuid();
        Assert.True(message.TryAcquireDispatchLease(firstLease, now, TimeSpan.FromMinutes(1)));
        message.MarkFailed(firstLease, "temporary transport failure", now.AddSeconds(5));
        var secondLease = Guid.NewGuid();
        Assert.False(message.TryAcquireDispatchLease(secondLease, now.AddSeconds(1), TimeSpan.FromMinutes(1)));
        Assert.True(message.TryAcquireDispatchLease(secondLease, now.AddSeconds(5), TimeSpan.FromMinutes(1)));
        message.MarkDelivered(secondLease, now.AddSeconds(6));

        Assert.Equal(1, message.AttemptCount);
        Assert.NotNull(message.DeliveredAtUtc);
        Assert.Null(message.LastError);
    }

    [Fact]
    public void DispatchLease_ExcludesAnotherWorkerUntilItExpires()
    {
        var now = DateTimeOffset.UtcNow;
        var notification = UserNotification.Create(Guid.NewGuid(), "classroom.open", "Aula", "Disponible", "/academias", now);
        var message = NotificationOutboxMessage.Create(notification, now);
        var owner = Guid.NewGuid();

        Assert.True(message.TryAcquireDispatchLease(owner, now, TimeSpan.FromMinutes(1)));
        Assert.False(message.TryAcquireDispatchLease(Guid.NewGuid(), now.AddSeconds(30), TimeSpan.FromMinutes(1)));
        Assert.True(message.TryAcquireDispatchLease(Guid.NewGuid(), now.AddMinutes(1), TimeSpan.FromMinutes(1)));
        Assert.Throws<Chess.Domain.Common.DomainException>(() => message.MarkDelivered(owner, now.AddMinutes(1)));
    }
}
