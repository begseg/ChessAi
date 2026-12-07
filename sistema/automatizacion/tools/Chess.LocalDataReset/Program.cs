using System.Data.Common;
using System.Text.Json;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

const string confirmation = "--confirm-local-data-reset";
var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
if (apply && !args.Contains(confirmation, StringComparer.OrdinalIgnoreCase))
    throw new InvalidOperationException($"Applying a reset requires {confirmation}.");

var secretsFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "UserSecrets", "80bc60be-1dcb-4a2a-8c89-bcfe648fc95d", "secrets.json");
var configuration = new ConfigurationBuilder()
    .AddJsonFile(secretsFile, optional: false)
    .Build();
var connectionString = configuration.GetConnectionString("ChessDatabase")
    ?? throw new InvalidOperationException("ConnectionStrings:ChessDatabase is required in local user-secrets.");
var connection = new DbConnectionStringBuilder { ConnectionString = connectionString };
var catalog = connection.TryGetValue("Initial Catalog", out var initialCatalog) ? initialCatalog : connection.TryGetValue("Database", out var database) ? database : null;
if (!string.Equals(catalog?.ToString(), "chess_local", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("This reset utility only accepts chess_local.");

var options = new DbContextOptionsBuilder<ChessDbContext>().UseSqlServer(connectionString).Options;
await using var db = new ChessDbContext(options);
if (args.Contains("--references", StringComparer.OrdinalIgnoreCase))
{
    await using var databaseConnection = db.Database.GetDbConnection();
    await databaseConnection.OpenAsync();
    await using var command = databaseConnection.CreateCommand();
    command.CommandText = """
        SELECT SCHEMA_NAME(child.schema_id), child.name, childColumn.name
        FROM sys.foreign_keys fk
        INNER JOIN sys.tables child ON child.object_id = fk.parent_object_id
        INNER JOIN sys.tables parent ON parent.object_id = fk.referenced_object_id
        INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns childColumn ON childColumn.object_id = child.object_id AND childColumn.column_id = fkc.parent_column_id
        WHERE SCHEMA_NAME(parent.schema_id) = 'identity' AND parent.name = 'Users'
        ORDER BY 1, 2, 3;
        """;
    await using var reader = await command.ExecuteReaderAsync();
    var references = new List<string>();
    while (await reader.ReadAsync()) references.Add($"{reader.GetString(0)}.{reader.GetString(1)}.{reader.GetString(2)}");
    Console.WriteLine(JsonSerializer.Serialize(new { database = "chess_local", userReferences = references }));
    return;
}
var before = await ResetSql.SnapshotAsync(db);
if (!apply)
{
    Console.WriteLine(JsonSerializer.Serialize(new { database = "chess_local", mode = "preview", before, applyHint = $"Use --apply {confirmation} only after reviewing this output." }));
    return;
}

await using var transaction = await db.Database.BeginTransactionAsync();
try
{
    // All SQL below is fixed, scoped to academy/test-account data, and runs only after
    // the chess_local guard and explicit confirmation above.
    foreach (var statement in ResetSql.AcademyDeleteStatements) await db.Database.ExecuteSqlRawAsync(statement);
    foreach (var statement in ResetSql.TestUserDeleteStatements) await db.Database.ExecuteSqlRawAsync(statement);
    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}

var after = await ResetSql.SnapshotAsync(db);
Console.WriteLine(JsonSerializer.Serialize(new { database = "chess_local", mode = "applied", before, after }));

internal static class ResetSql
{
public static readonly string[] AcademyDeleteStatements =
[
    "DELETE score FROM [classroom].[ClassroomAssignmentAttemptRubricScores] score INNER JOIN [classroom].[ClassroomAssignmentAttempts] attempt ON attempt.[Id] = score.[ClassroomAssignmentAttemptId] INNER JOIN [classroom].[ClassroomAssignments] assignment ON assignment.[Id] = attempt.[ClassroomAssignmentId] INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = assignment.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE progress FROM [classroom].[ClassroomAssignmentProgresses] progress INNER JOIN [classroom].[ClassroomAssignments] assignment ON assignment.[Id] = progress.[ClassroomAssignmentId] INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = assignment.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE attempt FROM [classroom].[ClassroomAssignmentAttempts] attempt INNER JOIN [classroom].[ClassroomAssignments] assignment ON assignment.[Id] = attempt.[ClassroomAssignmentId] INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = assignment.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE criterion FROM [classroom].[ClassroomAssignmentRubricCriteria] criterion INNER JOIN [classroom].[ClassroomAssignments] assignment ON assignment.[Id] = criterion.[ClassroomAssignmentId] INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = assignment.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE assignment FROM [classroom].[ClassroomAssignments] assignment INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = assignment.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE chunk FROM [classroom].[ClassroomRecordingChunks] chunk INNER JOIN [classroom].[ClassroomRecordings] recording ON recording.[Id] = chunk.[ClassroomRecordingId] INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = recording.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE recording FROM [classroom].[ClassroomRecordings] recording INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = recording.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE annotation FROM [classroom].[ClassroomBoardAnnotations] annotation INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = annotation.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE attendance FROM [classroom].[ClassroomAttendances] attendance INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = attendance.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE message FROM [classroom].[ClassroomMessages] message INNER JOIN [classroom].[ClassroomSessions] session ON session.[Id] = message.[ClassroomSessionId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE session FROM [classroom].[ClassroomSessions] session INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = session.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE payment FROM [payment].[EnrollmentPayments] payment INNER JOIN [academy].[Enrollments] enrollment ON enrollment.[Id] = payment.[EnrollmentId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = enrollment.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE subscription FROM [payment].[EnrollmentSubscriptions] subscription INNER JOIN [academy].[Enrollments] enrollment ON enrollment.[Id] = subscription.[EnrollmentId] INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = enrollment.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE enrollment FROM [academy].[Enrollments] enrollment INNER JOIN [academy].[CourseOfferings] offering ON offering.[Id] = enrollment.[OfferingId] INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE offering FROM [academy].[CourseOfferings] offering INNER JOIN [academy].[Courses] course ON course.[Id] = offering.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE progress FROM [learning].[ContentProgresses] progress INNER JOIN [academy].[CourseSheets] sheet ON sheet.[Id] = progress.[CourseSheetId] INNER JOIN [academy].[CourseActivities] activity ON activity.[Id] = sheet.[ActivityId] INNER JOIN [academy].[CourseCategories] category ON category.[Id] = activity.[CategoryId] INNER JOIN [academy].[CourseModules] module ON module.[Id] = category.[ModuleId] INNER JOIN [academy].[Courses] course ON course.[Id] = module.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE sheet FROM [academy].[CourseSheets] sheet INNER JOIN [academy].[CourseActivities] activity ON activity.[Id] = sheet.[ActivityId] INNER JOIN [academy].[CourseCategories] category ON category.[Id] = activity.[CategoryId] INNER JOIN [academy].[CourseModules] module ON module.[Id] = category.[ModuleId] INNER JOIN [academy].[Courses] course ON course.[Id] = module.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE activity FROM [academy].[CourseActivities] activity INNER JOIN [academy].[CourseCategories] category ON category.[Id] = activity.[CategoryId] INNER JOIN [academy].[CourseModules] module ON module.[Id] = category.[ModuleId] INNER JOIN [academy].[Courses] course ON course.[Id] = module.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE category FROM [academy].[CourseCategories] category INNER JOIN [academy].[CourseModules] module ON module.[Id] = category.[ModuleId] INNER JOIN [academy].[Courses] course ON course.[Id] = module.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE module FROM [academy].[CourseModules] module INNER JOIN [academy].[Courses] course ON course.[Id] = module.[CourseId] INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE course FROM [academy].[Courses] course INNER JOIN [academy].[Academies] academy ON academy.[Id] = course.[AcademyId]",
    "DELETE FROM [academy].[AcademyContacts]",
    "DELETE FROM [academy].[AcademyPaymentProfiles]",
    "DELETE FROM [academy].[Academies]"
];

public static readonly string[] TestUserDeleteStatements =
[
    // Accounts qualify only when they use a deliberate technical-test prefix.  The cleanup
    // removes the test account's own gameplay/learning records, never catalog configuration.
    "DELETE FROM [audit].[Events] WHERE [ActorUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [competition].[TournamentPairings] WHERE [WhiteUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [BlackUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [competition].[TournamentParticipants] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [game].[GameArbitrationActions] WHERE [AdministratorUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [GameId] IN (SELECT [Id] FROM [game].[Games] WHERE [WhitePlayerId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [BlackPlayerId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%'))",
    "DELETE FROM [game].[GameChallenges] WHERE [ChallengerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [OpponentUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [AdministrativelyCancelledByUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [game].[GameMatchmakingTickets] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [game].[ActiveGameParticipants] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [game].[GameMoves] WHERE [GameId] IN (SELECT [Id] FROM [game].[Games] WHERE [WhitePlayerId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [BlackPlayerId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%'))",
    "DELETE FROM [competition].[RatingChanges] WHERE [GameId] IN (SELECT [Id] FROM [game].[Games] WHERE [WhitePlayerId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [BlackPlayerId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')) OR [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [game].[Games] WHERE [WhitePlayerId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [BlackPlayerId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [study].[StudyGuests] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE variation FROM [study].[StudyVariations] variation INNER JOIN [study].[StudyChapters] chapter ON chapter.[Id] = variation.[StudyChapterId] INNER JOIN [study].[Studies] study ON study.[Id] = chapter.[StudyId] WHERE study.[OwnerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE link FROM [study].[StudyShareLinks] link INNER JOIN [study].[Studies] study ON study.[Id] = link.[StudyId] WHERE study.[OwnerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE guest FROM [study].[StudyGuests] guest INNER JOIN [study].[Studies] study ON study.[Id] = guest.[StudyId] WHERE study.[OwnerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE chapter FROM [study].[StudyChapters] chapter INNER JOIN [study].[Studies] study ON study.[Id] = chapter.[StudyId] WHERE study.[OwnerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [study].[Studies] WHERE [OwnerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [training].[BattleRushAttempts] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE attempt FROM [training].[BattleRushAttempts] attempt INNER JOIN [training].[BattleRushes] rush ON rush.[Id] = attempt.[BattleRushId] WHERE rush.[ChallengerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR rush.[OpponentUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE puzzle FROM [training].[BattleRushPuzzles] puzzle INNER JOIN [training].[BattleRushes] rush ON rush.[Id] = puzzle.[BattleRushId] WHERE rush.[ChallengerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR rush.[OpponentUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [training].[BattleRushes] WHERE [ChallengerUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [OpponentUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [training].[PuzzleAttempts] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE attempt FROM [training].[RushAttempts] attempt INNER JOIN [training].[RushSessions] session ON session.[Id] = attempt.[RushSessionId] WHERE session.[UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE puzzle FROM [training].[RushPuzzles] puzzle INNER JOIN [training].[RushSessions] session ON session.[Id] = puzzle.[RushSessionId] WHERE session.[UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [training].[RushSessions] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [competition].[PlayerRatingContexts] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [competition].[RatingChanges] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [competition].[PlayerRatings] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [identity].[UserChallengeBlocks] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [BlockedUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [identity].[UserFriends] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%') OR [FriendUserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [identity].[RefreshSessions] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [identity].[PasswordResetRequests] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [identity].[EmailVerificationRequests] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [identity].[UserRoles] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [identity].[UserPreferences] WHERE [UserId] IN (SELECT [Id] FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%')",
    "DELETE FROM [identity].[Users] WHERE LOWER([Email]) LIKE 'qa-%' OR LOWER([Email]) LIKE 'e2e-%' OR LOWER([Email]) LIKE 'smoke-%'"
];

public static async Task<object> SnapshotAsync(ChessDbContext db) => new
{
    academies = await db.Academies.CountAsync(),
    courses = await db.AcademyCourses.CountAsync(),
    offerings = await db.CourseOfferings.CountAsync(),
    enrollments = await db.Enrollments.CountAsync(),
    enrollmentPayments = await db.EnrollmentPayments.CountAsync(),
    enrollmentSubscriptions = await db.EnrollmentSubscriptions.CountAsync(),
    classroomSessions = await db.ClassroomSessions.CountAsync(),
    testUsers = await db.Users.CountAsync(user => user.Email.StartsWith("qa-") || user.Email.StartsWith("e2e-") || user.Email.StartsWith("smoke-"))
};
}
