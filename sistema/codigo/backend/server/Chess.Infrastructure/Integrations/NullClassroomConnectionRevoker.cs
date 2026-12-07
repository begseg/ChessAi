using Chess.Application.Abstractions;

namespace Chess.Infrastructure.Integrations;

internal sealed class NullClassroomConnectionRevoker : IClassroomConnectionRevoker
{
    public Task RevokeUserClassroomAccessAsync(Guid userId, CancellationToken cancellationToken) => Task.CompletedTask;
}
