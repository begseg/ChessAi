using Chess.Domain.Common;

namespace Chess.Domain.Backoffice;

public sealed class TournamentConfigurationProfile
{
    private TournamentConfigurationProfile() { }

    public Guid TournamentId { get; private set; }
    public Guid? TrainerUserId { get; private set; }
    public string EvaluationType { get; private set; } = TournamentEvaluationTypes.Evaluated;
    public Guid? InitialPositionId { get; private set; }
    public decimal ManualDurationMinutes { get; private set; } = 10m;
    public decimal ManualIncrement { get; private set; } = 1m;

    public static TournamentConfigurationProfile Create(Guid tournamentId, Guid? trainerUserId, string? evaluationType, Guid? initialPositionId, decimal manualDurationMinutes, decimal manualIncrement)
    {
        if (tournamentId == Guid.Empty) throw new DomainException("tournament.required", "Tournament is required.");
        var profile = new TournamentConfigurationProfile { TournamentId = tournamentId };
        profile.Update(trainerUserId, evaluationType, initialPositionId, manualDurationMinutes, manualIncrement);
        return profile;
    }

    public void Update(Guid? trainerUserId, string? evaluationType, Guid? initialPositionId, decimal manualDurationMinutes, decimal manualIncrement)
    {
        if (trainerUserId == Guid.Empty || initialPositionId == Guid.Empty)
            throw new DomainException("tournament.invalid_legacy_configuration", "Tournament references cannot be empty identifiers.");
        if (manualDurationMinutes <= 0 || manualDurationMinutes > 1440 || manualIncrement < 0 || manualIncrement > 600)
            throw new DomainException("tournament.invalid_manual_time", "Manual duration or increment is outside the supported range.");
        TrainerUserId = trainerUserId;
        EvaluationType = TournamentEvaluationTypes.Normalize(evaluationType);
        InitialPositionId = initialPositionId;
        ManualDurationMinutes = manualDurationMinutes;
        ManualIncrement = manualIncrement;
    }
}

public static class TournamentEvaluationTypes
{
    public const string Evaluated = "Evaluated";
    public const string NotEvaluated = "NotEvaluated";

    public static string Normalize(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" or "evaluated" or "evaluada" => Evaluated,
        "notevaluated" or "noevaluated" or "no evaluada" => NotEvaluated,
        _ => throw new DomainException("tournament.invalid_evaluation_type", "Evaluation type must be Evaluated or NotEvaluated.")
    };
}

public static class TournamentLegacyStatuses
{
    public static string From(TournamentStatus status) => status switch
    {
        TournamentStatus.Draft or TournamentStatus.Scheduled => "Pendiente",
        TournamentStatus.Running => "En progreso",
        TournamentStatus.Finished => "Finalizado",
        TournamentStatus.Cancelled => "Cancelado",
        _ => throw new DomainException("tournament.invalid_status", "Tournament status has no legacy equivalent.")
    };
}
