using System.Globalization;

namespace Chess.Domain.Academy;

public sealed record ClassroomExerciseCompletionScore(bool IsCompleted, decimal Score, DateTimeOffset? FinishedAtUtc);
public sealed record ClassroomExerciseParticipantScore(Guid StudentUserId, string StudentName, IReadOnlyCollection<ClassroomExerciseCompletionScore> Exercises);
public sealed record ClassroomExerciseRankingEntry(Guid StudentUserId, string StudentName, int ExerciseCount, decimal Score, int Rank, DateTimeOffset? LastFinishedAtUtc);

public static class ClassroomExerciseRanking
{
    public static IReadOnlyCollection<ClassroomExerciseRankingEntry> Calculate(IEnumerable<ClassroomExerciseParticipantScore> participants)
    {
        var comparer = StringComparer.Create(CultureInfo.GetCultureInfo("es-PE"), true);
        var ordered = participants.Select(participant =>
        {
            var completed = participant.Exercises.Where(exercise => exercise.IsCompleted).ToArray();
            return new
            {
                participant.StudentUserId,
                participant.StudentName,
                ExerciseCount = completed.Length,
                Score = completed.Sum(exercise => exercise.Score),
                LastFinishedAtUtc = completed.Max(exercise => exercise.FinishedAtUtc)
            };
        }).OrderByDescending(item => item.Score)
          .ThenByDescending(item => item.ExerciseCount)
          .ThenBy(item => item.LastFinishedAtUtc ?? DateTimeOffset.MaxValue)
          .ThenBy(item => item.StudentName, comparer)
          .ToArray();
        return ordered.Select((item, index) => new ClassroomExerciseRankingEntry(item.StudentUserId, item.StudentName, item.ExerciseCount, item.Score, index + 1, item.LastFinishedAtUtc)).ToArray();
    }
}
