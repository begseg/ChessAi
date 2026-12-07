namespace Chess.Application.Abstractions;

public interface ITournamentSchedulingService
{
    Task<int> StartDueAsync(CancellationToken cancellationToken);
}
