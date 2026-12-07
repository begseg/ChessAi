using Chess.Domain.Training;

namespace Chess.Domain.Backoffice;

public enum PublicationStatus { Draft, Active, Archived }
public enum StudyVisibility { Private, Unlisted, Public }
public enum StudyGuestRole { Reader, Editor }
public enum TournamentStatus { Draft, Scheduled, Running, Finished, Cancelled }

public abstract class ManagedEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public string Code { get; protected set; } = string.Empty;
    public string Name { get; protected set; } = string.Empty;
    public string Description { get; protected set; } = string.Empty;
    public PublicationStatus Status { get; protected set; } = PublicationStatus.Draft;
    public DateTimeOffset CreatedAtUtc { get; protected set; }
    public DateTimeOffset UpdatedAtUtc { get; protected set; }
    protected void SetIdentity(string code, string name, string? description, PublicationStatus status, DateTimeOffset now)
    { Code = Required(code, 80); Name = Required(name, 160); Description = (description ?? string.Empty).Trim(); Status = status; UpdatedAtUtc = now; }
    public void UpdateGeneral(string code, string name, string? description, PublicationStatus status, DateTimeOffset now) => SetIdentity(code, name, description, status, now);
    public static string Required(string? value, int max) { var normalized=(value ?? string.Empty).Trim(); if(normalized.Length < 2 || normalized.Length > max) throw new Common.DomainException("backoffice.invalid_text", "A valid value is required."); return normalized; }
}

public sealed class BotCategory : ManagedEntity { private BotCategory() { } public string? ImageUrl { get; private set; } public int SortOrder { get; private set; } public static BotCategory Create(string c,string n,string? d,string? image,int order,PublicationStatus s,DateTimeOffset now) { var x=new BotCategory { CreatedAtUtc=now }; x.SetIdentity(c,n,d,s,now); x.ImageUrl=image; x.SortOrder=order; return x; } public void UpdateSortOrder(int sortOrder) { if (sortOrder < 0) throw new Common.DomainException("backoffice.invalid_sort_order", "Sort order cannot be negative."); SortOrder=sortOrder; } public void UpdateImage(string? imageUrl) => ImageUrl=string.IsNullOrWhiteSpace(imageUrl)?null:imageUrl.Trim(); }
// Game setup catalogs replace the legacy XML tables FENPosicion, PARModalidad,
// PARRitmo and PARVariante. Position is intentionally metadata only: the legacy
// table had no FEN column, so custom FEN remains a separately validated command.
public sealed class GamePositionCatalog : ManagedEntity { private GamePositionCatalog() { } public static GamePositionCatalog Create(string c, string n, string? d, PublicationStatus s, DateTimeOffset now) { var x = new GamePositionCatalog { CreatedAtUtc = now }; x.SetIdentity(c, n, d, s, now); return x; } }
public sealed class GameModeCatalog : ManagedEntity { private GameModeCatalog() { } public static GameModeCatalog Create(string c, string n, string? d, PublicationStatus s, DateTimeOffset now) { var x = new GameModeCatalog { CreatedAtUtc = now }; x.SetIdentity(c, n, d, s, now); return x; } }
public sealed class GameTimeControlCatalog
{
    private GameTimeControlCatalog() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ModeId { get; private set; }
    public int InitialMinutes { get; private set; } public int IncrementSeconds { get; private set; }
    public PublicationStatus Status { get; private set; } public DateTimeOffset CreatedAtUtc { get; private set; } public DateTimeOffset UpdatedAtUtc { get; private set; }
    public static GameTimeControlCatalog Create(Guid modeId, int minutes, int increment, PublicationStatus status, DateTimeOffset now) { var x = new GameTimeControlCatalog { ModeId = modeId, CreatedAtUtc = now }; x.Update(minutes, increment, status, now); return x; }
    public void Update(int minutes, int increment, PublicationStatus status, DateTimeOffset now) { if (ModeId == Guid.Empty || minutes is < 1 or > 600 || increment is < 0 or > 59) throw new Common.DomainException("game_configuration.invalid_time_control", "Time control must use 1-600 minutes and 0-59 increment seconds."); InitialMinutes = minutes; IncrementSeconds = increment; Status = status; UpdatedAtUtc = now; }
}
public sealed class GameVariantCatalog : ManagedEntity { private GameVariantCatalog() { } public static GameVariantCatalog Create(string c, string n, string? d, PublicationStatus s, DateTimeOffset now) { var x = new GameVariantCatalog { CreatedAtUtc = now }; x.SetIdentity(c, n, d, s, now); return x; } }
public sealed class BotProfile : ManagedEntity { private BotProfile() { } public Guid CategoryId { get; private set; } public string? ImageUrl { get; private set; } public int Difficulty { get; private set; } public int Rating { get; private set; } public string EngineConfiguration { get; private set; } = string.Empty; public decimal MinThinkTimeSeconds { get; private set; } public decimal MaxThinkTimeSeconds { get; private set; } public static BotProfile Create(Guid categoryId,string c,string n,string? d,int difficulty,int rating,string engine,decimal min,decimal max,PublicationStatus s,DateTimeOffset now) { var normalizedEngine=Required(engine,1000); if(categoryId==Guid.Empty || difficulty is < 1 or > 20 || rating is < 0 or > 4000 || min < 0 || max < min || max > 120 || normalizedEngine.Any(character => !(char.IsLetterOrDigit(character) || character is ' ' or ':' or ',' or '-' or '_' or '.'))) throw new Common.DomainException("bot.invalid_configuration","Bot configuration is invalid."); var x=new BotProfile { CategoryId=categoryId, Difficulty=difficulty, Rating=rating, EngineConfiguration=normalizedEngine, MinThinkTimeSeconds=min, MaxThinkTimeSeconds=max, CreatedAtUtc=now }; x.SetIdentity(c,n,d,s,now); return x; } public void UpdateConfiguration(int difficulty, int rating, string engine, decimal min, decimal max) { var updated = Create(CategoryId, Code, Name, Description, difficulty, rating, engine, min, max, Status, CreatedAtUtc); Difficulty = updated.Difficulty; Rating = updated.Rating; EngineConfiguration = updated.EngineConfiguration; MinThinkTimeSeconds = updated.MinThinkTimeSeconds; MaxThinkTimeSeconds = updated.MaxThinkTimeSeconds; } public void UpdateImage(string? imageUrl) => ImageUrl=string.IsNullOrWhiteSpace(imageUrl)?null:imageUrl.Trim(); }
public sealed class PuzzleTopic : ManagedEntity { private PuzzleTopic() { } public string? IconUrl { get; private set; } public int SortOrder { get; private set; } public static PuzzleTopic Create(string c,string n,string? d,int order,PublicationStatus s,DateTimeOffset now) { var x=new PuzzleTopic { CreatedAtUtc=now, SortOrder=order }; x.SetIdentity(c,n,d,s,now); return x; } public void UpdateSortOrder(int sortOrder) { if (sortOrder < 0) throw new Common.DomainException("backoffice.invalid_sort_order", "Sort order cannot be negative."); SortOrder=sortOrder; } public void UpdateIcon(string? iconUrl) => IconUrl=string.IsNullOrWhiteSpace(iconUrl)?null:iconUrl.Trim(); }
public sealed class Puzzle : ManagedEntity { private Puzzle() { } public Guid TopicId { get; private set; } public int SortOrder { get; private set; } public int MaximumAttempts { get; private set; } = 3; public string? Fen { get; private set; } public string Pgn { get; private set; } = string.Empty; public string InitialMove { get; private set; } = string.Empty; public string FinalMove { get; private set; } = string.Empty; public string? SolutionMoves { get; private set; } public string Mode { get; private set; } = string.Empty; public BattleRushDifficulty Difficulty { get; private set; } = BattleRushDifficulty.Normal; public string Hint { get; private set; } = string.Empty; public static Puzzle Create(Guid topicId,string c,string n,string? d,int order,string? fen,string pgn,string initial,string final,string? solutionMoves,string mode,string? hint,PublicationStatus s,DateTimeOffset now, int maximumAttempts = 3, BattleRushDifficulty difficulty = BattleRushDifficulty.Normal) { if(topicId==Guid.Empty) throw new Common.DomainException("puzzle.topic_required","A puzzle topic is required."); var x=new Puzzle { TopicId=topicId,CreatedAtUtc=now }; x.UpdateConfiguration(order,fen,pgn,initial,final,solutionMoves,mode,hint, maximumAttempts, difficulty); x.SetIdentity(c,n,d,s,now); return x; } public void UpdateConfiguration(int order,string? fen,string pgn,string initial,string final,string? solutionMoves,string mode,string? hint, int maximumAttempts = 3, BattleRushDifficulty difficulty = BattleRushDifficulty.Normal) { if(order<0) throw new Common.DomainException("puzzle.invalid_order","Puzzle order cannot be negative."); if(maximumAttempts is < 1 or > 20) throw new Common.DomainException("puzzle.invalid_attempt_limit","Puzzle attempts must be between 1 and 20."); if (!Enum.IsDefined(difficulty)) throw new Common.DomainException("puzzle.invalid_difficulty", "Puzzle difficulty is invalid."); var normalizedFen=(fen??string.Empty).Trim(); var normalizedPgn=(pgn??string.Empty).Trim(); var normalizedInitial=(initial??string.Empty).Trim(); var normalizedSolution=(solutionMoves??string.Empty).Trim(); if(normalizedFen.Length>500) throw new Common.DomainException("puzzle.invalid_fen","Puzzle FEN is too long."); if(normalizedPgn.Length>20000) throw new Common.DomainException("puzzle.invalid_pgn","Puzzle PGN is too long."); if(normalizedInitial.Length>50) throw new Common.DomainException("puzzle.invalid_initial_move","Puzzle initial move is too long."); if(normalizedSolution.Length>2000) throw new Common.DomainException("puzzle.invalid_solution","Puzzle solution is too long."); if(normalizedPgn.Length==0 && normalizedInitial.Length==0 && normalizedSolution.Length==0) throw new Common.DomainException("puzzle.sequence_required","Puzzle move data is required."); SortOrder=order; MaximumAttempts=maximumAttempts; Fen=normalizedFen.Length==0?null:normalizedFen; Pgn=normalizedPgn; InitialMove=normalizedInitial; FinalMove=Required(final,50); SolutionMoves=normalizedSolution.Length==0?null:normalizedSolution; Mode=Required(mode,40); Difficulty=difficulty; Hint=(hint??string.Empty).Trim(); } }
public sealed class LessonCategory : ManagedEntity { private LessonCategory() { } public string? IconUrl { get; private set; } public string? AudioUrl { get; private set; } public int SortOrder { get; private set; } public static LessonCategory Create(string c,string n,string? d,int order,PublicationStatus s,DateTimeOffset now) { var x=new LessonCategory { SortOrder=order,CreatedAtUtc=now }; x.SetIdentity(c,n,d,s,now); return x; } public void UpdateSortOrder(int sortOrder) { if (sortOrder < 0) throw new Common.DomainException("backoffice.invalid_sort_order", "Sort order cannot be negative."); SortOrder=sortOrder; } public void UpdateMedia(string? iconUrl, string? audioUrl) { IconUrl=string.IsNullOrWhiteSpace(iconUrl)?null:iconUrl.Trim(); AudioUrl=string.IsNullOrWhiteSpace(audioUrl)?null:audioUrl.Trim(); } }
public sealed class Lesson : ManagedEntity { private Lesson() { } public Guid CategoryId { get; private set; } public int MaximumMoves { get; private set; } public string Fen { get; private set; } = string.Empty; public static Lesson Create(Guid categoryId,string c,string n,string? d,int maximumMoves,string fen,PublicationStatus s,DateTimeOffset now) { if(categoryId==Guid.Empty || maximumMoves<1) throw new Common.DomainException("lesson.invalid_configuration","Lesson configuration is invalid."); var x=new Lesson { CategoryId=categoryId,MaximumMoves=maximumMoves,Fen=Required(fen,500),CreatedAtUtc=now }; x.SetIdentity(c,n,d,s,now); return x; } public void UpdateConfiguration(int maximumMoves, string fen) { var updated = Create(CategoryId, Code, Name, Description, maximumMoves, fen, Status, CreatedAtUtc); MaximumMoves = updated.MaximumMoves; Fen = updated.Fen; } }
public sealed class Study { private Study() { } public Guid Id { get; private set; }=Guid.NewGuid(); public Guid OwnerUserId { get; private set; } public string Title { get; private set; }=string.Empty; public string Description { get; private set; }=string.Empty; public StudyVisibility Visibility { get; private set; } public PublicationStatus Status { get; private set; } public DateTimeOffset CreatedAtUtc { get; private set; } public static Study Create(Guid owner,string title,string? description,StudyVisibility visibility,PublicationStatus status,DateTimeOffset now) { if(owner==Guid.Empty) throw new Common.DomainException("study.owner_required","Study owner is required."); return new Study { OwnerUserId=owner,Title=ManagedEntity.Required(title,200),Description=(description??string.Empty).Trim(),Visibility=visibility,Status=status,CreatedAtUtc=now }; } public void UpdateGeneral(string title, string? description, PublicationStatus status) { Title=ManagedEntity.Required(title,200); Description=(description??string.Empty).Trim(); Status=status; } public void Update(string title, string? description, StudyVisibility visibility, PublicationStatus status) { UpdateGeneral(title, description, status); Visibility=visibility; } }
public sealed class StudyGuest
{
    private StudyGuest() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StudyId { get; private set; }
    public Guid UserId { get; private set; }
    public bool IsActive { get; private set; }
    public StudyGuestRole Role { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public static StudyGuest Create(Guid studyId, Guid userId, StudyGuestRole role, DateTimeOffset now)
    {
        if (studyId == Guid.Empty || userId == Guid.Empty) throw new Common.DomainException("study_guest.reference_required", "Study and guest are required.");
        return new StudyGuest { StudyId = studyId, UserId = userId, Role = role, IsActive = true, CreatedAtUtc = now };
    }

    public void Revoke(DateTimeOffset now)
    {
        IsActive = false;
        RevokedAtUtc ??= now;
    }

    public void Restore(StudyGuestRole role)
    {
        IsActive = true;
        Role = role;
        RevokedAtUtc = null;
    }
}
public sealed class StudyShareLink
{
    private StudyShareLink() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StudyId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public bool IsActive(DateTimeOffset now) => RevokedAtUtc is null && ExpiresAtUtc > now;
    public static StudyShareLink Create(Guid studyId, string tokenHash, DateTimeOffset expiresAtUtc, DateTimeOffset now)
    {
        if (studyId == Guid.Empty || string.IsNullOrWhiteSpace(tokenHash) || expiresAtUtc <= now) throw new Common.DomainException("study_share_link.invalid", "A valid study share link is required.");
        return new StudyShareLink { StudyId = studyId, TokenHash = tokenHash, ExpiresAtUtc = expiresAtUtc, CreatedAtUtc = now };
    }
    public void Revoke(DateTimeOffset now) => RevokedAtUtc ??= now;
}
public sealed class StudyChapter
{
    private StudyChapter() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StudyId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Fen { get; private set; } = string.Empty;
    public string Pgn { get; private set; } = string.Empty;
    public string Orientation { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }

    public static StudyChapter Create(Guid study, string name, string fen, string pgn, string orientation, int order)
    {
        if (study == Guid.Empty) throw new Common.DomainException("chapter.study_required", "Study is required.");
        var chapter = new StudyChapter { StudyId = study };
        chapter.Update(name, fen, pgn, orientation, order);
        return chapter;
    }

    public void Rename(string name) => Name = ManagedEntity.Required(name, 200);

    public void Update(string name, string fen, string pgn, string orientation, int order)
    {
        var normalizedOrientation = ManagedEntity.Required(orientation, 10).ToLowerInvariant();
        if (normalizedOrientation is not ("white" or "black")) throw new Common.DomainException("chapter.invalid_orientation", "Chapter orientation must be white or black.");
        if (order < 0) throw new Common.DomainException("chapter.invalid_order", "Chapter sort order cannot be negative.");

        Name = ManagedEntity.Required(name, 200);
        Fen = ManagedEntity.Required(fen, 500);
        Pgn = RequiredPgn(pgn);
        Orientation = normalizedOrientation;
        SortOrder = order;
    }

    private static string RequiredPgn(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length == 0 || normalized.Length > 20000)
            throw new Common.DomainException("chapter.invalid_pgn", "Chapter PGN is required and must not exceed 20000 characters.");
        return normalized;
    }
}
public sealed class StudyVariation
{
    private StudyVariation() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StudyChapterId { get; private set; }
    public Guid? ParentVariationId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Fen { get; private set; } = string.Empty;
    public string Pgn { get; private set; } = string.Empty;
    public string Orientation { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }

    public static StudyVariation Create(Guid chapterId, Guid? parentVariationId, string name, string fen, string pgn, string orientation, int sortOrder)
    {
        if (chapterId == Guid.Empty) throw new Common.DomainException("study_variation.chapter_required", "Study chapter is required.");
        var variation = new StudyVariation { StudyChapterId = chapterId, ParentVariationId = parentVariationId };
        variation.Update(name, fen, pgn, orientation, sortOrder);
        return variation;
    }

    public void Update(string name, string fen, string pgn, string orientation, int sortOrder)
    {
        var normalizedOrientation = ManagedEntity.Required(orientation, 10).ToLowerInvariant();
        if (normalizedOrientation is not ("white" or "black")) throw new Common.DomainException("study_variation.invalid_orientation", "Variation orientation must be white or black.");
        if (sortOrder < 0) throw new Common.DomainException("study_variation.invalid_order", "Variation sort order cannot be negative.");
        Name = ManagedEntity.Required(name, 200); Fen = ManagedEntity.Required(fen, 500); Pgn = ManagedEntity.Required(pgn, 20000); Orientation = normalizedOrientation; SortOrder = sortOrder;
    }
      public void Reparent(Guid? parentVariationId)
      {
          if (parentVariationId == Id) throw new Common.DomainException("study_variation.parent_self", "A variation cannot be its own parent.");
          ParentVariationId = parentVariationId;
      }
}
public sealed class Tournament
{
    private Tournament() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset EndsAtUtc { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string GameMode { get; private set; } = string.Empty;
    public string Variant { get; private set; } = string.Empty;
    public string? InitialFen { get; private set; }
    public int InitialSeconds { get; private set; }
    public int IncrementSeconds { get; private set; }
    public int Rounds { get; private set; }
    public decimal MinimumRating { get; private set; }
    public decimal MaximumRating { get; private set; }
    public int MinimumPlayers { get; private set; }
    public int MaximumPlayers { get; private set; }
    public int MinimumGames { get; private set; } = 3;
    public int MinimumStreak { get; private set; } = 1;
    public decimal StreakIncrement { get; private set; } = 0.5m;
    public int MaximumStreak { get; private set; } = 5;
    public TournamentStatus Status { get; private set; }
    public string Visibility { get; private set; } = string.Empty;

    public static Tournament Create(string code, string name, DateTimeOffset starts, DateTimeOffset ends, string type, string mode, string variant, int seconds, int increment, int rounds, decimal minRating, decimal maxRating, int minPlayers, int maxPlayers, string visibility, string? initialFen = null, int minimumGames = 3, int minimumStreak = 1, decimal streakIncrement = 0.5m, int maximumStreak = 5)
    {
        EnsureConfiguration(ends, starts, seconds, increment, rounds, minRating, maxRating, minPlayers, maxPlayers, minimumGames, minimumStreak, streakIncrement, maximumStreak);
        var normalizedVisibility = ManagedEntity.Required(visibility, 20);
        return new Tournament { Code = ManagedEntity.Required(code, 80), Name = ManagedEntity.Required(name, 200), StartsAtUtc = starts, EndsAtUtc = ends, Type = ManagedEntity.Required(type, 30), GameMode = ManagedEntity.Required(mode, 40), Variant = ManagedEntity.Required(variant, 40), InitialFen = NormalizeFen(initialFen), InitialSeconds = seconds, IncrementSeconds = increment, Rounds = rounds, MinimumRating = minRating, MaximumRating = maxRating, MinimumPlayers = minPlayers, MaximumPlayers = maxPlayers, MinimumGames = minimumGames, MinimumStreak = minimumStreak, StreakIncrement = streakIncrement, MaximumStreak = maximumStreak, Visibility = normalizedVisibility, Status = string.Equals(normalizedVisibility, "Public", StringComparison.OrdinalIgnoreCase) ? TournamentStatus.Scheduled : TournamentStatus.Draft };
    }

    public bool IsRegistrationOpen(DateTimeOffset now) => Status is TournamentStatus.Scheduled or TournamentStatus.Running;
    public void Publish()
    {
        if (Status == TournamentStatus.Scheduled) return;
        if (Status != TournamentStatus.Draft) throw new Common.DomainException("tournament.cannot_publish", "Only a draft tournament can be published.");
        Status = TournamentStatus.Scheduled;
    }
    public void Start() { if (Status != TournamentStatus.Scheduled) throw new Common.DomainException("tournament.cannot_start", "Only a scheduled tournament can start."); Status = TournamentStatus.Running; }
    public void Finish() { if (Status != TournamentStatus.Running) throw new Common.DomainException("tournament.cannot_finish", "Only a running tournament can finish."); Status = TournamentStatus.Finished; }
    public void Cancel() { if (Status == TournamentStatus.Cancelled) return; if (Status is not (TournamentStatus.Draft or TournamentStatus.Scheduled)) throw new Common.DomainException("tournament.cannot_cancel", "Only draft or scheduled tournaments can be cancelled."); Status = TournamentStatus.Cancelled; }
    public void UpdateGeneral(string code, string name) { Code = ManagedEntity.Required(code, 80); Name = ManagedEntity.Required(name, 200); }
    public void UpdateConfiguration(DateTimeOffset starts, DateTimeOffset ends, string type, string mode, string variant, int seconds, int increment, int rounds, decimal minRating, decimal maxRating, int minPlayers, int maxPlayers, string visibility, string? initialFen = null, int minimumGames = 3, int minimumStreak = 1, decimal streakIncrement = 0.5m, int maximumStreak = 5)
    {
        if (Status is not (TournamentStatus.Draft or TournamentStatus.Scheduled)) throw new Common.DomainException("tournament.cannot_reconfigure", "Only draft or scheduled tournaments can be reconfigured.");
        EnsureConfiguration(ends, starts, seconds, increment, rounds, minRating, maxRating, minPlayers, maxPlayers, minimumGames, minimumStreak, streakIncrement, maximumStreak);
        StartsAtUtc = starts; EndsAtUtc = ends; Type = ManagedEntity.Required(type, 30); GameMode = ManagedEntity.Required(mode, 40); Variant = ManagedEntity.Required(variant, 40); InitialFen = NormalizeFen(initialFen); InitialSeconds = seconds; IncrementSeconds = increment; Rounds = rounds; MinimumRating = minRating; MaximumRating = maxRating; MinimumPlayers = minPlayers; MaximumPlayers = maxPlayers; MinimumGames = minimumGames; MinimumStreak = minimumStreak; StreakIncrement = streakIncrement; MaximumStreak = maximumStreak; Visibility = ManagedEntity.Required(visibility, 20);
    }
    private static void EnsureConfiguration(DateTimeOffset ends, DateTimeOffset starts, int seconds, int increment, int rounds, decimal minRating, decimal maxRating, int minPlayers, int maxPlayers, int minimumGames, int minimumStreak, decimal streakIncrement, int maximumStreak)
    {
        if (ends <= starts || seconds < 0 || increment < 0 || rounds < 1 || minPlayers < 2 || maxPlayers < minPlayers || maxRating < minRating || minimumGames < 0 || minimumStreak < 1 || maximumStreak < minimumStreak || streakIncrement < 0 || streakIncrement > 100) throw new Common.DomainException("tournament.invalid_configuration", "Tournament configuration is invalid.");
    }
    private static string? NormalizeFen(string? value) { var normalized = (value ?? string.Empty).Trim(); if (normalized.Length > 500) throw new Common.DomainException("tournament.invalid_initial_fen", "Tournament initial FEN is too long."); return normalized.Length == 0 ? null : normalized; }
}
public sealed class TournamentParticipant
{
    private TournamentParticipant() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TournamentId { get; private set; }
    public Guid UserId { get; private set; }
    public int Rank { get; private set; }
    public decimal Score { get; private set; }
    public int Wins { get; private set; }
    public int Losses { get; private set; }
    public int Draws { get; private set; }
    public int Streak { get; private set; }
    public PublicationStatus Status { get; private set; }

    // Tournament lobby presence is participant-scoped. Arena also uses the
    // active-game reference for its continuous matchmaking flow.
    public bool IsInArenaLobby { get; private set; }
    public DateTimeOffset? ArenaLobbyHeartbeatAtUtc { get; private set; }
    public Guid? ActiveArenaGameId { get; private set; }

    public static TournamentParticipant Create(Guid tournamentId, Guid userId)
    {
        if (tournamentId == Guid.Empty || userId == Guid.Empty)
            throw new Common.DomainException("tournament.participant_required", "Tournament and player are required.");
        return new TournamentParticipant { TournamentId = tournamentId, UserId = userId, Status = PublicationStatus.Active };
    }

    public void Withdraw()
    {
        if (Status != PublicationStatus.Active) throw new Common.DomainException("tournament.registration_not_active", "The tournament registration is not active.");
        if (ActiveArenaGameId is not null) throw new Common.DomainException("tournament.arena_game_active", "A player cannot withdraw while an Arena game is active.");
        Status = PublicationStatus.Archived;
        IsInArenaLobby = false;
        ArenaLobbyHeartbeatAtUtc = null;
    }

    public void Reactivate()
    {
        if (Status == PublicationStatus.Active) return;
        if (ActiveArenaGameId is not null) throw new Common.DomainException("tournament.arena_game_active", "A player with an active Arena game cannot reactivate a registration.");
        Status = PublicationStatus.Active;
        IsInArenaLobby = false;
        ArenaLobbyHeartbeatAtUtc = null;
    }

    public void EnterArenaLobby(DateTimeOffset now)
        => EnterTournamentLobby(now);

    public void EnterTournamentLobby(DateTimeOffset now)
    {
        if (Status != PublicationStatus.Active) throw new Common.DomainException("tournament.registration_not_active", "Only active participants can enter a tournament lobby.");
        if (ActiveArenaGameId is not null) throw new Common.DomainException("tournament.arena_game_active", "The player already has an active Arena game.");
        IsInArenaLobby = true;
        ArenaLobbyHeartbeatAtUtc = now;
    }

    public void LeaveArenaLobby()
        => LeaveTournamentLobby();

    public void LeaveTournamentLobby()
    {
        if (ActiveArenaGameId is not null) throw new Common.DomainException("tournament.arena_game_active", "The player already has an active Arena game.");
        IsInArenaLobby = false;
        ArenaLobbyHeartbeatAtUtc = null;
    }

    public void AssignArenaGame(Guid gameId, DateTimeOffset now)
    {
        if (!IsInArenaLobby || ActiveArenaGameId is not null) throw new Common.DomainException("tournament.arena_player_unavailable", "The Arena player is no longer available.");
        ActiveArenaGameId = gameId;
        IsInArenaLobby = false;
        ArenaLobbyHeartbeatAtUtc = now;
    }

    public void CompleteArenaGame(Guid gameId)
    {
        if (ActiveArenaGameId == gameId) ActiveArenaGameId = null;
    }

    public void RecordScore(decimal score)
    {
        if (score == 1m) { Score += 2m; Wins++; Streak++; }
        else if (score == .5m) { Score += 1m; Draws++; Streak = 0; }
        else if (score == 0m) { Losses++; Streak = 0; }
        else throw new Common.DomainException("tournament.invalid_result", "The Swiss tournament result is invalid.");
    }

    public void RecordSwissBye()
    {
        if (Status != PublicationStatus.Active) throw new Common.DomainException("tournament.registration_not_active", "Only active participants can receive a bye.");
        Score += 2m;
    }

    public void RecordArenaResult(decimal pairingScore, int minimumStreak, decimal streakIncrement, int maximumStreak)
    {
        if (Status != PublicationStatus.Active) throw new Common.DomainException("tournament.registration_not_active", "Only active participants can receive a result.");
        if (minimumStreak < 1 || maximumStreak < minimumStreak || streakIncrement < 0m)
            throw new Common.DomainException("tournament.invalid_streak_configuration", "Tournament streak configuration is invalid.");

        if (pairingScore == 1m)
        {
            Streak++;
            var bonus = Streak < 2
                ? 0m
                : Math.Min(maximumStreak, decimal.Round(minimumStreak + ((Streak - 2) * streakIncrement), 0, MidpointRounding.AwayFromZero));
            Score += 2m + bonus;
            Wins++;
            return;
        }

        Streak = 0;
        if (pairingScore == .5m)
        {
            Score += 1m;
            Draws++;
            return;
        }

        Losses++;
    }
}
