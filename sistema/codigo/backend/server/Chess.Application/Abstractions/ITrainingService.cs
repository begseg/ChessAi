using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface ITrainingService
{
    Task<IReadOnlyCollection<TrainingPuzzleDto>> ListPuzzlesAsync(Guid userId, Guid? topicId, string? mode, string? difficulty, CancellationToken ct);
    Task<IReadOnlyCollection<TrainingTopicDto>> ListTopicsAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyCollection<TrainingDifficultyCountDto>> GetPuzzleDifficultyCountsAsync(Guid userId, Guid? topicId, CancellationToken ct);
    Task<TrainingProgressDto> GetProgressAsync(Guid userId, CancellationToken ct);
    Task<TrainingPuzzleAttemptDto> SubmitAttemptAsync(Guid puzzleId, SubmitTrainingPuzzleAttemptRequest request, Guid userId, CancellationToken ct);
    Task<TrainingPuzzleStepDto> ValidatePuzzleStepAsync(Guid puzzleId, ValidateTrainingPuzzleStepRequest request, Guid userId, CancellationToken ct);
    Task<BattleRushConfigurationDto?> GetBattleRushConfigurationAsync(CancellationToken ct);
    Task<BattleRushConfigurationDto> SaveBattleRushConfigurationAsync(SaveBattleRushConfigurationRequest request, CancellationToken ct);
    Task<IReadOnlyCollection<AdminBattleRushDto>> ListBattlesForAdministrationAsync(CancellationToken ct);
    Task<AdminBattleRushDto> CancelBattleForAdministrationAsync(Guid battleId, CancellationToken ct);
    Task<IReadOnlyCollection<BattleRushDto>> ListBattlesAsync(Guid userId, CancellationToken ct);
    Task<BattleRushDto> CreateBattleAsync(CreateBattleRushRequest request, Guid userId, CancellationToken ct);
    Task<BattleRushDto> AcceptBattleAsync(Guid battleId, Guid userId, CancellationToken ct);
    Task<BattleRushDto> CancelBattleAsync(Guid battleId, Guid userId, CancellationToken ct);
    Task<BattleRushAttemptResultDto> SubmitBattleAttemptAsync(Guid battleId, SubmitBattleRushAttemptRequest request, Guid userId, CancellationToken ct);
    Task<int> ExpireBattlesAsync(CancellationToken ct);
    Task<IReadOnlyCollection<RushDto>> ListRushesAsync(Guid userId, CancellationToken ct);
    Task<RushRecordDto?> GetRushRecordAsync(Guid userId, CancellationToken ct);
    Task<RushDto> CreateRushAsync(CreateRushRequest request, Guid userId, CancellationToken ct);
    Task<RushAttemptResultDto> SubmitRushAttemptAsync(Guid rushId, SubmitRushAttemptRequest request, Guid userId, CancellationToken ct);
    Task<int> ExpireRushesAsync(CancellationToken ct);
}
