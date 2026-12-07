namespace Chess.Domain.Academy;

/// <summary>Durable ownership boundary for a tournament created by an academy.</summary>
public sealed class AcademyTournamentAssignment
{
    private AcademyTournamentAssignment() { }

    public Guid AcademyId { get; private set; }
    public Guid TournamentId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static AcademyTournamentAssignment Create(Guid academyId, Guid tournamentId, DateTimeOffset createdAtUtc)
    {
        if (academyId == Guid.Empty || tournamentId == Guid.Empty)
            throw new Common.DomainException("academy_tournament.invalid_assignment", "Academy and tournament are required.");
        return new AcademyTournamentAssignment { AcademyId = academyId, TournamentId = tournamentId, CreatedAtUtc = createdAtUtc };
    }
}
