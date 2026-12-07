using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface INotificationService
{
    Task<IReadOnlyCollection<UserNotificationDto>> ListMineAsync(Guid userId, CancellationToken ct);
    Task MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct);
}
