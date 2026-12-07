using System.Data;
using System.Security.Cryptography;
using System.Text;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Competition;
using Chess.Domain.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class TournamentService(ChessDbContext db, IClock clock) : ITournamentService
{
    private static readonly TimeSpan TournamentBusinessUtcOffset = TimeSpan.FromHours(-5);

    public async Task<IReadOnlyCollection<PublicTournamentDto>> ListPublicAsync(PublicTournamentSearchQueryDto query, CancellationToken ct)
    {
        var tournamentsQuery = db.Tournaments.AsNoTracking()
            .Where(item => item.Visibility == "Public" && (item.Status == TournamentStatus.Scheduled || item.Status == TournamentStatus.Running || item.Status == TournamentStatus.Finished));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            tournamentsQuery = tournamentsQuery.Where(item => item.Name.Contains(search) || item.Code.Contains(search));
        }
        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            var type = query.Type.Trim();
            tournamentsQuery = tournamentsQuery.Where(item => item.Type == type);
        }
        if (!string.IsNullOrWhiteSpace(query.GameMode))
        {
            var gameMode = query.GameMode.Trim();
            tournamentsQuery = tournamentsQuery.Where(item => item.GameMode == gameMode);
        }
        if (query.StartsOn is { } startsOn)
        {
            var from = new DateTimeOffset(startsOn.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var until = from.AddDays(1);
            tournamentsQuery = tournamentsQuery.Where(item => item.StartsAtUtc >= from && item.StartsAtUtc < until);
        }
        var tournaments = await tournamentsQuery.OrderBy(item => item.StartsAtUtc).ToListAsync(ct);
        var tournamentIds = tournaments.Select(item => item.Id).ToArray();
        var registrations = await db.TournamentParticipants.AsNoTracking()
            .Where(item => tournamentIds.Contains(item.TournamentId))
            .GroupBy(item => item.TournamentId)
            .Select(group => new { TournamentId = group.Key, Count = group.Count() })
            .ToListAsync(ct);
        var counts = registrations.ToDictionary(item => item.TournamentId, item => item.Count);
        return tournaments.Select(item => Map(item, counts.GetValueOrDefault(item.Id))).ToArray();
    }

    public async Task<PublicTournamentDto?> GetPublicAsync(Guid tournamentId, CancellationToken ct)
    {
        var tournament = await db.Tournaments.AsNoTracking().SingleOrDefaultAsync(item => item.Id == tournamentId
            && item.Visibility == "Public"
            && (item.Status == TournamentStatus.Scheduled || item.Status == TournamentStatus.Running || item.Status == TournamentStatus.Finished), ct);
        if (tournament is null) return null;
        var registeredPlayers = await db.TournamentParticipants.AsNoTracking()
            .CountAsync(item => item.TournamentId == tournamentId, ct);
        return Map(tournament, registeredPlayers);
    }

    public async Task<TournamentRegistrationStatusDto> GetRegistrationStatusAsync(Guid tournamentId, Guid userId, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(item => item.Id == userId, ct)
            ?? throw new DomainException("identity.invalid_session", "The authenticated user is no longer active.");
        var tournament = await db.Tournaments.AsNoTracking().SingleOrDefaultAsync(item => item.Id == tournamentId, ct)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        await EnsureCanAccessAsync(tournamentId, userId, ct);
        var participant = await db.TournamentParticipants.AsNoTracking().SingleOrDefaultAsync(item => item.TournamentId == tournamentId && item.UserId == userId, ct);
        var registeredPlayers = await db.TournamentParticipants.AsNoTracking().CountAsync(item => item.TournamentId == tournamentId, ct);
        var rating = await GetTournamentRatingAsync(tournament, userId, ct);
        var completedGames = await CompletedGamesAsync(userId, ct);
        var conflict = participant?.Status == PublicationStatus.Active ? null : await FindSameDayConflictAsync(tournament, userId, ct);
        var reason = !user.IsActive ? "identity.invalid_session"
            : participant?.Status == PublicationStatus.Active ? "tournament.already_registered"
            : !tournament.IsRegistrationOpen(clock.UtcNow) ? "tournament.registration_closed"
            : rating < tournament.MinimumRating || rating > tournament.MaximumRating ? "tournament.rating_ineligible"
            : completedGames < tournament.MinimumGames ? "tournament.minimum_games_not_met"
            : participant is null && registeredPlayers >= tournament.MaximumPlayers ? "tournament.full"
            : conflict is not null ? "tournament.same_day_conflict"
            : null;
        var reasonDetail = reason switch
        {
            "tournament.already_registered" => "Ya estás inscrito en este torneo.",
            "tournament.registration_closed" => "La inscripción sólo está disponible mientras el torneo está programado o en progreso.",
            "tournament.rating_ineligible" => $"Tu Elo {rating} debe estar entre {tournament.MinimumRating:0} y {tournament.MaximumRating:0}.",
            "tournament.minimum_games_not_met" => $"Necesitas {tournament.MinimumGames} partidas finalizadas y actualmente tienes {completedGames}.",
            "tournament.full" => $"El torneo alcanzó su aforo de {tournament.MaximumPlayers} participantes.",
            "tournament.same_day_conflict" => $"Ya estás inscrito en otro torneo programado para el mismo día: {conflict!.Code}.",
            _ => null
        };
        return new TournamentRegistrationStatusDto(
            tournamentId,
            participant?.Status == PublicationStatus.Active,
            participant?.Id,
            registeredPlayers,
            tournament.MaximumPlayers,
            rating,
            tournament.MinimumRating,
            tournament.MaximumRating,
            reason is null,
            reason,
            completedGames,
            tournament.MinimumGames,
            participant?.Status == PublicationStatus.Active && tournament.IsRegistrationOpen(clock.UtcNow) && participant.ActiveArenaGameId is null,
            reasonDetail,
            conflict?.Code);
    }

    public Task<TournamentRegistrationDto> RegisterAsync(Guid tournamentId, Guid userId, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => RegisterCoreAsync(tournamentId, userId, ct), ct);

    private async Task<TournamentRegistrationDto> RegisterCoreAsync(Guid tournamentId, Guid userId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == userId, ct);
        if (user is null || !user.IsActive)
        {
            throw new DomainException("identity.invalid_session", "The authenticated user is no longer active.");
        }

        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, ct)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        await EnsureCanAccessAsync(tournamentId, userId, ct);
        if (!tournament.IsRegistrationOpen(clock.UtcNow))
        {
            throw new DomainException("tournament.registration_closed", "La inscripción sólo está disponible mientras el torneo está programado o en progreso.");
        }
        var existing = await db.TournamentParticipants.SingleOrDefaultAsync(item => item.TournamentId == tournamentId && item.UserId == userId, ct);
        var registeredPlayers = await db.TournamentParticipants.CountAsync(item => item.TournamentId == tournamentId, ct);
        if (existing?.Status == PublicationStatus.Active)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return new TournamentRegistrationDto(tournamentId, existing.Id, registeredPlayers, tournament.MaximumPlayers);
        }

        var rating = await GetTournamentRatingAsync(tournament, userId, ct);
        if (rating < tournament.MinimumRating || rating > tournament.MaximumRating)
        {
            throw new DomainException("tournament.rating_ineligible", $"Tu Elo {rating} debe estar entre {tournament.MinimumRating:0} y {tournament.MaximumRating:0}.");
        }
        var completedGames = await CompletedGamesAsync(userId, ct);
        if (completedGames < tournament.MinimumGames)
        {
            throw new DomainException("tournament.minimum_games_not_met", $"Necesitas {tournament.MinimumGames} partidas finalizadas y actualmente tienes {completedGames}.");
        }

        var conflict = await FindSameDayConflictAsync(tournament, userId, ct);
        if (conflict is not null)
        {
            throw new DomainException("tournament.same_day_conflict", $"Ya estás inscrito en otro torneo programado para el mismo día: {conflict.Code}.");
        }

        if (existing is null && registeredPlayers >= tournament.MaximumPlayers)
        {
            throw new DomainException("tournament.full", $"El torneo alcanzó su aforo de {tournament.MaximumPlayers} participantes.");
        }

        if (existing is not null)
        {
            existing.Reactivate();
            await db.SaveChangesAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return new TournamentRegistrationDto(tournamentId, existing.Id, registeredPlayers, tournament.MaximumPlayers);
        }

        var participant = TournamentParticipant.Create(tournamentId, userId);
        db.TournamentParticipants.Add(participant);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new TournamentRegistrationDto(tournamentId, participant.Id, registeredPlayers + 1, tournament.MaximumPlayers);
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await operation(); }
            catch (Exception exception) when (db.Database.IsSqlServer() && FindSqlException(exception)?.Number == 1205 && attempt < maximumAttempts)
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
        }
    }

    private async Task<int> GetTournamentRatingAsync(Tournament tournament, Guid userId, CancellationToken ct)
    {
        var typeCode = RatingContextPolicy.FromSeconds(tournament.InitialSeconds, tournament.IncrementSeconds);
        var contextual = await db.PlayerRatingContexts.AsNoTracking()
            .Where(item => item.UserId == userId && item.TypeCode == typeCode)
            .Select(item => (int?)item.Rating)
            .SingleOrDefaultAsync(ct);
        if (contextual is not null) return contextual.Value;

        return await db.PlayerRatings.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Select(item => (int?)item.Rating)
            .SingleOrDefaultAsync(ct) ?? PlayerRating.InitialRating;
    }

    private static SqlException? FindSqlException(Exception exception) => exception switch
    {
        SqlException sqlException => sqlException,
        _ when exception.InnerException is not null => FindSqlException(exception.InnerException),
        _ => null
    };

    private Task<int> CompletedGamesAsync(Guid userId, CancellationToken ct) => db.Games.AsNoTracking()
        .CountAsync(item => item.Status == Chess.Domain.Games.GameStatus.Finished && (item.WhitePlayerId == userId || item.BlackPlayerId == userId), ct);

    private async Task<SameDayTournamentConflict?> FindSameDayConflictAsync(Tournament tournament, Guid userId, CancellationToken ct)
    {
        var startsOn = tournament.StartsAtUtc.ToOffset(TournamentBusinessUtcOffset).Date;
        var dayStartUtc = new DateTimeOffset(startsOn, TournamentBusinessUtcOffset).ToUniversalTime();
        var dayEndUtc = dayStartUtc.AddDays(1);
        return await (from participant in db.TournamentParticipants.AsNoTracking()
                      join other in db.Tournaments.AsNoTracking() on participant.TournamentId equals other.Id
                      where participant.UserId == userId
                         && participant.Status == PublicationStatus.Active
                         && participant.TournamentId != tournament.Id
                         && other.Status != TournamentStatus.Finished
                         && other.Status != TournamentStatus.Cancelled
                         && other.StartsAtUtc >= dayStartUtc
                         && other.StartsAtUtc < dayEndUtc
                      orderby participant.Id
                      select new SameDayTournamentConflict(other.Id, other.Code)).FirstOrDefaultAsync(ct);
    }

    private sealed record SameDayTournamentConflict(Guid Id, string Code);

    public async Task<TournamentRegistrationDto> WithdrawAsync(Guid tournamentId, Guid userId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, ct)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        if (!tournament.IsRegistrationOpen(clock.UtcNow))
            throw new DomainException("tournament.registration_closed", "La inscripción sólo está disponible mientras el torneo está programado o en progreso.");
        var participant = await db.TournamentParticipants.SingleOrDefaultAsync(item => item.TournamentId == tournamentId && item.UserId == userId, ct)
            ?? throw new DomainException("tournament.registration_not_found", "The tournament registration was not found.");
        if (participant.Status != PublicationStatus.Active)
        {
            var unchangedCount = await db.TournamentParticipants.CountAsync(item => item.TournamentId == tournamentId, ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return new TournamentRegistrationDto(tournamentId, participant.Id, unchangedCount, tournament.MaximumPlayers);
        }
        participant.Withdraw();
        await db.SaveChangesAsync(ct);
        var registeredPlayers = await db.TournamentParticipants.CountAsync(item => item.TournamentId == tournamentId, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new TournamentRegistrationDto(tournamentId, participant.Id, registeredPlayers, tournament.MaximumPlayers);
    }

    private static PublicTournamentDto Map(Tournament item, int registeredPlayers) => new(
        item.Id, item.Code, item.Name, item.StartsAtUtc, item.EndsAtUtc, item.Type, item.GameMode, item.Variant,
        item.InitialSeconds, item.IncrementSeconds, item.Rounds, item.MinimumRating, item.MaximumRating,
        item.MinimumPlayers, item.MaximumPlayers, registeredPlayers, item.Status.ToString(), item.Visibility);

    public async Task<PublicTournamentDto> GetAccessibleAsync(Guid tournamentId, Guid userId, CancellationToken ct)
    {
        await EnsureCanAccessAsync(tournamentId, userId, ct);
        var tournament = await db.Tournaments.AsNoTracking().SingleAsync(item => item.Id == tournamentId, ct);
        var participant = await db.TournamentParticipants.AsNoTracking().SingleOrDefaultAsync(item => item.TournamentId == tournamentId && item.UserId == userId, ct);
        var count = await db.TournamentParticipants.AsNoTracking().CountAsync(item => item.TournamentId == tournamentId, ct);
        var accessKind = string.Equals(tournament.Visibility, "Public", StringComparison.OrdinalIgnoreCase) ? "Public" : participant is not null ? "Registration" : "Invitation";
        var mapped = Map(tournament, count);
        return mapped with { IsRegistered = participant?.Status == PublicationStatus.Active, AccessKind = accessKind };
    }

    public async Task<IReadOnlyCollection<PublicTournamentDto>> ListMineAsync(Guid userId, CancellationToken ct)
    {
        var registeredIds = await db.TournamentParticipants.AsNoTracking().Where(item => item.UserId == userId).Select(item => item.TournamentId).ToArrayAsync(ct);
        var invitedIds = await db.TournamentInvitations.AsNoTracking().Where(item => item.RedeemedByUserId == userId && item.RevokedAtUtc == null).Select(item => item.TournamentId).ToArrayAsync(ct);
        var ids = registeredIds.Concat(invitedIds).Distinct().ToArray();
        var tournaments = await db.Tournaments.AsNoTracking().Where(item => ids.Contains(item.Id) && item.Status != TournamentStatus.Cancelled).OrderByDescending(item => item.StartsAtUtc).ToArrayAsync(ct);
        var counts = await db.TournamentParticipants.AsNoTracking().Where(item => ids.Contains(item.TournamentId)).GroupBy(item => item.TournamentId).Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(item => item.Key, item => item.Count, ct);
        var active = await db.TournamentParticipants.AsNoTracking().Where(item => item.UserId == userId && item.Status == PublicationStatus.Active).Select(item => item.TournamentId).ToArrayAsync(ct);
        var activeSet = active.ToHashSet();
        var registeredSet = registeredIds.ToHashSet();
        return tournaments.Select(item => Map(item, counts.GetValueOrDefault(item.Id)) with { IsRegistered = activeSet.Contains(item.Id), AccessKind = registeredSet.Contains(item.Id) ? "Registration" : "Invitation" }).ToArray();
    }

    public async Task EnsureCanAccessAsync(Guid tournamentId, Guid userId, CancellationToken ct)
    {
        var tournament = await db.Tournaments.AsNoTracking().SingleOrDefaultAsync(item => item.Id == tournamentId && item.Status != TournamentStatus.Cancelled, ct)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        if (string.Equals(tournament.Visibility, "Public", StringComparison.OrdinalIgnoreCase)) return;
        var registered = await db.TournamentParticipants.AsNoTracking().AnyAsync(item => item.TournamentId == tournamentId && item.UserId == userId, ct);
        var invited = await db.TournamentInvitations.AsNoTracking().AnyAsync(item => item.TournamentId == tournamentId && item.RedeemedByUserId == userId && item.RevokedAtUtc == null, ct);
        if (!registered && !invited) throw new DomainException("tournament.private_access_denied", "An invitation is required to access this private tournament.");
    }

    public async Task<TournamentInvitationDto> RedeemInvitationAsync(Guid tournamentId, Guid userId, string code, CancellationToken ct)
    {
        var hash = HashCode(code);
        var invitation = await db.TournamentInvitations.SingleOrDefaultAsync(item => item.TournamentId == tournamentId && item.CodeHash == hash, ct)
            ?? throw new DomainException("tournament.invitation_invalid", "The tournament invitation is invalid.");
        invitation.Redeem(userId, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return MapInvitation(invitation, null);
    }

    public async Task<TournamentInvitationDto> CreateInvitationAsync(Guid tournamentId, Guid actorUserId, int expiresInHours, CancellationToken ct)
    {
        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, ct)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        if (!string.Equals(tournament.Visibility, "Private", StringComparison.OrdinalIgnoreCase)) throw new DomainException("tournament.invitation_public_not_allowed", "Invitations are only used by private tournaments.");
        if (expiresInHours is < 1 or > 2160) throw new DomainException("tournament.invitation_invalid_expiry", "Invitation lifetime must be between 1 and 2160 hours.");
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        var invitation = TournamentInvitation.Create(tournamentId, HashCode(code), actorUserId, clock.UtcNow, clock.UtcNow.AddHours(expiresInHours));
        db.TournamentInvitations.Add(invitation);
        await db.SaveChangesAsync(ct);
        return MapInvitation(invitation, code);
    }

    public async Task<IReadOnlyCollection<TournamentInvitationDto>> ListInvitationsAsync(Guid tournamentId, CancellationToken ct)
    {
        if (!await db.Tournaments.AsNoTracking().AnyAsync(item => item.Id == tournamentId, ct)) throw new DomainException("tournament.not_found", "The tournament was not found.");
        var invitations = await db.TournamentInvitations.AsNoTracking().Where(item => item.TournamentId == tournamentId).OrderByDescending(item => item.CreatedAtUtc).ToArrayAsync(ct);
        return invitations.Select(item => MapInvitation(item, null)).ToArray();
    }

    public async Task RevokeInvitationAsync(Guid tournamentId, Guid invitationId, CancellationToken ct)
    {
        var invitation = await db.TournamentInvitations.SingleOrDefaultAsync(item => item.Id == invitationId && item.TournamentId == tournamentId, ct)
            ?? throw new DomainException("tournament.invitation_not_found", "The tournament invitation was not found.");
        invitation.Revoke(clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PublicTournamentDto> PublishAsync(Guid tournamentId, CancellationToken ct)
    {
        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, ct)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        tournament.Publish();
        await db.SaveChangesAsync(ct);
        var count = await db.TournamentParticipants.AsNoTracking().CountAsync(item => item.TournamentId == tournamentId, ct);
        return Map(tournament, count);
    }

    private static string HashCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new DomainException("tournament.invitation_invalid", "The tournament invitation is required.");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim()))).ToLowerInvariant();
    }
    private static TournamentInvitationDto MapInvitation(TournamentInvitation item, string? code) => new(
        item.Id,
        item.TournamentId,
        code,
        code is null ? string.Empty : $"/torneos/{item.TournamentId}?invite={Uri.EscapeDataString(code)}",
        item.ExpiresAtUtc,
        item.RedeemedByUserId,
        item.RedeemedAtUtc,
        item.RevokedAtUtc is not null);
}
