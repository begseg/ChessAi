using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface ITournamentOperationalReadinessService
{
    Task<TournamentOperationalReadinessDto> GetAsync(CancellationToken cancellationToken);
}
