using Chess.Domain.Backoffice;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Backoffice;

public sealed class TournamentConfigurationProfileTests
{
    [Fact]
    public void Profile_PreservesTrainerEvaluationPositionAndManualTiming()
    {
        var trainerId = Guid.NewGuid();
        var positionId = Guid.NewGuid();

        var profile = TournamentConfigurationProfile.Create(Guid.NewGuid(), trainerId, "No evaluada", positionId, 12.5m, 2.25m);

        Assert.Equal(trainerId, profile.TrainerUserId);
        Assert.Equal(TournamentEvaluationTypes.NotEvaluated, profile.EvaluationType);
        Assert.Equal(positionId, profile.InitialPositionId);
        Assert.Equal(12.5m, profile.ManualDurationMinutes);
        Assert.Equal(2.25m, profile.ManualIncrement);
    }

    [Fact]
    public void Profile_RejectsUnknownEvaluationAndInvalidManualTiming()
    {
        Assert.Equal("tournament.invalid_evaluation_type", Assert.Throws<DomainException>(() =>
            TournamentConfigurationProfile.Create(Guid.NewGuid(), null, "Pendiente", null, 10m, 1m)).Code);
        Assert.Equal("tournament.invalid_manual_time", Assert.Throws<DomainException>(() =>
            TournamentConfigurationProfile.Create(Guid.NewGuid(), null, "Evaluada", null, 0m, 1m)).Code);
    }

    [Theory]
    [InlineData(TournamentStatus.Draft, "Pendiente")]
    [InlineData(TournamentStatus.Scheduled, "Pendiente")]
    [InlineData(TournamentStatus.Running, "En progreso")]
    [InlineData(TournamentStatus.Finished, "Finalizado")]
    [InlineData(TournamentStatus.Cancelled, "Cancelado")]
    public void LegacyStatusMapping_IsExplicit(TournamentStatus status, string expected)
    {
        Assert.Equal(expected, TournamentLegacyStatuses.From(status));
    }
}
