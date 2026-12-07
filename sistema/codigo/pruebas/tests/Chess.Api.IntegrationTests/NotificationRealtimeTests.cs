using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Threading.Channels;
using Chess.Application.Abstractions;
using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Backoffice;
using Chess.Domain.Games;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class NotificationRealtimeTests
{
    [Fact]
    public async Task RematchRequest_RecoversForAnOfflineOpponentAndAcceptanceIsDeliveredOnlyToTheRequester()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordNotificationRealtime: false);
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"rematch-notification-challenger-{Guid.NewGuid():N}@local.test", "Solicitante", now);
        var opponent = UserAccount.Create($"rematch-notification-opponent-{Guid.NewGuid():N}@local.test", "Oponente", now);
        var original = Game.Create(challenger.Id, opponent.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        original.Resign(challenger.Id, now.AddSeconds(1));

        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(challenger, opponent);
            db.Games.Add(original);
            await db.SaveChangesAsync();
        }

        await using var opponentConnection = CreateConnection(factory, CreateToken(opponent.Id));
        await using var challengerConnection = CreateConnection(factory, CreateToken(challenger.Id));
        var opponentEvents = ReceiveNotifications(opponentConnection);
        var challengerEvents = ReceiveNotifications(challengerConnection);
        await Task.WhenAll(opponentConnection.StartAsync(), challengerConnection.StartAsync());
        try
        {
            GameChallengeDto request;
            using (var scope = factory.Services.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<GameChallengeService>();
                request = await service.CreateRematchAsync(challenger.Id, original.Id, CancellationToken.None);
                var replay = await service.CreateRematchAsync(challenger.Id, original.Id, CancellationToken.None);
                Assert.Equal(request.Id, replay.Id);
            }

            UserNotification notification;
            using (var verification = factory.Services.CreateScope())
            {
                var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
                notification = Assert.Single(await db.UserNotifications.Where(item => item.RecipientUserId == opponent.Id && item.Type == "game.rematch_requested").ToArrayAsync());
                Assert.Equal($"/jugar/partidas/{original.Id}", notification.TargetPath);
                Assert.Single(await db.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
            }

            using (var dispatch = factory.Services.CreateScope())
            {
                var dispatcher = dispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                var dispatched = await dispatcher.DispatchBatchAsync(CancellationToken.None);
                Assert.Equal(1, dispatched);
            }

            var envelope = await opponentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("notification.created", envelope.EventName);
            Assert.Equal($"notification:{notification.Id:N}", envelope.EventId);
            Assert.Equal("game.rematch_requested", envelope.Payload.Type);
            Assert.Equal(notification.Id, envelope.Payload.Id);
            var challengerWait = challengerEvents.Reader.WaitToReadAsync().AsTask();
            Assert.NotSame(challengerWait, await Task.WhenAny(challengerWait, Task.Delay(TimeSpan.FromMilliseconds(500))));

            await opponentConnection.StopAsync();
            using (var recoveryClient = factory.CreateClient())
            {
                recoveryClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(opponent.Id));
                var recoveryResponse = await recoveryClient.GetAsync("/api/v1/notifications");
                Assert.Equal(System.Net.HttpStatusCode.OK, recoveryResponse.StatusCode);
                var recovered = await recoveryResponse.Content.ReadFromJsonAsync<UserNotificationDto[]>();
                Assert.Contains(recovered!, item => item.Id == notification.Id && item.Type == "game.rematch_requested");
            }

            GameChallengeDto accepted;
            using (var acceptance = factory.Services.CreateScope())
            {
                var service = acceptance.ServiceProvider.GetRequiredService<GameChallengeService>();
                accepted = await service.AcceptAsync(opponent.Id, request.Id, CancellationToken.None);
            }
            Assert.Equal("Accepted", accepted.Status);
            Assert.NotNull(accepted.GameId);

            UserNotification acceptedNotification;
            using (var verification = factory.Services.CreateScope())
            {
                var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
                acceptedNotification = Assert.Single(await db.UserNotifications.Where(item => item.RecipientUserId == challenger.Id && item.Type == "game.rematch_accepted").ToArrayAsync());
                Assert.Equal($"/jugar/partidas/{accepted.GameId}", acceptedNotification.TargetPath);
                Assert.Single(await db.NotificationOutboxMessages.Where(item => item.UserNotificationId == acceptedNotification.Id).ToArrayAsync());
            }

            using (var dispatch = factory.Services.CreateScope())
            {
                var dispatcher = dispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            }
            var acceptanceEnvelope = await challengerEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("notification.created", acceptanceEnvelope.EventName);
            Assert.Equal($"notification:{acceptedNotification.Id:N}", acceptanceEnvelope.EventId);
            Assert.Equal("game.rematch_accepted", acceptanceEnvelope.Payload.Type);
            Assert.Equal(acceptedNotification.Id, acceptanceEnvelope.Payload.Id);
        }
        finally
        {
            await Task.WhenAll(opponentConnection.StopAsync(), challengerConnection.StopAsync());
        }
    }

    [Fact]
    public async Task DirectChallenge_IsDeliveredOnlyToTheInvitedOpponent()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordNotificationRealtime: false);
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"challenge-live-challenger-{Guid.NewGuid():N}@local.test", "Desafiante", now);
        var opponent = UserAccount.Create($"challenge-live-opponent-{Guid.NewGuid():N}@local.test", "Invitado", now);
        var outsider = UserAccount.Create($"challenge-live-outsider-{Guid.NewGuid():N}@local.test", "Tercero", now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(challenger, opponent, outsider);
            await db.SaveChangesAsync();
        }
        await using var challengerConnection = CreateConnection(factory, CreateToken(challenger.Id));
        await using var opponentConnection = CreateConnection(factory, CreateToken(opponent.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(outsider.Id));
        var challengerEvents = ReceiveNotifications(challengerConnection);
        var opponentEvents = ReceiveNotifications(opponentConnection);
        var outsiderEvents = ReceiveNotifications(outsiderConnection);
        await Task.WhenAll(challengerConnection.StartAsync(), opponentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            using (var createScope = factory.Services.CreateScope())
            {
                var challenges = createScope.ServiceProvider.GetRequiredService<GameChallengeService>();
                await challenges.CreateAsync(challenger.Id, new CreateGameChallengeRequest(opponent.Id, "5+3"), CancellationToken.None);
            }
            UserNotification notification;
            using (var verification = factory.Services.CreateScope())
            {
                var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
                notification = Assert.Single(await db.UserNotifications.Where(item => item.RecipientUserId == opponent.Id && item.Type == "game.challenge_requested").ToArrayAsync());
                Assert.Single(await db.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
            }
            using (var dispatch = factory.Services.CreateScope())
            {
                var dispatcher = dispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            }
            var envelope = await opponentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("notification.created", envelope.EventName);
            Assert.Equal($"notification:{notification.Id:N}", envelope.EventId);
            Assert.Equal("game.challenge_requested", envelope.Payload.Type);
            var challengerWait = challengerEvents.Reader.WaitToReadAsync().AsTask();
            var outsiderWait = outsiderEvents.Reader.WaitToReadAsync().AsTask();
            Assert.NotSame(challengerWait, await Task.WhenAny(challengerWait, Task.Delay(TimeSpan.FromMilliseconds(500))));
            Assert.NotSame(outsiderWait, await Task.WhenAny(outsiderWait, Task.Delay(TimeSpan.FromMilliseconds(500))));
        }
        finally
        {
            await Task.WhenAll(challengerConnection.StopAsync(), opponentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ArenaMatch_IsDeliveredOnlyToTheWaitingPlayer()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordNotificationRealtime: false);
        var now = DateTimeOffset.UtcNow;
        var waitingPlayer = UserAccount.Create($"arena-live-waiting-{Guid.NewGuid():N}@local.test", "Jugador en espera", now);
        var matchingPlayer = UserAccount.Create($"arena-live-matching-{Guid.NewGuid():N}@local.test", "Jugador que empareja", now);
        var outsider = UserAccount.Create($"arena-live-outsider-{Guid.NewGuid():N}@local.test", "Tercero Arena", now);
        var arena = Tournament.Create($"ARENA-LIVE-{Guid.NewGuid():N}", "Arena realtime", now.AddMinutes(-1), now.AddHours(1), "Arena", "Standard", "Standard", 300, 0, 5, 0, 3500, 2, 10, "Public");
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(waitingPlayer, matchingPlayer, outsider);
            db.Tournaments.Add(arena);
            db.TournamentParticipants.AddRange(TournamentParticipant.Create(arena.Id, waitingPlayer.Id), TournamentParticipant.Create(arena.Id, matchingPlayer.Id));
            await db.SaveChangesAsync();
        }

        await using var waitingConnection = CreateConnection(factory, CreateToken(waitingPlayer.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(outsider.Id));
        var waitingEvents = ReceiveNotifications(waitingConnection);
        var outsiderEvents = ReceiveNotifications(outsiderConnection);
        await Task.WhenAll(waitingConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            ArenaLobbyDto matchingLobby;
            using (var lobby = factory.Services.CreateScope())
            {
                var service = lobby.ServiceProvider.GetRequiredService<IArenaTournamentService>();
                await service.StartAsync(arena.Id, Guid.NewGuid(), CancellationToken.None);
                Assert.Equal("Waiting", (await service.HeartbeatAsync(arena.Id, waitingPlayer.Id, CancellationToken.None)).Status);
                matchingLobby = await service.HeartbeatAsync(arena.Id, matchingPlayer.Id, CancellationToken.None);
            }
            var gameId = Assert.IsType<Guid>(matchingLobby.GameId);

            UserNotification notification;
            using (var verification = factory.Services.CreateScope())
            {
                var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
                notification = Assert.Single(await db.UserNotifications.Where(item => item.RecipientUserId == waitingPlayer.Id && item.Type == "tournament.arena_matched").ToArrayAsync());
                Assert.Equal($"/jugar/partidas/{gameId}", notification.TargetPath);
                Assert.Single(await db.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
            }
            using (var dispatch = factory.Services.CreateScope())
            {
                var dispatcher = dispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            }

            var envelope = await waitingEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("notification.created", envelope.EventName);
            Assert.Equal($"notification:{notification.Id:N}", envelope.EventId);
            Assert.Equal(notification.Id, envelope.Payload.Id);
            Assert.Equal("tournament.arena_matched", envelope.Payload.Type);
            Assert.Equal(notification.TargetPath, envelope.Payload.TargetPath);
            var outsiderWait = outsiderEvents.Reader.WaitToReadAsync().AsTask();
            Assert.NotSame(outsiderWait, await Task.WhenAny(outsiderWait, Task.Delay(TimeSpan.FromMilliseconds(500))));
        }
        finally
        {
            await Task.WhenAll(waitingConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task OutboxDeliversPersistedNotificationOnlyToItsRecipient()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordNotificationRealtime: false);
        var (recipient, outsider, notification) = await SeedNotificationAsync(factory);
        await using var recipientConnection = CreateConnection(factory, CreateToken(recipient.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(outsider.Id));
        var recipientEvents = ReceiveNotifications(recipientConnection);
        var outsiderEvents = ReceiveNotifications(outsiderConnection);
        await Task.WhenAll(recipientConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            using (var scope = factory.Services.CreateScope())
            {
                var dispatcher = scope.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            }

            var envelope = await recipientEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("notification.created", envelope.EventName);
            Assert.Equal(1, envelope.Version);
            Assert.Equal($"notification:{notification.Id:N}", envelope.EventId);
            Assert.Equal(notification.Id, envelope.Payload.Id);
            Assert.Equal("classroom.open", envelope.Payload.Type);
            var outsiderWait = outsiderEvents.Reader.WaitToReadAsync().AsTask();
            var completed = await Task.WhenAny(outsiderWait, Task.Delay(TimeSpan.FromMilliseconds(500)));
            Assert.NotSame(outsiderWait, completed);

            using var verificationScope = factory.Services.CreateScope();
            var db = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.NotNull((await db.NotificationOutboxMessages.SingleAsync()).DeliveredAtUtc);
        }
        finally
        {
            await Task.WhenAll(recipientConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task DeactivatingAnAccount_EvictsItsExistingNotificationConnection()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordNotificationRealtime: false);
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var recipient = UserAccount.Create($"notification-revoked-{Guid.NewGuid():N}@local.test", "Cuenta desactivada", now);
        var administrator = UserAccount.Create($"notification-admin-{Guid.NewGuid():N}@local.test", "Administradora", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var notification = UserNotification.Create(recipient.Id, "security.notice", "Aviso privado", "No debe alcanzar una conexión revocada.", "/inicio", now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(recipient, administrator);
            db.UserNotifications.Add(notification);
            db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, now));
            await db.SaveChangesAsync();
        }

        await using var recipientConnection = CreateConnection(factory, CreateToken(recipient.Id));
        var events = ReceiveNotifications(recipientConnection);
        await recipientConnection.StartAsync();
        try
        {
            using (var deactivate = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{recipient.Id}/status")
            {
                Content = JsonContent.Create(new UpdateUserStatusRequest(false, "Prueba de revocación en tiempo real."))
            })
            {
                deactivate.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(administrator.Id, SystemRole.Administrator));
                Assert.Equal(System.Net.HttpStatusCode.OK, (await client.SendAsync(deactivate)).StatusCode);
            }

            using (var dispatch = factory.Services.CreateScope())
            {
                var dispatcher = dispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                var dispatched = await dispatcher.DispatchBatchAsync(CancellationToken.None);
                Assert.Equal(2, dispatched);
            }
            await Task.Delay(300);
            Assert.False(events.Reader.TryPeek(out _), "A deactivated account must be removed from its private notification group before later delivery.");
        }
        finally
        {
            await recipientConnection.StopAsync();
        }
    }

    [Fact]
    public async Task ChangingRoles_EvictsNotificationConnectionAndRejectsItsStaleSessionOnReconnect()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordNotificationRealtime: false);
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var recipient = UserAccount.Create($"notification-role-recipient-{Guid.NewGuid():N}@local.test", "Rol revocado", now);
        recipient.AddRole(SystemRole.Teacher, now);
        var administrator = UserAccount.Create($"notification-role-admin-{Guid.NewGuid():N}@local.test", "Administradora", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var notification = UserNotification.Create(recipient.Id, "security.notice", "Cambio de acceso", "No debe llegar a una sesión revocada.", "/inicio", now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(recipient, administrator);
            db.UserNotifications.Add(notification);
            db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, now));
            await db.SaveChangesAsync();
        }

        await using var recipientConnection = CreateConnection(factory, CreateToken(recipient.Id, SystemRole.Teacher));
        var events = ReceiveNotifications(recipientConnection);
        await recipientConnection.StartAsync();
        try
        {
            using (var update = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{recipient.Id}/roles")
            {
                Content = JsonContent.Create(new UpdateUserRolesRequest([SystemRole.Player.ToString()]))
            })
            {
                update.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(administrator.Id, SystemRole.Administrator));
                Assert.Equal(System.Net.HttpStatusCode.OK, (await client.SendAsync(update)).StatusCode);
            }

            using (var dispatch = factory.Services.CreateScope())
            {
                var dispatcher = dispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            }
            await Task.Delay(300);
            Assert.False(events.Reader.TryPeek(out _), "A role-revoked account must leave its notification group before delivery.");

            await recipientConnection.StopAsync();
            await Assert.ThrowsAsync<HttpRequestException>(() => recipientConnection.StartAsync());
        }
        finally
        {
            await recipientConnection.StopAsync();
        }
    }

    [Fact]
    public async Task ClassroomReview_IsDeliveredOnlyToTheReviewedStudent()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordNotificationRealtime: false);
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"review-live-owner-{Guid.NewGuid():N}@local.test", "Propietario", now);
        var student = UserAccount.Create($"review-live-student-{Guid.NewGuid():N}@local.test", "Alumno revisado", now);
        var outsider = UserAccount.Create($"review-live-outsider-{Guid.NewGuid():N}@local.test", "Tercero", now);
        var academy = Academy.Create($"REVIEW-LIVE-{Guid.NewGuid():N}", "Academia de revisión", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"REVIEW-LIVE-C-{Guid.NewGuid():N}", "Curso", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si");
        var topic = PuzzleTopic.Create($"REVIEW-LIVE-T-{Guid.NewGuid():N}", "Tema", null, 0, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"REVIEW-LIVE-P-{Guid.NewGuid():N}", "Ejercicio", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, PublicationStatus.Active, now);
        var assignment = ClassroomAssignment.Create(session.Id, puzzle.Id, null, 1);
        var criterion = ClassroomAssignmentRubricCriterion.Create(assignment.Id, "Precisión", "Secuencia", 100m, 1);
        var attempt = ClassroomAssignmentAttempt.Create(assignment.Id, student.Id, 1, "e2e4", true, now, 100m);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, student, outsider); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session); db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle); db.ClassroomAssignments.Add(assignment); db.ClassroomAssignmentRubricCriteria.Add(criterion); db.ClassroomAssignmentAttempts.Add(attempt);
            await db.SaveChangesAsync();
        }

        await using var studentConnection = CreateConnection(factory, CreateToken(student.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(outsider.Id));
        var studentEvents = ReceiveNotifications(studentConnection);
        var outsiderEvents = ReceiveNotifications(outsiderConnection);
        await Task.WhenAll(studentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            using (var reviewScope = factory.Services.CreateScope())
            {
                var administration = reviewScope.ServiceProvider.GetRequiredService<IAcademyAdministrationService>();
                await administration.UpdateClassroomAssignmentAttemptFeedbackAsync(academy.Id, offering.Id, session.Id, assignment.Id, attempt.Id, new UpdateClassroomAssignmentAttemptFeedbackRequest("Buen trabajo", [new ClassroomAssignmentAttemptRubricScoreRequest(criterion.Id, 95m, "Casi perfecto")]), owner.Id, CancellationToken.None);
            }
            UserNotification notification;
            using (var verification = factory.Services.CreateScope())
            {
                var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
                notification = Assert.Single(await db.UserNotifications.Where(item => item.RecipientUserId == student.Id && item.Type == "classroom.review").ToArrayAsync());
                Assert.Single(await db.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
            }
            using (var dispatch = factory.Services.CreateScope())
            {
                var dispatcher = dispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            }
            var envelope = await studentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("notification.created", envelope.EventName);
            Assert.Equal($"notification:{notification.Id:N}", envelope.EventId);
            Assert.Equal(notification.Id, envelope.Payload.Id);
            Assert.Equal("classroom.review", envelope.Payload.Type);
            var outsiderWait = outsiderEvents.Reader.WaitToReadAsync().AsTask();
            Assert.NotSame(outsiderWait, await Task.WhenAny(outsiderWait, Task.Delay(TimeSpan.FromMilliseconds(500))));

            await studentConnection.StopAsync();
            using (var offlineReviewScope = factory.Services.CreateScope())
            {
                var administration = offlineReviewScope.ServiceProvider.GetRequiredService<IAcademyAdministrationService>();
                await administration.UpdateClassroomAssignmentAttemptFeedbackAsync(academy.Id, offering.Id, session.Id, assignment.Id, attempt.Id, new UpdateClassroomAssignmentAttemptFeedbackRequest("Revisión recuperada", [new ClassroomAssignmentAttemptRubricScoreRequest(criterion.Id, 90m, "Revisar detalle")]), owner.Id, CancellationToken.None);
            }
            using (var offlineDispatch = factory.Services.CreateScope())
            {
                var dispatcher = offlineDispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            }
            using (var recoveredClient = factory.CreateClient())
            {
                recoveredClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(student.Id));
                var recoveredResponse = await recoveredClient.GetAsync("/api/v1/notifications");
                Assert.Equal(System.Net.HttpStatusCode.OK, recoveredResponse.StatusCode);
                var recovered = await recoveredResponse.Content.ReadFromJsonAsync<UserNotificationDto[]>();
                Assert.Equal(2, recovered!.Count(item => item.Type == "classroom.review"));
            }
            await studentConnection.StartAsync();
            using (var rejoinedReviewScope = factory.Services.CreateScope())
            {
                var administration = rejoinedReviewScope.ServiceProvider.GetRequiredService<IAcademyAdministrationService>();
                await administration.UpdateClassroomAssignmentAttemptFeedbackAsync(academy.Id, offering.Id, session.Id, assignment.Id, attempt.Id, new UpdateClassroomAssignmentAttemptFeedbackRequest("Revisión posterior", [new ClassroomAssignmentAttemptRubricScoreRequest(criterion.Id, 85m, "Sigue practicando")]), owner.Id, CancellationToken.None);
            }
            using (var rejoinedDispatch = factory.Services.CreateScope())
            {
                var dispatcher = rejoinedDispatch.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>();
                Assert.Equal(1, await dispatcher.DispatchBatchAsync(CancellationToken.None));
            }
            var afterRejoin = await studentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("classroom.review", afterRejoin.Payload.Type);
        }
        finally
        {
            await Task.WhenAll(studentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    private static async Task<(UserAccount Recipient, UserAccount Outsider, UserNotification Notification)> SeedNotificationAsync(PublicApiFactory factory)
    {
        var now = DateTimeOffset.UtcNow;
        var recipient = UserAccount.Create($"notification-live-{Guid.NewGuid():N}@local.test", "Destinatario en vivo", now);
        var outsider = UserAccount.Create($"notification-outsider-{Guid.NewGuid():N}@local.test", "Tercero en vivo", now);
        var notification = UserNotification.Create(recipient.Id, "classroom.open", "Aula abierta", "Tu aula está disponible.", "/academias", now);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Users.AddRange(recipient, outsider);
        db.UserNotifications.Add(notification);
        db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, now));
        await db.SaveChangesAsync();
        return (recipient, outsider, notification);
    }

    private static Channel<RealtimeEventEnvelope<UserNotificationDto>> ReceiveNotifications(HubConnection connection)
    {
        var messages = Channel.CreateUnbounded<RealtimeEventEnvelope<UserNotificationDto>>();
        connection.On<RealtimeEventEnvelope<UserNotificationDto>>("notification.created", message => messages.Writer.TryWrite(message));
        return messages;
    }

    private static HubConnection CreateConnection(PublicApiFactory factory, string token) => new HubConnectionBuilder()
        .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/notifications"), options =>
        {
            options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling;
        })
        .Build();

    private static string CreateToken(Guid subject, SystemRole role = SystemRole.Player)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject.ToString()),
            new Claim("session_version", "0"),
            new Claim(ClaimTypes.Role, role.ToString())
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }
}
