using Chess.Application.Abstractions;
using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Chess.Domain.Identity;
using Chess.Domain.Training;
using Chess.Infrastructure;
using Chess.Infrastructure.Persistence;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Api.IntegrationTests;

public sealed class SqlServerEnrollmentConcurrencyTests
{
    private const string ConnectionVariable = "CHESS_SQLSERVER_TEST_CONNECTION";

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task DirectGameReservations_AllowOneConcurrentActiveGameAndReleaseAfterFinish()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var sharedPlayer = UserAccount.Create($"sql-direct-shared-{suffix}@local.test", "Jugador compartido SQL", now);
        var firstOpponent = UserAccount.Create($"sql-direct-first-{suffix}@local.test", "Rival uno SQL", now);
        var secondOpponent = UserAccount.Create($"sql-direct-second-{suffix}@local.test", "Rival dos SQL", now);
        var replacementOpponent = UserAccount.Create($"sql-direct-replacement-{suffix}@local.test", "Rival reemplazo SQL", now);
        var userIds = new[] { sharedPlayer.Id, firstOpponent.Id, secondOpponent.Id, replacementOpponent.Id };

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(sharedPlayer, firstOpponent, secondOpponent, replacementOpponent);
                await db.SaveChangesAsync();
            }

            var bothWritesPrepared = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var preparedCount = 0;

            async Task<(Guid GameId, string? ErrorCode)> CreateConcurrentAsync(Guid opponentId)
            {
                await using var scope = provider.CreateAsyncScope();
                var store = scope.ServiceProvider.GetRequiredService<IGameStore>();
                var game = Game.Create(sharedPlayer.Id, opponentId, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
                await store.AddAsync(game, CancellationToken.None);
                if (Interlocked.Increment(ref preparedCount) == 2) bothWritesPrepared.TrySetResult(true);
                await bothWritesPrepared.Task;
                try
                {
                    await store.SaveChangesAsync(CancellationToken.None);
                    return (game.Id, null);
                }
                catch (DomainException exception)
                {
                    return (game.Id, exception.Code);
                }
            }

            var outcomes = await Task.WhenAll(CreateConcurrentAsync(firstOpponent.Id), CreateConcurrentAsync(secondOpponent.Id));
            var winner = Assert.Single(outcomes, outcome => outcome.ErrorCode is null);
            Assert.Single(outcomes, outcome => outcome.ErrorCode == "game.player_busy");

            await using (var verification = provider.CreateAsyncScope())
            {
                var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
                var activeGames = await db.Games.Where(game => game.WhitePlayerId == sharedPlayer.Id || game.BlackPlayerId == sharedPlayer.Id).ToArrayAsync();
                Assert.Single(activeGames);
                Assert.Equal(winner.GameId, activeGames[0].Id);
                var reservations = await db.ActiveGameParticipants.Where(item => userIds.Contains(item.UserId)).ToArrayAsync();
                Assert.Equal(2, reservations.Length);
                Assert.Single(reservations, item => item.UserId == sharedPlayer.Id && item.GameId == winner.GameId);
            }

            await using (var finishScope = provider.CreateAsyncScope())
            {
                var store = finishScope.ServiceProvider.GetRequiredService<IGameStore>();
                var persisted = await store.FindByIdAsync(winner.GameId, CancellationToken.None);
                Assert.NotNull(persisted);
                persisted!.Resign(sharedPlayer.Id, now.AddSeconds(1));
                await store.SaveChangesAsync(CancellationToken.None);
            }

            await using (var replacementScope = provider.CreateAsyncScope())
            {
                var store = replacementScope.ServiceProvider.GetRequiredService<IGameStore>();
                var replacement = Game.Create(sharedPlayer.Id, replacementOpponent.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now.AddSeconds(2));
                await store.AddAsync(replacement, CancellationToken.None);
                await store.SaveChangesAsync(CancellationToken.None);
            }

            await using (var finalVerification = provider.CreateAsyncScope())
            {
                var db = finalVerification.ServiceProvider.GetRequiredService<ChessDbContext>();
                var reservation = Assert.Single(await db.ActiveGameParticipants.Where(item => item.UserId == sharedPlayer.Id).ToArrayAsync());
                Assert.Equal(replacementOpponent.Id, (await db.Games.SingleAsync(item => item.Id == reservation.GameId)).BlackPlayerId);
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            await RemoveDirectGameReservationFixtureDataAsync(cleanup.ServiceProvider.GetRequiredService<ChessDbContext>(), userIds);
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task Matchmaking_UsesDurableRatingWindowAndRejectsAnActivePlayer()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<MatchmakingService>();
        await using var provider = services.BuildServiceProvider();

        await using (var staleFixtureCleanup = provider.CreateAsyncScope())
        {
            await RemoveMatchmakingFixtureDataAsync(staleFixtureCleanup.ServiceProvider.GetRequiredService<ChessDbContext>());
        }

        var now = DateTimeOffset.UtcNow;
        var lowRated = UserAccount.Create($"sql-match-low-{Guid.NewGuid():N}@local.test", "SQL rango inicial", now);
        var highRated = UserAccount.Create($"sql-match-high-{Guid.NewGuid():N}@local.test", "SQL rango alto", now);
        var compatible = UserAccount.Create($"sql-match-compatible-{Guid.NewGuid():N}@local.test", "SQL rango compatible", now);
        var busy = UserAccount.Create($"sql-match-busy-{Guid.NewGuid():N}@local.test", "SQL jugador ocupado", now);
        var busyOpponent = UserAccount.Create($"sql-match-busy-opponent-{Guid.NewGuid():N}@local.test", "SQL rival ocupado", now);
        var userIds = new[] { lowRated.Id, highRated.Id, compatible.Id, busy.Id, busyOpponent.Id };
        var highRating = PlayerRating.Create(highRated.Id, now);
        for (var attempt = 0; attempt < 5; attempt++) highRating.ApplyResult(3000, 1m, now.AddSeconds(attempt + 1));
        var activeGame = Chess.Domain.Games.Game.Create(busy.Id, busyOpponent.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(lowRated, highRated, compatible, busy, busyOpponent);
                db.PlayerRatings.Add(highRating);
                db.Games.Add(activeGame);
                await db.SaveChangesAsync();
            }

            async Task<MatchmakingTicketDto> JoinAsync(Guid userId)
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<MatchmakingService>().JoinAsync(userId, new JoinMatchmakingRequest("5+3"), CancellationToken.None);
            }

            var low = await JoinAsync(lowRated.Id);
            var high = await JoinAsync(highRated.Id);
            Assert.Equal("Queued", low.Status);
            Assert.Equal("Queued", high.Status);
            Assert.Null(high.GameId);
            var matched = await JoinAsync(compatible.Id);
            Assert.Equal("Matched", matched.Status);
            Assert.NotNull(matched.GameId);
            var busyException = await Assert.ThrowsAsync<DomainException>(() => JoinAsync(busy.Id));
            Assert.Equal("matchmaking.player_busy", busyException.Code);

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var highTicket = await verificationDb.GameMatchmakingTickets.SingleAsync(ticket => ticket.UserId == highRated.Id);
            Assert.Equal(Chess.Domain.Games.GameMatchmakingTicketStatus.Queued, highTicket.Status);
            Assert.Empty(await verificationDb.GameMatchmakingTickets.Where(ticket => ticket.UserId == busy.Id).ToArrayAsync());
            Assert.Equal(2, (await verificationDb.ActiveGameParticipants.Where(item => item.GameId == matched.GameId).ToArrayAsync()).Length);
            var notification = Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == lowRated.Id && item.Type == "game.matchmaking_matched").ToArrayAsync());
            Assert.Equal($"/jugar/partidas/{matched.GameId}", notification.TargetPath);
            Assert.Single(await verificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            await RemoveMatchmakingFixtureDataAsync(cleanup.ServiceProvider.GetRequiredService<ChessDbContext>(), userIds);
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task Matchmaking_ConcurrentCompatibleJoinsCreateOneGameAndResolveBothTickets()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<MatchmakingService>();
        await using var provider = services.BuildServiceProvider();

        await using (var staleFixtureCleanup = provider.CreateAsyncScope())
        {
            await RemoveMatchmakingFixtureDataAsync(staleFixtureCleanup.ServiceProvider.GetRequiredService<ChessDbContext>());
        }

        var now = DateTimeOffset.UtcNow;
        var first = UserAccount.Create($"sql-match-race-first-{Guid.NewGuid():N}@local.test", "SQL cola primera", now);
        var second = UserAccount.Create($"sql-match-race-second-{Guid.NewGuid():N}@local.test", "SQL cola segunda", now);
        var userIds = new[] { first.Id, second.Id };
        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(first, second);
                await db.SaveChangesAsync();
            }

            async Task<MatchmakingTicketDto> JoinAsync(Guid userId)
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<MatchmakingService>()
                    .JoinAsync(userId, new JoinMatchmakingRequest("5+3"), CancellationToken.None);
            }

            await Task.WhenAll(JoinAsync(first.Id), JoinAsync(second.Id));

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var tickets = await verificationDb.GameMatchmakingTickets.Where(ticket => userIds.Contains(ticket.UserId)).ToArrayAsync();
            Assert.Equal(2, tickets.Length);
            Assert.All(tickets, ticket => Assert.Equal(Chess.Domain.Games.GameMatchmakingTicketStatus.Matched, ticket.Status));
            var gameId = Assert.Single(tickets.Select(ticket => ticket.GameId).Distinct());
            Assert.NotNull(gameId);
            var game = Assert.Single(await verificationDb.Games.Where(item => item.Id == gameId).ToArrayAsync());
            Assert.Contains(game.WhitePlayerId, userIds);
            Assert.Contains(game.BlackPlayerId, userIds);
            var reservations = await verificationDb.ActiveGameParticipants.Where(item => item.GameId == game.Id).ToArrayAsync();
            Assert.Equal(2, reservations.Length);
            Assert.Contains(reservations, item => item.UserId == game.WhitePlayerId);
            Assert.Contains(reservations, item => item.UserId == game.BlackPlayerId);
            var notification = Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == game.WhitePlayerId && item.Type == "game.matchmaking_matched").ToArrayAsync());
            Assert.Single(await verificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            await RemoveMatchmakingFixtureDataAsync(cleanup.ServiceProvider.GetRequiredService<ChessDbContext>(), userIds);
        }
    }

    private static async Task RemoveMatchmakingFixtureDataAsync(ChessDbContext db, Guid[]? knownUserIds = null)
    {
        var userIds = knownUserIds ?? await db.Users.Where(user => user.Email.StartsWith("sql-match-")).Select(user => user.Id).ToArrayAsync();
        if (userIds.Length == 0) return;
        var games = await db.Games.Where(game => userIds.Contains(game.WhitePlayerId) || userIds.Contains(game.BlackPlayerId)).ToArrayAsync();
        var gameIds = games.Select(game => game.Id).ToArray();
        var notifications = await db.UserNotifications.Where(notification => userIds.Contains(notification.RecipientUserId)).ToArrayAsync();
        var notificationIds = notifications.Select(notification => notification.Id).ToArray();
        db.GameMatchmakingTickets.RemoveRange(await db.GameMatchmakingTickets.Where(ticket => userIds.Contains(ticket.UserId)).ToArrayAsync());
        db.NotificationOutboxMessages.RemoveRange(await db.NotificationOutboxMessages.Where(message => notificationIds.Contains(message.UserNotificationId)).ToArrayAsync());
        db.UserNotifications.RemoveRange(notifications);
        db.GameMoves.RemoveRange(await db.GameMoves.Where(move => gameIds.Contains(move.GameId)).ToArrayAsync());
        db.RatingChanges.RemoveRange(await db.RatingChanges.Where(change => gameIds.Contains(change.GameId) || userIds.Contains(change.UserId)).ToArrayAsync());
        db.ActiveGameParticipants.RemoveRange(await db.ActiveGameParticipants.Where(reservation => gameIds.Contains(reservation.GameId) || userIds.Contains(reservation.UserId)).ToArrayAsync());
        await db.SaveChangesAsync();
        db.Games.RemoveRange(games);
        db.PlayerRatings.RemoveRange(await db.PlayerRatings.Where(rating => userIds.Contains(rating.UserId)).ToArrayAsync());
        db.UserRoles.RemoveRange(await db.UserRoles.Where(role => userIds.Contains(role.UserId)).ToArrayAsync());
        await db.SaveChangesAsync();
        db.Users.RemoveRange(await db.Users.Where(user => userIds.Contains(user.Id)).ToArrayAsync());
        await db.SaveChangesAsync();
    }

    private static async Task RemoveDirectGameReservationFixtureDataAsync(ChessDbContext db, IReadOnlyCollection<Guid> userIds)
    {
        var gameIds = await db.Games.Where(game => userIds.Contains(game.WhitePlayerId) || userIds.Contains(game.BlackPlayerId)).Select(game => game.Id).ToArrayAsync();
        db.ActiveGameParticipants.RemoveRange(await db.ActiveGameParticipants.Where(item => gameIds.Contains(item.GameId) || userIds.Contains(item.UserId)).ToArrayAsync());
        db.GameMoves.RemoveRange(await db.GameMoves.Where(move => gameIds.Contains(move.GameId)).ToArrayAsync());
        db.RatingChanges.RemoveRange(await db.RatingChanges.Where(change => gameIds.Contains(change.GameId) || userIds.Contains(change.UserId)).ToArrayAsync());
        db.Games.RemoveRange(await db.Games.Where(game => gameIds.Contains(game.Id)).ToArrayAsync());
        db.UserRoles.RemoveRange(await db.UserRoles.Where(role => userIds.Contains(role.UserId)).ToArrayAsync());
        await db.SaveChangesAsync();
        db.Users.RemoveRange(await db.Users.Where(user => userIds.Contains(user.Id)).ToArrayAsync());
        await db.SaveChangesAsync();
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task PublicEnrollment_AllowsOnlyOneConcurrentStudentWhenCapacityIsOne()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddMetrics();
        services.AddChessInfrastructure(configuration);
        services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        services.AddSingleton<RecordingNotificationPublisher>();
        services.AddSingleton<IRealtimeNotificationPublisher>(provider => provider.GetRequiredService<RecordingNotificationPublisher>());
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"sql-capacity-owner-{Guid.NewGuid():N}@local.test", "SQL capacity owner", now);
        var firstStudent = UserAccount.Create($"sql-capacity-first-{Guid.NewGuid():N}@local.test", "SQL capacity first", now);
        var secondStudent = UserAccount.Create($"sql-capacity-second-{Guid.NewGuid():N}@local.test", "SQL capacity second", now);
        var academy = Academy.Create($"SQL-CAP-{Guid.NewGuid():N}", "Academia concurrencia SQL", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SQL-CAP-C-{Guid.NewGuid():N}", "Curso concurrencia SQL", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta concurrencia SQL", null, now.AddDays(1), now.AddDays(30), 25m, 3, 1, null);
        offering.SetPublication(true);
        var userIds = new[] { owner.Id, firstStudent.Id, secondStudent.Id };

        try
        {
            await using (var scope = provider.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(owner, firstStudent, secondStudent);
                db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering);
                await db.SaveChangesAsync();
            }

            async Task<EnrollmentOutcome> EnrollAsync(Guid studentId)
            {
                try
                {
                    await using var scope = provider.CreateAsyncScope();
                    var learning = scope.ServiceProvider.GetRequiredService<IStudentLearningService>();
                    var enrollment = await learning.EnrollInPublicOfferingAsync(offering.Id, studentId, CancellationToken.None);
                    return EnrollmentOutcome.Accepted(enrollment.Id);
                }
                catch (DomainException exception)
                {
                    return EnrollmentOutcome.Rejected(exception.Code);
                }
            }

            var outcomes = await Task.WhenAll(EnrollAsync(firstStudent.Id), EnrollAsync(secondStudent.Id));
            var acceptedEnrollment = Assert.Single(outcomes, item => item.IsAccepted);
            Assert.Single(outcomes, item => item.ErrorCode == "learning.offering_full");

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var enrollments = await verificationDb.Enrollments.Where(item => item.OfferingId == offering.Id).ToArrayAsync();
            Assert.Single(enrollments);
            Assert.Contains(enrollments[0].StudentUserId, new[] { firstStudent.Id, secondStudent.Id });
            Assert.Equal(acceptedEnrollment.EnrollmentId, enrollments[0].Id);

            async Task<StudentPaymentDto> SubmitPaymentAsync(string reference)
            {
                await using var scope = provider.CreateAsyncScope();
                var learning = scope.ServiceProvider.GetRequiredService<IStudentLearningService>();
                return await learning.SubmitEnrollmentPaymentAsync(new SubmitEnrollmentPaymentRequest(enrollments[0].Id, reference, null), enrollments[0].StudentUserId, CancellationToken.None);
            }

            var payments = await Task.WhenAll(SubmitPaymentAsync("SQL-PAYMENT-ONE"), SubmitPaymentAsync("SQL-PAYMENT-TWO"));
            Assert.Equal(payments[0].PaymentId, payments[1].PaymentId);
            var storedPayments = await verificationDb.EnrollmentPayments.Where(item => item.EnrollmentId == enrollments[0].Id).ToArrayAsync();
            Assert.Single(storedPayments); Assert.Equal(PaymentStatus.Submitted, storedPayments[0].Status);

            async Task<AcademyPaymentDto> ApprovePaymentAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                var paymentService = scope.ServiceProvider.GetRequiredService<IAcademyPaymentService>();
                return await paymentService.ReviewAsync(storedPayments[0].Id, new ReviewEnrollmentPaymentRequest(true, "Concurrent SQL approval"), owner.Id, CancellationToken.None);
            }

            var approvedPayments = await Task.WhenAll(ApprovePaymentAsync(), ApprovePaymentAsync());
            Assert.All(approvedPayments, item => Assert.Equal("Approved", item.Status));
            verificationDb.ChangeTracker.Clear();
            Assert.Equal(EnrollmentStatus.Active, (await verificationDb.Enrollments.SingleAsync(item => item.Id == enrollments[0].Id)).Status);
            var paymentNotifications = await verificationDb.UserNotifications.AsNoTracking().Where(item => item.RecipientUserId == enrollments[0].StudentUserId && item.Type == "payment.approved").ToArrayAsync();
            Assert.Single(paymentNotifications);
            Assert.Single(await verificationDb.NotificationOutboxMessages.AsNoTracking().Where(item => item.UserNotificationId == paymentNotifications[0].Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var notifications = await db.UserNotifications.Where(item => userIds.Contains(item.RecipientUserId)).ToArrayAsync();
            var notificationIds = notifications.Select(item => item.Id).ToArray();
            db.NotificationOutboxMessages.RemoveRange(await db.NotificationOutboxMessages.Where(item => notificationIds.Contains(item.UserNotificationId)).ToArrayAsync());
            db.UserNotifications.RemoveRange(notifications);
            db.EnrollmentPayments.RemoveRange(await db.EnrollmentPayments.Where(item => item.AcademyId == academy.Id).ToArrayAsync());
            db.Enrollments.RemoveRange(await db.Enrollments.Where(item => item.OfferingId == offering.Id).ToArrayAsync());
            db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(item => item.Id == offering.Id).ToArrayAsync());
            db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(item => item.Id == course.Id).ToArrayAsync());
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task NotificationOutbox_DeliversOnlyOnceWhenTwoSqlServerDispatchersRace()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddMetrics();
        services.AddChessInfrastructure(configuration);
        services.AddSingleton<RecordingNotificationPublisher>();
        services.AddSingleton<IRealtimeNotificationPublisher>(provider => provider.GetRequiredService<RecordingNotificationPublisher>());
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var recipient = UserAccount.Create($"sql-outbox-recipient-{Guid.NewGuid():N}@local.test", "SQL outbox recipient", now);
        var notification = UserNotification.Create(recipient.Id, "classroom.open", "Aula abierta", "Tu aula está disponible.", "/academias", now);
        var outbox = NotificationOutboxMessage.Create(notification, now);
        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(recipient);
                db.UserNotifications.Add(notification);
                db.NotificationOutboxMessages.Add(outbox);
                await db.SaveChangesAsync();
            }

            async Task<int> DispatchAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>().DispatchBatchAsync(CancellationToken.None);
            }

            var deliveries = await Task.WhenAll(DispatchAsync(), DispatchAsync());
            Assert.Equal(1, deliveries.Sum());
            var publisher = provider.GetRequiredService<RecordingNotificationPublisher>();
            Assert.Single(publisher.Messages);
            Assert.Equal(notification.Id, publisher.Messages.Single().Notification.Id);

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var stored = await verificationDb.NotificationOutboxMessages.SingleAsync(item => item.Id == outbox.Id);
            Assert.NotNull(stored.DeliveredAtUtc);
            Assert.Null(stored.DispatchLeaseId);
            Assert.Equal(0, stored.AttemptCount);
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.NotificationOutboxMessages.RemoveRange(await db.NotificationOutboxMessages.Where(item => item.Id == outbox.Id).ToArrayAsync());
            db.UserNotifications.RemoveRange(await db.UserNotifications.Where(item => item.Id == notification.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == recipient.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == recipient.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TrainingPuzzle_AllowsOnlyOneConcurrentAttemptAtTheConfiguredLimit()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddMetrics();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var student = UserAccount.Create($"sql-training-student-{Guid.NewGuid():N}@local.test", "SQL training student", now);
        var topic = Chess.Domain.Backoffice.PuzzleTopic.Create($"SQL-TRAINING-T-{Guid.NewGuid():N}", "SQL training topic", null, 0, Chess.Domain.Backoffice.PublicationStatus.Active, now);
        var puzzle = Chess.Domain.Backoffice.Puzzle.Create(topic.Id, $"SQL-TRAINING-P-{Guid.NewGuid():N}", "SQL training puzzle", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, Chess.Domain.Backoffice.PublicationStatus.Active, now, 1);
        var replayPuzzle = Chess.Domain.Backoffice.Puzzle.Create(topic.Id, $"SQL-TRAINING-REPLAY-{Guid.NewGuid():N}", "SQL training replay puzzle", null, 1, null, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, Chess.Domain.Backoffice.PublicationStatus.Active, now, 1);
        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(student); db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle);
                await db.SaveChangesAsync();
            }

            async Task<TrainingAttemptOutcome> SubmitAsync()
            {
                try
                {
                    await using var scope = provider.CreateAsyncScope();
                    var training = scope.ServiceProvider.GetRequiredService<ITrainingService>();
                    var attempt = await training.SubmitAttemptAsync(puzzle.Id, new SubmitTrainingPuzzleAttemptRequest("a2a3"), student.Id, CancellationToken.None);
                    return TrainingAttemptOutcome.Accepted(attempt.AttemptNumber);
                }
                catch (DomainException exception)
                {
                    return TrainingAttemptOutcome.Rejected(exception.Code);
                }
            }

            var outcomes = await Task.WhenAll(SubmitAsync(), SubmitAsync());
            Assert.Single(outcomes, outcome => outcome.IsAccepted && outcome.AttemptNumber == 1);
            Assert.Single(outcomes, outcome => outcome.ErrorCode == "training.attempt_limit_reached");

            await using (var replaySetupScope = provider.CreateAsyncScope())
            {
                var replaySetupDb = replaySetupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                replaySetupDb.Puzzles.Add(replayPuzzle);
                await replaySetupDb.SaveChangesAsync();
            }
            var commandId = Guid.NewGuid();
            async Task<TrainingPuzzleAttemptDto> ReplayAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITrainingService>().SubmitAttemptAsync(replayPuzzle.Id, new SubmitTrainingPuzzleAttemptRequest("a2a3", commandId), student.Id, CancellationToken.None);
            }
            var replays = await Task.WhenAll(ReplayAsync(), ReplayAsync());
            Assert.Equal(1, replays[0].AttemptNumber);
            Assert.Equal(1, replays[1].AttemptNumber);
            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.TrainingPuzzleAttempts.Where(item => item.PuzzleId == puzzle.Id && item.UserId == student.Id).ToArrayAsync());
            var replayAttempt = Assert.Single(await verificationDb.TrainingPuzzleAttempts.Where(item => item.PuzzleId == replayPuzzle.Id && item.UserId == student.Id).ToArrayAsync());
            Assert.Equal(commandId, replayAttempt.CommandId);
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.TrainingPuzzleAttempts.RemoveRange(await db.TrainingPuzzleAttempts.Where(item => item.PuzzleId == puzzle.Id || item.PuzzleId == replayPuzzle.Id).ToArrayAsync());
            db.Puzzles.RemoveRange(await db.Puzzles.Where(item => item.Id == puzzle.Id || item.Id == replayPuzzle.Id).ToArrayAsync());
            db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(item => item.Id == topic.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == student.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == student.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TournamentRegistration_AllowsOnlyTheConfiguredConcurrentCapacity()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var tournament = Chess.Domain.Backoffice.Tournament.Create($"SQL-TOURNAMENT-{Guid.NewGuid():N}", "SQL tournament capacity", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3500, 2, 2, "Public", minimumGames: 0);
        var players = Enumerable.Range(1, 3).Select(index => UserAccount.Create($"sql-tournament-{index}-{Guid.NewGuid():N}@local.test", $"SQL tournament player {index}", now)).ToArray();
        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Tournaments.Add(tournament); db.Users.AddRange(players);
                await db.SaveChangesAsync();
            }

            async Task<TournamentRegistrationOutcome> RegisterAsync(Guid userId)
            {
                try
                {
                    await using var scope = provider.CreateAsyncScope();
                    var tournaments = scope.ServiceProvider.GetRequiredService<ITournamentService>();
                    var registration = await tournaments.RegisterAsync(tournament.Id, userId, CancellationToken.None);
                    return TournamentRegistrationOutcome.Accepted(registration.ParticipantId);
                }
                catch (DomainException exception)
                {
                    return TournamentRegistrationOutcome.Rejected(exception.Code);
                }
            }

            var outcomes = await Task.WhenAll(players.Select(player => RegisterAsync(player.Id)));
            Assert.Equal(2, outcomes.Count(outcome => outcome.IsAccepted));
            Assert.Single(outcomes, outcome => outcome.ErrorCode == "tournament.full");
            Assert.Equal(2, outcomes.Where(outcome => outcome.IsAccepted).Select(outcome => outcome.ParticipantId).Distinct().Count());
            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(2, await verificationDb.TournamentParticipants.CountAsync(item => item.TournamentId == tournament.Id && item.Status == Chess.Domain.Backoffice.PublicationStatus.Active));
            Assert.Equal(2, await verificationDb.TournamentParticipants.CountAsync(item => item.TournamentId == tournament.Id));
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.TournamentParticipants.RemoveRange(await db.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.Tournaments.RemoveRange(await db.Tournaments.Where(item => item.Id == tournament.Id).ToArrayAsync());
            var playerIds = players.Select(player => player.Id).ToArray();
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => playerIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => playerIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TournamentRegistration_ConcurrentReplayPersistsOneParticipantAndReturnsOneIdentity()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var tournament = Chess.Domain.Backoffice.Tournament.Create($"SQL-REPLAY-{Guid.NewGuid():N}", "SQL tournament replay", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3500, 2, 20, "Public", minimumGames: 0);
        var player = UserAccount.Create($"sql-tournament-replay-{Guid.NewGuid():N}@local.test", "SQL tournament replay player", now);
        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Tournaments.Add(tournament);
                db.Users.Add(player);
                await db.SaveChangesAsync();
            }

            async Task<TournamentRegistrationDto> RegisterAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITournamentService>()
                    .RegisterAsync(tournament.Id, player.Id, CancellationToken.None);
            }

            var results = await Task.WhenAll(RegisterAsync(), RegisterAsync());
            Assert.Equal(results[0].ParticipantId, results[1].ParticipantId);
            Assert.All(results, item => Assert.Equal(1, item.RegisteredPlayers));

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.TournamentParticipants.Where(item => item.TournamentId == tournament.Id && item.UserId == player.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.TournamentParticipants.RemoveRange(await db.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.Tournaments.RemoveRange(await db.Tournaments.Where(item => item.Id == tournament.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == player.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == player.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TournamentStart_ConcurrentRequestsPersistOneRoundAndOnePairing()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-start-admin-{Guid.NewGuid():N}@local.test", "SQL tournament administrator", now);
        var white = UserAccount.Create($"sql-start-white-{Guid.NewGuid():N}@local.test", "SQL tournament white", now);
        var black = UserAccount.Create($"sql-start-black-{Guid.NewGuid():N}@local.test", "SQL tournament black", now);
        var tournament = Chess.Domain.Backoffice.Tournament.Create($"SQL-START-{Guid.NewGuid():N}", "SQL tournament concurrent start", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 1, 0, 3500, 2, 2, "Public");
        var userIds = new[] { administrator.Id, white.Id, black.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(administrator, white, black);
                db.Tournaments.Add(tournament);
                db.TournamentParticipants.AddRange(TournamentParticipant.Create(tournament.Id, white.Id), TournamentParticipant.Create(tournament.Id, black.Id));
                await db.SaveChangesAsync();
            }

            async Task<TournamentRoundDto> StartAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITournamentOperationsService>()
                    .StartAsync(tournament.Id, administrator.Id, CancellationToken.None);
            }

            var rounds = await Task.WhenAll(StartAsync(), StartAsync());
            Assert.Equal(rounds[0].Id, rounds[1].Id);
            var pairing = Assert.Single(rounds[0].Pairings);
            Assert.NotNull(pairing.GameId);

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            Assert.Single(await verificationDb.TournamentPairings.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            Assert.Single(await verificationDb.Games.Where(item => item.Id == pairing.GameId).ToArrayAsync());
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var pairings = await db.TournamentPairings.Where(item => item.TournamentId == tournament.Id).ToArrayAsync();
            var gameIds = pairings.Where(item => item.GameId.HasValue).Select(item => item.GameId!.Value).ToArray();
            db.TournamentPairings.RemoveRange(pairings);
            db.TournamentRounds.RemoveRange(await db.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.Games.RemoveRange(await db.Games.Where(item => gameIds.Contains(item.Id)).ToArrayAsync());
            db.TournamentParticipants.RemoveRange(await db.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.Tournaments.RemoveRange(await db.Tournaments.Where(item => item.Id == tournament.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ArenaLobby_ConcurrentHeartbeatsCreateOneGameAndAssignBothParticipants()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-arena-admin-{Guid.NewGuid():N}@local.test", "SQL Arena administrator", now);
        var first = UserAccount.Create($"sql-arena-first-{Guid.NewGuid():N}@local.test", "SQL Arena first", now);
        var second = UserAccount.Create($"sql-arena-second-{Guid.NewGuid():N}@local.test", "SQL Arena second", now);
        var tournament = Chess.Domain.Backoffice.Tournament.Create($"SQL-ARENA-{Guid.NewGuid():N}", "SQL Arena concurrent lobby", now.AddMinutes(-1), now.AddHours(1), "Arena", "Standard", "Standard", 600, 0, 5, 0, 3500, 2, 2, "Public");
        var userIds = new[] { administrator.Id, first.Id, second.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(administrator, first, second);
                db.Tournaments.Add(tournament);
                db.TournamentParticipants.AddRange(TournamentParticipant.Create(tournament.Id, first.Id), TournamentParticipant.Create(tournament.Id, second.Id));
                await db.SaveChangesAsync();
            }

            await using (var startScope = provider.CreateAsyncScope())
            {
                await startScope.ServiceProvider.GetRequiredService<IArenaTournamentService>().StartAsync(tournament.Id, administrator.Id, CancellationToken.None);
            }

            async Task<ArenaLobbyDto> HeartbeatAsync(Guid userId)
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<IArenaTournamentService>().HeartbeatAsync(tournament.Id, userId, CancellationToken.None);
            }

            await Task.WhenAll(HeartbeatAsync(first.Id), HeartbeatAsync(second.Id));

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var participants = await verificationDb.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToArrayAsync();
            Assert.Equal(2, participants.Length);
            var gameId = Assert.IsType<Guid>(participants[0].ActiveArenaGameId);
            Assert.All(participants, participant =>
            {
                Assert.Equal(gameId, participant.ActiveArenaGameId);
                Assert.False(participant.IsInArenaLobby);
            });
            Assert.Single(await verificationDb.Games.Where(item => item.Id == gameId).ToArrayAsync());
            Assert.Single(await verificationDb.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            var pairing = Assert.Single(await verificationDb.TournamentPairings.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            Assert.Equal(gameId, pairing.GameId);
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var pairings = await db.TournamentPairings.Where(item => item.TournamentId == tournament.Id).ToArrayAsync();
            var gameIds = pairings.Where(item => item.GameId.HasValue).Select(item => item.GameId!.Value).ToArray();
            db.TournamentPairings.RemoveRange(pairings);
            db.TournamentRounds.RemoveRange(await db.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.TournamentParticipants.RemoveRange(await db.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.Games.RemoveRange(await db.Games.Where(item => gameIds.Contains(item.Id)).ToArrayAsync());
            db.Tournaments.RemoveRange(await db.Tournaments.Where(item => item.Id == tournament.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TournamentCancellation_ConcurrentRequestsPersistOneCancelledTournament()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var tournament = Chess.Domain.Backoffice.Tournament.Create($"SQL-CANCEL-{Guid.NewGuid():N}", "SQL tournament cancellation", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 1, 0, 3500, 2, 2, "Public");
        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Tournaments.Add(tournament);
                await db.SaveChangesAsync();
            }

            async Task CancelAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ITournamentOperationsService>()
                    .CancelAsync(tournament.Id, Guid.NewGuid(), CancellationToken.None);
            }

            await Task.WhenAll(CancelAsync(), CancelAsync());

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(TournamentStatus.Cancelled, (await verificationDb.Tournaments.SingleAsync(item => item.Id == tournament.Id)).Status);
            Assert.Empty(await verificationDb.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.RemoveRange(await db.Tournaments.Where(item => item.Id == tournament.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task DirectChallenge_ConcurrentCancellationsReturnOneDurableCancelledChallenge()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<GameChallengeService>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"sql-challenge-cancel-challenger-{Guid.NewGuid():N}@local.test", "SQL challenger", now);
        var opponent = UserAccount.Create($"sql-challenge-cancel-opponent-{Guid.NewGuid():N}@local.test", "SQL opponent", now);
        var challenge = Chess.Domain.Games.GameChallenge.Create(challenger.Id, opponent.Id, "5+3", now, now.AddMinutes(30));
        var userIds = new[] { challenger.Id, opponent.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(challenger, opponent);
                db.GameChallenges.Add(challenge);
                await db.SaveChangesAsync();
            }

            async Task<GameChallengeDto> CancelAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<GameChallengeService>().CancelAsync(challenger.Id, challenge.Id, CancellationToken.None);
            }

            var results = await Task.WhenAll(CancelAsync(), CancelAsync());
            Assert.All(results, result => Assert.Equal("Cancelled", result.Status));
            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(Chess.Domain.Games.GameChallengeStatus.Cancelled, (await verificationDb.GameChallenges.SingleAsync(item => item.Id == challenge.Id)).Status);
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.GameChallenges.RemoveRange(await db.GameChallenges.Where(item => item.Id == challenge.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task DirectChallenge_ConcurrentCreatesReturnOneDurableRequestAndNotification()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<GameChallengeService>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"sql-challenge-create-challenger-{Guid.NewGuid():N}@local.test", "SQL challenger", now);
        var opponent = UserAccount.Create($"sql-challenge-create-opponent-{Guid.NewGuid():N}@local.test", "SQL opponent", now);
        var userIds = new[] { challenger.Id, opponent.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(challenger, opponent);
                await db.SaveChangesAsync();
            }

            async Task<GameChallengeDto> CreateAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<GameChallengeService>()
                    .CreateAsync(challenger.Id, new CreateGameChallengeRequest(opponent.Id, "5+3"), CancellationToken.None);
            }

            var results = await Task.WhenAll(CreateAsync(), CreateAsync());
            Assert.Single(results.Select(item => item.Id).Distinct());

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var stored = await verificationDb.GameChallenges.Where(item => item.ChallengerUserId == challenger.Id && item.OpponentUserId == opponent.Id).ToArrayAsync();
            Assert.Single(stored);
            Assert.Equal(Chess.Domain.Games.GameChallengeStatus.Pending, stored[0].Status);
            var notification = Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == opponent.Id && item.Type == "game.challenge_requested").ToArrayAsync());
            Assert.Single(await verificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var notifications = await db.UserNotifications.Where(item => userIds.Contains(item.RecipientUserId)).ToArrayAsync();
            var notificationIds = notifications.Select(item => item.Id).ToArray();
            db.NotificationOutboxMessages.RemoveRange(await db.NotificationOutboxMessages.Where(item => notificationIds.Contains(item.UserNotificationId)).ToArrayAsync());
            db.UserNotifications.RemoveRange(notifications);
            db.GameChallenges.RemoveRange(await db.GameChallenges.Where(item => item.ChallengerUserId == challenger.Id || item.OpponentUserId == opponent.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task AdministrativeChallengeCancellation_ConcurrentRequestsReturnOneDurableCancelledChallenge()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddScoped<GameChallengeService>();
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var challenger = UserAccount.Create($"sql-admin-challenge-owner-{Guid.NewGuid():N}@local.test", "SQL challenger", now); var opponent = UserAccount.Create($"sql-admin-challenge-opponent-{Guid.NewGuid():N}@local.test", "SQL opponent", now); var challenge = Chess.Domain.Games.GameChallenge.Create(challenger.Id, opponent.Id, "5+3", now, now.AddMinutes(30)); var userIds = new[] { challenger.Id, opponent.Id };
        try
        {
            await using (var setup = provider.CreateAsyncScope()) { var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.AddRange(challenger, opponent); db.GameChallenges.Add(challenge); await db.SaveChangesAsync(); }
            async Task<GameChallengeDto> CancelAsync() { await using var scope = provider.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<GameChallengeService>().CancelForAdministrationAsync(challenge.Id, CancellationToken.None); }
            var results = await Task.WhenAll(CancelAsync(), CancelAsync()); Assert.All(results, result => Assert.Equal("Cancelled", result.Status));
            await using var verification = provider.CreateAsyncScope(); Assert.Equal(Chess.Domain.Games.GameChallengeStatus.Cancelled, (await verification.ServiceProvider.GetRequiredService<ChessDbContext>().GameChallenges.SingleAsync(item => item.Id == challenge.Id)).Status);
        }
        finally { await using var cleanup = provider.CreateAsyncScope(); var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>(); db.GameChallenges.RemoveRange(await db.GameChallenges.Where(item => item.Id == challenge.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync()); await db.SaveChangesAsync(); }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TournamentStartAndCancellation_RaceLeavesOneCoherentDurableLifecycle()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-lifecycle-admin-{Guid.NewGuid():N}@local.test", "SQL lifecycle administrator", now);
        var white = UserAccount.Create($"sql-lifecycle-white-{Guid.NewGuid():N}@local.test", "SQL lifecycle white", now);
        var black = UserAccount.Create($"sql-lifecycle-black-{Guid.NewGuid():N}@local.test", "SQL lifecycle black", now);
        var tournament = Chess.Domain.Backoffice.Tournament.Create($"SQL-LIFECYCLE-{Guid.NewGuid():N}", "SQL tournament lifecycle race", now.AddHours(1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 1, 0, 3500, 2, 2, "Public");
        var userIds = new[] { administrator.Id, white.Id, black.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(administrator, white, black);
                db.Tournaments.Add(tournament);
                db.TournamentParticipants.AddRange(TournamentParticipant.Create(tournament.Id, white.Id), TournamentParticipant.Create(tournament.Id, black.Id));
                await db.SaveChangesAsync();
            }

            async Task<string?> StartAsync()
            {
                try
                {
                    await using var scope = provider.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<ITournamentOperationsService>().StartAsync(tournament.Id, administrator.Id, CancellationToken.None);
                    return null;
                }
                catch (DomainException exception) { return exception.Code; }
            }

            async Task<string?> CancelAsync()
            {
                try
                {
                    await using var scope = provider.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<ITournamentOperationsService>().CancelAsync(tournament.Id, administrator.Id, CancellationToken.None);
                    return null;
                }
                catch (DomainException exception) { return exception.Code; }
            }

            var outcomes = await Task.WhenAll(StartAsync(), CancelAsync());
            Assert.Single(outcomes, outcome => outcome is null);
            Assert.Single(outcomes, outcome => outcome is "tournament.cannot_start" or "tournament.cannot_cancel");

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var persisted = await verificationDb.Tournaments.SingleAsync(item => item.Id == tournament.Id);
            var rounds = await verificationDb.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync();
            var pairings = await verificationDb.TournamentPairings.Where(item => item.TournamentId == tournament.Id).ToArrayAsync();
            if (persisted.Status == TournamentStatus.Cancelled)
            {
                Assert.Empty(rounds);
                Assert.Empty(pairings);
            }
            else
            {
                Assert.Equal(TournamentStatus.Running, persisted.Status);
                Assert.Single(rounds);
                Assert.Single(pairings);
                Assert.NotNull(pairings[0].GameId);
            }
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var pairings = await db.TournamentPairings.Where(item => item.TournamentId == tournament.Id).ToArrayAsync();
            var gameIds = pairings.Where(item => item.GameId.HasValue).Select(item => item.GameId!.Value).ToArray();
            db.TournamentPairings.RemoveRange(pairings);
            db.TournamentRounds.RemoveRange(await db.TournamentRounds.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.Games.RemoveRange(await db.Games.Where(item => gameIds.Contains(item.Id)).ToArrayAsync());
            db.TournamentParticipants.RemoveRange(await db.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.Tournaments.RemoveRange(await db.Tournaments.Where(item => item.Id == tournament.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task FinishedGame_ConcurrentReadsSettleEloOnceAndReturnTheDurableSnapshot()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<GameService>();
        services.AddSingleton<IGameRealtimePublisher, NoopGameRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"sql-late-settle-white-{Guid.NewGuid():N}@local.test", "SQL late settle white", now);
        var black = UserAccount.Create($"sql-late-settle-black-{Guid.NewGuid():N}@local.test", "SQL late settle black", now);
        var game = Chess.Domain.Games.Game.Create(white.Id, black.Id, "standard", "10+0", 600_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        game.Resign(white.Id, now.AddSeconds(1));
        var userIds = new[] { white.Id, black.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(white, black);
                db.Games.Add(game);
                await db.SaveChangesAsync();
            }

            async Task<GameDto> GetAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<GameService>().GetAsync(game.Id, white.Id, CancellationToken.None);
            }

            var snapshots = await Task.WhenAll(GetAsync(), GetAsync());
            Assert.All(snapshots, snapshot =>
            {
                Assert.Equal("Finished", snapshot.Status);
                Assert.Equal("0-1", snapshot.Result);
            });

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var changes = await verificationDb.RatingChanges.Where(item => item.GameId == game.Id).ToArrayAsync();
            Assert.Equal(2, changes.Length);
            Assert.Equal(2, changes.Select(item => item.UserId).Distinct().Count());
            var ratings = await verificationDb.PlayerRatings.Where(item => userIds.Contains(item.UserId)).ToDictionaryAsync(item => item.UserId);
            Assert.Equal(1, ratings[white.Id].GamesPlayed);
            Assert.Equal(1, ratings[black.Id].GamesPlayed);
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.RatingChanges.RemoveRange(await db.RatingChanges.Where(item => item.GameId == game.Id).ToArrayAsync());
            db.PlayerRatings.RemoveRange(await db.PlayerRatings.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Games.RemoveRange(await db.Games.Where(item => item.Id == game.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task BattleRush_ConcurrentAnswersFromBothParticipantsRetainBothScores()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"sql-battle-both-challenger-{Guid.NewGuid():N}@local.test", "SQL battle challenger", now);
        var opponent = UserAccount.Create($"sql-battle-both-opponent-{Guid.NewGuid():N}@local.test", "SQL battle opponent", now);
        var topic = PuzzleTopic.Create($"SQL-BATTLE-BOTH-T-{Guid.NewGuid():N}", "SQL Battle topic both", null, 0, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"SQL-BATTLE-BOTH-P-{Guid.NewGuid():N}", "SQL Battle puzzle both", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Battle", null, PublicationStatus.Active, now);
        var battle = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(10, 3, 3, now), now);
        battle.Start(opponent.Id, now.AddSeconds(1));
        var battlePuzzle = BattleRushPuzzle.Create(battle.Id, puzzle.Id, 0);
        var userIds = new[] { challenger.Id, opponent.Id };

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(challenger, opponent);
                db.PuzzleTopics.Add(topic);
                db.Puzzles.Add(puzzle);
                db.BattleRushes.Add(battle);
                db.BattleRushPuzzles.Add(battlePuzzle);
                await db.SaveChangesAsync();
            }

            async Task<BattleRushAttemptResultDto> SubmitAsync(Guid userId)
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITrainingService>().SubmitBattleAttemptAsync(battle.Id, new SubmitBattleRushAttemptRequest(puzzle.Id, "e2e4"), userId, CancellationToken.None);
            }

            var results = await Task.WhenAll(SubmitAsync(challenger.Id), SubmitAsync(opponent.Id));
            Assert.All(results, result => Assert.True(result.IsCorrect));

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(2, await verificationDb.BattleRushAttempts.CountAsync(item => item.BattleRushId == battle.Id && item.PuzzleId == puzzle.Id));
            var persistedBattle = await verificationDb.BattleRushes.SingleAsync(item => item.Id == battle.Id);
            Assert.Equal(1, persistedBattle.ChallengerCorrectAnswers);
            Assert.Equal(1, persistedBattle.OpponentCorrectAnswers);
            Assert.Equal(BattleRushStatus.Running, persistedBattle.Status);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.BattleRushAttempts.RemoveRange(await db.BattleRushAttempts.Where(item => item.BattleRushId == battle.Id).ToArrayAsync());
            db.BattleRushPuzzles.RemoveRange(await db.BattleRushPuzzles.Where(item => item.BattleRushId == battle.Id).ToArrayAsync());
            db.BattleRushes.RemoveRange(await db.BattleRushes.Where(item => item.Id == battle.Id).ToArrayAsync());
            db.Puzzles.RemoveRange(await db.Puzzles.Where(item => item.Id == puzzle.Id).ToArrayAsync());
            db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(item => item.Id == topic.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task BattleRush_ConcurrentReplayOfTheSameAttemptPersistsOneAnswerAndReturnsTheDurableResult()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"sql-battle-challenger-{Guid.NewGuid():N}@local.test", "SQL battle challenger", now);
        var opponent = UserAccount.Create($"sql-battle-opponent-{Guid.NewGuid():N}@local.test", "SQL battle opponent", now);
        var topic = PuzzleTopic.Create($"SQL-BATTLE-T-{Guid.NewGuid():N}", "SQL Battle topic", null, 0, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"SQL-BATTLE-P-{Guid.NewGuid():N}", "SQL Battle puzzle", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Battle", null, PublicationStatus.Active, now);
        var battle = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(10, 2, 2, now), now);
        battle.Start(opponent.Id, now.AddSeconds(1));
        var battlePuzzle = BattleRushPuzzle.Create(battle.Id, puzzle.Id, 0);
        var userIds = new[] { challenger.Id, opponent.Id };

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(challenger, opponent);
                db.PuzzleTopics.Add(topic);
                db.Puzzles.Add(puzzle);
                db.BattleRushes.Add(battle);
                db.BattleRushPuzzles.Add(battlePuzzle);
                await db.SaveChangesAsync();
            }

            async Task<BattleRushAttemptResultDto> SubmitAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITrainingService>().SubmitBattleAttemptAsync(battle.Id, new SubmitBattleRushAttemptRequest(puzzle.Id, " e2 e4 "), challenger.Id, CancellationToken.None);
            }

            var results = await Task.WhenAll(SubmitAsync(), SubmitAsync());
            Assert.All(results, result => Assert.True(result.IsCorrect));
            Assert.All(results, result => Assert.Equal(battle.Id, result.Battle.Id));

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.BattleRushAttempts.Where(item => item.BattleRushId == battle.Id && item.PuzzleId == puzzle.Id && item.UserId == challenger.Id).ToArrayAsync());
            var persistedBattle = await verificationDb.BattleRushes.SingleAsync(item => item.Id == battle.Id);
            Assert.Equal(1, persistedBattle.ChallengerCorrectAnswers);
            Assert.Equal(BattleRushStatus.Running, persistedBattle.Status);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.BattleRushAttempts.RemoveRange(await db.BattleRushAttempts.Where(item => item.BattleRushId == battle.Id).ToArrayAsync());
            db.BattleRushPuzzles.RemoveRange(await db.BattleRushPuzzles.Where(item => item.BattleRushId == battle.Id).ToArrayAsync());
            db.BattleRushes.RemoveRange(await db.BattleRushes.Where(item => item.Id == battle.Id).ToArrayAsync());
            db.Puzzles.RemoveRange(await db.Puzzles.Where(item => item.Id == puzzle.Id).ToArrayAsync());
            db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(item => item.Id == topic.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task Rush_ConcurrentReplayOfTheSameAttemptPersistsOneAnswerAndReturnsTheDurableResult()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"sql-rush-player-{Guid.NewGuid():N}@local.test", "SQL Rush player", now);
        var topic = PuzzleTopic.Create($"SQL-RUSH-T-{Guid.NewGuid():N}", "SQL Rush topic", null, 0, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, $"SQL-RUSH-P-{Guid.NewGuid():N}", "SQL Rush puzzle", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Normal", null, PublicationStatus.Active, now);
        var rush = RushSession.Start(player.Id, BattleRushDifficulty.Normal, BattleRushConfiguration.Create(10, 2, 2, now), now);
        var rushPuzzle = RushPuzzle.Create(rush.Id, puzzle.Id, 0);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(player);
                db.PuzzleTopics.Add(topic);
                db.Puzzles.Add(puzzle);
                db.RushSessions.Add(rush);
                db.RushPuzzles.Add(rushPuzzle);
                await db.SaveChangesAsync();
            }

            async Task<RushAttemptResultDto> SubmitAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITrainingService>().SubmitRushAttemptAsync(rush.Id, new SubmitRushAttemptRequest(puzzle.Id, " e2 e4 "), player.Id, CancellationToken.None);
            }

            var results = await Task.WhenAll(SubmitAsync(), SubmitAsync());
            Assert.All(results, result => Assert.True(result.IsCorrect));
            Assert.All(results, result => Assert.Equal(rush.Id, result.Rush.Id));

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.RushAttempts.Where(item => item.RushSessionId == rush.Id && item.PuzzleId == puzzle.Id).ToArrayAsync());
            var persistedRush = await verificationDb.RushSessions.SingleAsync(item => item.Id == rush.Id);
            Assert.Equal(1, persistedRush.CorrectAnswers);
            Assert.Equal(RushStatus.Running, persistedRush.Status);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.RushAttempts.RemoveRange(await db.RushAttempts.Where(item => item.RushSessionId == rush.Id).ToArrayAsync());
            db.RushPuzzles.RemoveRange(await db.RushPuzzles.Where(item => item.RushSessionId == rush.Id).ToArrayAsync());
            db.RushSessions.RemoveRange(await db.RushSessions.Where(item => item.Id == rush.Id).ToArrayAsync());
            db.Puzzles.RemoveRange(await db.Puzzles.Where(item => item.Id == puzzle.Id).ToArrayAsync());
            db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(item => item.Id == topic.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == player.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == player.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task Rush_ConcurrentCreationDoesNotFreezeDuplicatePuzzlesWhenAlternativesExist()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"sql-rush-selection-{Guid.NewGuid():N}@local.test", "SQL Rush selection", now);
        var topic = PuzzleTopic.Create($"SQL-RUSH-SELECTION-T-{Guid.NewGuid():N}", "SQL Rush selection topic", null, 0, PublicationStatus.Active, now);
        var puzzleIds = new List<Guid>();
        var rushIds = new List<Guid>();
        try
        {
            BattleRushConfiguration? activeConfiguration;
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                activeConfiguration = await db.BattleRushConfigurations.AsNoTracking().SingleOrDefaultAsync(item => item.IsActive);
                if (activeConfiguration is null) return;
                var puzzles = Enumerable.Range(1, activeConfiguration.TargetExercises * 5).Select(index =>
                    Puzzle.Create(topic.Id, $"SQL-RUSH-SELECTION-P-{index}-{Guid.NewGuid():N}", $"SQL Rush selection puzzle {index}", null, index, null, "1. e4", "e2e4", "e2e4", "e2e4", "Normal", null, PublicationStatus.Active, now)).ToArray();
                puzzleIds.AddRange(puzzles.Select(item => item.Id));
                db.Users.Add(player); db.PuzzleTopics.Add(topic); db.Puzzles.AddRange(puzzles);
                await db.SaveChangesAsync();
            }

            async Task<RushDto> CreateAsync(Guid? commandId = null)
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITrainingService>().CreateRushAsync(new CreateRushRequest("Normal", commandId), player.Id, CancellationToken.None);
            }

            var replayCommandId = Guid.NewGuid();
            var replayed = await Task.WhenAll(CreateAsync(replayCommandId), CreateAsync(replayCommandId));
            Assert.Equal(replayed[0].Id, replayed[1].Id);
            rushIds.Add(replayed[0].Id);
            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => CreateAsync()));
            rushIds.AddRange(results.Select(item => item.Id));
            var distinctRushes = results.Append(replayed[0]).ToArray();
            Assert.Equal(distinctRushes.Sum(item => item.Puzzles.Count), distinctRushes.SelectMany(item => item.Puzzles).Select(item => item.Id).Distinct().Count());

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var frozen = await verificationDb.RushPuzzles.Where(item => rushIds.Contains(item.RushSessionId)).ToArrayAsync();
            Assert.Equal(activeConfiguration!.TargetExercises * 5, frozen.Length);
            Assert.Equal(frozen.Length, frozen.Select(item => item.PuzzleId).Distinct().Count());
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            var ownedRushIds = await db.RushSessions.Where(item => item.UserId == player.Id).Select(item => item.Id).ToArrayAsync();
            db.RushAttempts.RemoveRange(await db.RushAttempts.Where(item => ownedRushIds.Contains(item.RushSessionId)).ToArrayAsync());
            db.RushPuzzles.RemoveRange(await db.RushPuzzles.Where(item => ownedRushIds.Contains(item.RushSessionId)).ToArrayAsync());
            db.RushSessions.RemoveRange(await db.RushSessions.Where(item => ownedRushIds.Contains(item.Id)).ToArrayAsync());
            db.Puzzles.RemoveRange(await db.Puzzles.Where(item => puzzleIds.Contains(item.Id)).ToArrayAsync());
            db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(item => item.Id == topic.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == player.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == player.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task BattleRush_ConcurrentCreationDoesNotFreezeDuplicatePuzzlesWhenAlternativesExist()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"sql-battle-selection-challenger-{Guid.NewGuid():N}@local.test", "SQL Battle challenger", now);
        var opponent = UserAccount.Create($"sql-battle-selection-opponent-{Guid.NewGuid():N}@local.test", "SQL Battle opponent", now);
        var userIds = new[] { challenger.Id, opponent.Id };
        var topic = PuzzleTopic.Create($"SQL-BATTLE-SELECTION-T-{Guid.NewGuid():N}", "SQL Battle selection topic", null, 0, PublicationStatus.Active, now);
        var puzzleIds = new List<Guid>();
        var battleIds = new List<Guid>();
        try
        {
            BattleRushConfiguration? activeConfiguration;
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                activeConfiguration = await db.BattleRushConfigurations.AsNoTracking().SingleOrDefaultAsync(item => item.IsActive);
                if (activeConfiguration is null) return;
                var puzzles = Enumerable.Range(1, activeConfiguration.TargetExercises * 5).Select(index =>
                    Puzzle.Create(topic.Id, $"SQL-BATTLE-SELECTION-P-{index}-{Guid.NewGuid():N}", $"SQL Battle selection puzzle {index}", null, index, null, "1. e4", "e2e4", "e2e4", "e2e4", "Battle", null, PublicationStatus.Active, now)).ToArray();
                puzzleIds.AddRange(puzzles.Select(item => item.Id));
                db.Users.AddRange(challenger, opponent); db.PuzzleTopics.Add(topic); db.Puzzles.AddRange(puzzles);
                await db.SaveChangesAsync();
            }

            async Task<BattleRushDto> CreateAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITrainingService>().CreateBattleAsync(new CreateBattleRushRequest(opponent.Id, "Normal", "Friend"), challenger.Id, CancellationToken.None);
            }

            var commandId = Guid.NewGuid();
            async Task<BattleRushDto> ReplayAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITrainingService>().CreateBattleAsync(new CreateBattleRushRequest(opponent.Id, "Normal", "Friend", commandId), challenger.Id, CancellationToken.None);
            }

            var replays = await Task.WhenAll(ReplayAsync(), ReplayAsync());
            Assert.Equal(replays[0].Id, replays[1].Id);
            battleIds.Add(replays[0].Id);

            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => CreateAsync()));
            battleIds.AddRange(results.Select(item => item.Id));
            var distinctBattles = results.Append(replays[0]).ToArray();
            Assert.Equal(distinctBattles.Sum(item => item.Puzzles.Count), distinctBattles.SelectMany(item => item.Puzzles).Select(item => item.Id).Distinct().Count());

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var frozen = await verificationDb.BattleRushPuzzles.Where(item => battleIds.Contains(item.BattleRushId)).ToArrayAsync();
            Assert.Equal(activeConfiguration!.TargetExercises * 5, frozen.Length);
            Assert.Equal(frozen.Length, frozen.Select(item => item.PuzzleId).Distinct().Count());
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            var ownedBattleIds = await db.BattleRushes.Where(item => item.ChallengerUserId == challenger.Id || item.OpponentUserId == challenger.Id).Select(item => item.Id).ToArrayAsync();
            db.BattleRushAttempts.RemoveRange(await db.BattleRushAttempts.Where(item => ownedBattleIds.Contains(item.BattleRushId)).ToArrayAsync());
            db.BattleRushPuzzles.RemoveRange(await db.BattleRushPuzzles.Where(item => ownedBattleIds.Contains(item.BattleRushId)).ToArrayAsync());
            db.BattleRushes.RemoveRange(await db.BattleRushes.Where(item => ownedBattleIds.Contains(item.Id)).ToArrayAsync());
            db.Puzzles.RemoveRange(await db.Puzzles.Where(item => puzzleIds.Contains(item.Id)).ToArrayAsync());
            db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(item => item.Id == topic.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task BattleRushConfiguration_ConcurrentUpdatesPreserveOneRevisionAndRejectTheStaleWriter()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var options = new DbContextOptionsBuilder<ChessDbContext>().UseSqlServer(connectionString).Options;
        var now = DateTimeOffset.UtcNow;
        var configuration = BattleRushConfiguration.Create(3, 2, 2, now);
        configuration.Update(3, 2, 2, false, now.AddSeconds(1));
        try
        {
            await using (var setup = new ChessDbContext(options))
            {
                Assert.True(await setup.Database.CanConnectAsync());
                setup.BattleRushConfigurations.Add(configuration);
                await setup.SaveChangesAsync();
            }

            var initialRevision = configuration.Revision;
            var bothLoaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var loaded = 0;
            async Task<bool> UpdateAsync(int durationMinutes)
            {
                await using var scope = new ChessDbContext(options);
                var candidate = await scope.BattleRushConfigurations.SingleAsync(item => item.Id == configuration.Id);
                candidate.Update(durationMinutes, 2, 2, false, now.AddSeconds(durationMinutes));
                if (Interlocked.Increment(ref loaded) == 2) bothLoaded.SetResult();
                await bothLoaded.Task;
                try
                {
                    await scope.SaveChangesAsync();
                    return true;
                }
                catch (DbUpdateConcurrencyException)
                {
                    return false;
                }
            }

            var results = await Task.WhenAll(UpdateAsync(4), UpdateAsync(5));
            Assert.Single(results, result => result);
            Assert.Single(results, result => !result);

            await using var verification = new ChessDbContext(options);
            var persisted = await verification.BattleRushConfigurations.SingleAsync(item => item.Id == configuration.Id);
            Assert.Equal(initialRevision + 1, persisted.Revision);
            Assert.True(persisted.DurationMinutes is 4 or 5);
        }
        finally
        {
            await using var cleanup = new ChessDbContext(options);
            cleanup.BattleRushConfigurations.RemoveRange(await cleanup.BattleRushConfigurations.Where(item => item.Id == configuration.Id).ToArrayAsync());
            await cleanup.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task AdministrativeBattleRushCancellation_ConcurrentRequestsReturnOneDurableCancelledBattle()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"sql-admin-battle-challenger-{Guid.NewGuid():N}@local.test", "SQL battle challenger", now);
        var opponent = UserAccount.Create($"sql-admin-battle-opponent-{Guid.NewGuid():N}@local.test", "SQL battle opponent", now);
        var battle = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 2, 2, now), now);
        battle.Start(opponent.Id, now);
        var userIds = new[] { challenger.Id, opponent.Id };
        try
        {
            await using (var setup = provider.CreateAsyncScope()) { var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.AddRange(challenger, opponent); db.BattleRushes.Add(battle); await db.SaveChangesAsync(); }
            async Task<AdminBattleRushDto> CancelAsync() { await using var scope = provider.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<ITrainingService>().CancelBattleForAdministrationAsync(battle.Id, CancellationToken.None); }
            var results = await Task.WhenAll(CancelAsync(), CancelAsync());
            Assert.All(results, result => Assert.Equal("Cancelled", result.Status));
            await using var verification = provider.CreateAsyncScope();
            Assert.Equal(BattleRushStatus.Cancelled, (await verification.ServiceProvider.GetRequiredService<ChessDbContext>().BattleRushes.SingleAsync(item => item.Id == battle.Id)).Status);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope(); var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.BattleRushAttempts.RemoveRange(await db.BattleRushAttempts.Where(item => item.BattleRushId == battle.Id).ToArrayAsync());
            db.BattleRushPuzzles.RemoveRange(await db.BattleRushPuzzles.Where(item => item.BattleRushId == battle.Id).ToArrayAsync());
            db.BattleRushes.RemoveRange(await db.BattleRushes.Where(item => item.Id == battle.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task BattleRush_AcceptAndParticipantCancelRaceLeavesOneDurableLifecycleOutcome()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"sql-battle-race-challenger-{Guid.NewGuid():N}@local.test", "SQL battle race challenger", now);
        var opponent = UserAccount.Create($"sql-battle-race-opponent-{Guid.NewGuid():N}@local.test", "SQL battle race opponent", now);
        var battle = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 2, 2, now), now);
        var userIds = new[] { challenger.Id, opponent.Id };
        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(challenger, opponent); db.BattleRushes.Add(battle);
                await db.SaveChangesAsync();
            }

            async Task<string> AcceptAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                try { return (await scope.ServiceProvider.GetRequiredService<ITrainingService>().AcceptBattleAsync(battle.Id, opponent.Id, CancellationToken.None)).Status; }
                catch (DomainException exception) { return exception.Code; }
            }
            async Task<string> CancelAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                try { return (await scope.ServiceProvider.GetRequiredService<ITrainingService>().CancelBattleAsync(battle.Id, challenger.Id, CancellationToken.None)).Status; }
                catch (DomainException exception) { return exception.Code; }
            }

            var outcomes = await Task.WhenAll(AcceptAsync(), CancelAsync());
            await using var verification = provider.CreateAsyncScope();
            var durable = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().BattleRushes.SingleAsync(item => item.Id == battle.Id);
            Assert.Contains(durable.Status, new[] { BattleRushStatus.Running, BattleRushStatus.Cancelled });
            if (durable.Status == BattleRushStatus.Running)
            {
                Assert.Contains("Running", outcomes);
                Assert.Contains("battle_rush.cannot_cancel", outcomes);
            }
            else
            {
                Assert.Contains("Cancelled", outcomes);
                Assert.Contains("battle_rush.cannot_start", outcomes);
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.BattleRushAttempts.RemoveRange(await db.BattleRushAttempts.Where(item => item.BattleRushId == battle.Id).ToArrayAsync());
            db.BattleRushPuzzles.RemoveRange(await db.BattleRushPuzzles.Where(item => item.BattleRushId == battle.Id).ToArrayAsync());
            db.BattleRushes.RemoveRange(await db.BattleRushes.Where(item => item.Id == battle.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TournamentGame_ConcurrentResignationsSettleOnceAndReturnTheDurableResult()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<GameService>();
        services.AddSingleton<IGameRealtimePublisher, NoopGameRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"sql-settle-white-{Guid.NewGuid():N}@local.test", "SQL settle white", now);
        var black = UserAccount.Create($"sql-settle-black-{Guid.NewGuid():N}@local.test", "SQL settle black", now);
        var tournament = Chess.Domain.Backoffice.Tournament.Create($"SQL-SETTLE-{Guid.NewGuid():N}", "SQL tournament concurrent settlement", now.AddHours(-1), now.AddDays(1), "Swiss", "Standard", "Standard", 600, 0, 1, 0, 3500, 2, 2, "Public");
        tournament.Start();
        var round = TournamentRound.Create(tournament.Id, 1, now);
        var game = Chess.Domain.Games.Game.Create(white.Id, black.Id, "standard", "10+0", 600_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        var pairing = TournamentPairing.Create(tournament.Id, round.Id, white.Id, black.Id, game.Id, now);
        var userIds = new[] { white.Id, black.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(white, black);
                db.Tournaments.Add(tournament);
                db.TournamentRounds.Add(round);
                db.Games.Add(game);
                db.TournamentParticipants.AddRange(TournamentParticipant.Create(tournament.Id, white.Id), TournamentParticipant.Create(tournament.Id, black.Id));
                db.TournamentPairings.Add(pairing);
                await db.SaveChangesAsync();
            }

            async Task<GameDto> ResignAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<GameService>().ResignAsync(game.Id, white.Id, CancellationToken.None);
            }

            var snapshots = await Task.WhenAll(ResignAsync(), ResignAsync());
            Assert.All(snapshots, snapshot =>
            {
                Assert.Equal("Finished", snapshot.Status);
                Assert.Equal("0-1", snapshot.Result);
            });

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var storedPairing = await verificationDb.TournamentPairings.SingleAsync(item => item.Id == pairing.Id);
            Assert.True(storedPairing.IsCompleted);
            Assert.Equal("0-1", storedPairing.Result);
            Assert.Equal(0m, storedPairing.WhiteScore);
            Assert.Equal(1m, storedPairing.BlackScore);
            var participants = await verificationDb.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToDictionaryAsync(item => item.UserId);
            Assert.Equal(0m, participants[white.Id].Score);
            Assert.Equal(2m, participants[black.Id].Score);
            Assert.Equal(2, await verificationDb.RatingChanges.CountAsync(item => item.GameId == game.Id));
            Assert.Equal("Finished", (await verificationDb.Tournaments.SingleAsync(item => item.Id == tournament.Id)).Status.ToString());
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.RatingChanges.RemoveRange(await db.RatingChanges.Where(item => item.GameId == game.Id).ToArrayAsync());
            db.PlayerRatings.RemoveRange(await db.PlayerRatings.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.TournamentPairings.RemoveRange(await db.TournamentPairings.Where(item => item.Id == pairing.Id).ToArrayAsync());
            db.TournamentRounds.RemoveRange(await db.TournamentRounds.Where(item => item.Id == round.Id).ToArrayAsync());
            db.Games.RemoveRange(await db.Games.Where(item => item.Id == game.Id).ToArrayAsync());
            db.TournamentParticipants.RemoveRange(await db.TournamentParticipants.Where(item => item.TournamentId == tournament.Id).ToArrayAsync());
            db.Tournaments.RemoveRange(await db.Tournaments.Where(item => item.Id == tournament.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task DirectGame_ConcurrentPreMoveCancellationsReturnOneDurableCancelledGameAndReleaseReservations()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<GameService>();
        services.AddSingleton<IGameRealtimePublisher, NoopGameRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"sql-cancel-white-{Guid.NewGuid():N}@local.test", "SQL cancel white", now);
        var black = UserAccount.Create($"sql-cancel-black-{Guid.NewGuid():N}@local.test", "SQL cancel black", now);
        var userIds = new[] { white.Id, black.Id };
        GameDto? game = null;

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(white, black);
                await db.SaveChangesAsync();
                game = await setupScope.ServiceProvider.GetRequiredService<GameService>()
                    .CreateAsync(white.Id, new CreateGameRequest(black.Id, "5+3"), CancellationToken.None);
            }

            async Task<GameDto> CancelAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<GameService>()
                    .CancelBeforeFirstMoveAsync(game!.Id, white.Id, CancellationToken.None);
            }

            var snapshots = await Task.WhenAll(CancelAsync(), CancelAsync());
            Assert.All(snapshots, snapshot =>
            {
                Assert.Equal("Cancelled", snapshot.Status);
                Assert.Null(snapshot.Result);
            });
            Assert.Equal(snapshots[0].Revision, snapshots[1].Revision);

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(GameStatus.Cancelled, (await verificationDb.Games.SingleAsync(item => item.Id == game!.Id)).Status);
            Assert.Empty(await verificationDb.ActiveGameParticipants.Where(item => item.GameId == game!.Id).ToArrayAsync());
            Assert.Empty(await verificationDb.RatingChanges.Where(item => item.GameId == game!.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            if (game is not null)
            {
                db.ActiveGameParticipants.RemoveRange(await db.ActiveGameParticipants.Where(item => item.GameId == game.Id).ToArrayAsync());
                db.RatingChanges.RemoveRange(await db.RatingChanges.Where(item => item.GameId == game.Id).ToArrayAsync());
                db.Games.RemoveRange(await db.Games.Where(item => item.Id == game.Id).ToArrayAsync());
            }
            db.PlayerRatings.RemoveRange(await db.PlayerRatings.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task FinishedGame_ConcurrentRematchesPersistAndReturnOnlyOneGame()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<GameService>();
        services.AddSingleton<IGameRealtimePublisher, NoopGameRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"sql-rematch-white-{Guid.NewGuid():N}@local.test", "SQL rematch white", now);
        var black = UserAccount.Create($"sql-rematch-black-{Guid.NewGuid():N}@local.test", "SQL rematch black", now);
        var original = Chess.Domain.Games.Game.Create(white.Id, black.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        original.Resign(white.Id, now.AddSeconds(1));
        var userIds = new[] { white.Id, black.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(white, black);
                db.Games.Add(original);
                await db.SaveChangesAsync();
            }

            async Task<GameDto> CreateRematchAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<GameService>()
                    .CreateRematchAsync(original.Id, white.Id, CancellationToken.None);
            }

            var rematches = await Task.WhenAll(CreateRematchAsync(), CreateRematchAsync());
            Assert.Equal(rematches[0].Id, rematches[1].Id);
            Assert.Equal(black.Id, rematches[0].WhitePlayerId);
            Assert.Equal(white.Id, rematches[0].BlackPlayerId);

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var storedRematches = await verificationDb.Games.Where(item => item.RematchOfGameId == original.Id).ToArrayAsync();
            Assert.Single(storedRematches);
            Assert.Equal(rematches[0].Id, storedRematches[0].Id);
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Games.RemoveRange(await db.Games.Where(item => item.RematchOfGameId == original.Id).ToArrayAsync());
            db.Games.RemoveRange(await db.Games.Where(item => item.Id == original.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task FinishedGame_ConcurrentRematchRequestsPersistOnlyOnePendingRequest()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<GameChallengeService>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"sql-rematch-request-white-{Guid.NewGuid():N}@local.test", "SQL rematch request white", now);
        var black = UserAccount.Create($"sql-rematch-request-black-{Guid.NewGuid():N}@local.test", "SQL rematch request black", now);
        var original = Chess.Domain.Games.Game.Create(white.Id, black.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        original.Resign(white.Id, now.AddSeconds(1));
        var userIds = new[] { white.Id, black.Id };

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(white, black);
                db.Games.Add(original);
                await db.SaveChangesAsync();
            }

            async Task<GameChallengeDto> RequestAsync(Guid playerId)
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<GameChallengeService>()
                    .CreateRematchAsync(playerId, original.Id, CancellationToken.None);
            }

            var requests = await Task.WhenAll(RequestAsync(white.Id), RequestAsync(black.Id));
            Assert.Equal(requests[0].Id, requests[1].Id);
            Assert.Equal(original.Id, requests[0].RematchOfGameId);
            Assert.Equal("Pending", requests[0].Status);
            Assert.Null(requests[0].GameId);

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var storedRequests = await verificationDb.GameChallenges.Where(item => item.RematchOfGameId == original.Id).ToArrayAsync();
            Assert.Single(storedRequests);
            Assert.Equal(Chess.Domain.Games.GameChallengeStatus.Pending, storedRequests[0].Status);
            Assert.Null(storedRequests[0].GameId);
            var notification = Assert.Single(await verificationDb.UserNotifications.Where(item => item.RecipientUserId == storedRequests[0].OpponentUserId && item.Type == "game.rematch_requested").ToArrayAsync());
            Assert.Single(await verificationDb.NotificationOutboxMessages.Where(item => item.UserNotificationId == notification.Id).ToArrayAsync());
            Assert.Empty(await verificationDb.Games.Where(item => item.RematchOfGameId == original.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var notifications = await db.UserNotifications.Where(item => userIds.Contains(item.RecipientUserId)).ToArrayAsync();
            var notificationIds = notifications.Select(item => item.Id).ToArray();
            db.NotificationOutboxMessages.RemoveRange(await db.NotificationOutboxMessages.Where(item => notificationIds.Contains(item.UserNotificationId)).ToArrayAsync());
            db.UserNotifications.RemoveRange(notifications);
            db.GameChallenges.RemoveRange(await db.GameChallenges.Where(item => item.RematchOfGameId == original.Id).ToArrayAsync());
            db.Games.RemoveRange(await db.Games.Where(item => item.Id == original.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ActiveGame_ConcurrentDuplicateMoveReturnsOnePersistedCommand()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddScoped<GameService>();
        services.AddSingleton<IGameRealtimePublisher, NoopGameRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"sql-move-white-{Guid.NewGuid():N}@local.test", "SQL move white", now);
        var black = UserAccount.Create($"sql-move-black-{Guid.NewGuid():N}@local.test", "SQL move black", now);
        var game = Chess.Domain.Games.Game.Create(white.Id, black.Id, "standard", "5+3", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now);
        var userIds = new[] { white.Id, black.Id };
        var commandId = Guid.NewGuid();

        try
        {
            await using (var setupScope = provider.CreateAsyncScope())
            {
                var db = setupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(white, black);
                db.Games.Add(game);
                await db.SaveChangesAsync();
            }

            async Task<GameDto> MoveAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<GameService>().MoveAsync(
                    game.Id,
                    white.Id,
                    new MakeGameMoveRequest(commandId, 0, "e2", "e4", null),
                    CancellationToken.None);
            }

            var snapshots = await Task.WhenAll(MoveAsync(), MoveAsync());
            Assert.All(snapshots, snapshot => Assert.Equal(1, snapshot.ExpectedPly));
            Assert.Equal(snapshots[0].CurrentFen, snapshots[1].CurrentFen);

            await using var verificationScope = provider.CreateAsyncScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var stored = await verificationDb.Games.Include(item => item.Moves).SingleAsync(item => item.Id == game.Id);
            Assert.Equal(1, stored.ExpectedPly);
            Assert.Single(stored.Moves, move => move.CommandId == commandId);
        }
        finally
        {
            await using var cleanupScope = provider.CreateAsyncScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Games.RemoveRange(await db.Games.Where(item => item.Id == game.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ClassroomJoin_ConcurrentRequestsPersistOneAttendanceAndConsumeOneSession()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"sql-att-owner-{Guid.NewGuid():N}@local.test", "Owner", now); var student = UserAccount.Create($"sql-att-student-{Guid.NewGuid():N}@local.test", "Student", now);
        var academy = Academy.Create($"SQL-ATT-{Guid.NewGuid():N}", "Academia asistencia SQL", null, owner.Id, null, null, null, null, null, now); var course = AcademyCourse.Create(academy.Id, $"SQL-ATT-C-{Guid.NewGuid():N}", "Curso", null, now); var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 10m, 2, 1, null); var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 10m, 2, now); enrollment.Activate(2); var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si"); session.Open(); var userIds = new[] { owner.Id, student.Id };
        try
        {
            await using (var scope = provider.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment); db.ClassroomSessions.Add(session); await db.SaveChangesAsync(); }
            async Task<ClassroomAttendanceDto> JoinAsync() { await using var scope = provider.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<IStudentLearningService>().JoinClassroomAsync(session.Id, student.Id, CancellationToken.None); }
            var joins = await Task.WhenAll(JoinAsync(), JoinAsync()); Assert.Equal(joins[0].Id, joins[1].Id);
            await using var verify = provider.CreateAsyncScope(); var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.Single(await verificationDb.ClassroomAttendances.Where(x => x.ClassroomSessionId == session.Id && x.StudentUserId == student.Id).ToArrayAsync()); Assert.Equal(1, (await verificationDb.Enrollments.SingleAsync(x => x.Id == enrollment.Id)).AvailableSessions);
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.ClassroomAttendances.RemoveRange(await db.ClassroomAttendances.Where(x => x.ClassroomSessionId == session.Id).ToArrayAsync()); db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(x => x.Id == session.Id).ToArrayAsync()); db.Enrollments.RemoveRange(await db.Enrollments.Where(x => x.Id == enrollment.Id).ToArrayAsync()); db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(x => x.Id == offering.Id).ToArrayAsync()); db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(x => x.Id == course.Id).ToArrayAsync()); db.Academies.RemoveRange(await db.Academies.Where(x => x.Id == academy.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(x => userIds.Contains(x.UserId)).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(x => userIds.Contains(x.Id)).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyCountryImport_ConcurrentEquivalentRequestsReturnOneDurableBatch()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var administrator = UserAccount.Create($"sql-import-admin-{Guid.NewGuid():N}@local.test", "Administrador importación SQL", now); administrator.AddRole(SystemRole.Administrator, now);
        var inspection = new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, new string('A', 64), false, []);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-{Guid.NewGuid():N}.xml", inspection, "<Table />", now);
        const string mappingJson = "[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"},{\"SourceId\":\"Nombre\",\"Disposition\":\"Mapped\",\"TargetField\":\"Name\"}]";
        var review = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, inspection.Sha256, "Pais", true, "Contrato SQL aprobado", mappingJson, now);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var request = new ImportLegacyCountriesRequest(review.Id, $"legacy-readonly/Pais-{suffix}.json", [new LegacyCountryImportRowRequest($"I{suffix}", "País SQL importado", null)]);
        try
        {
            await using (var scope = provider.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(review); await db.SaveChangesAsync(); }
            async Task<LegacyCountryImportBatchDto> ImportAsync() { await using var scope = provider.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<ILegacyDataImportService>().ImportCountriesAsync(request, administrator.Id, CancellationToken.None); }
            var batches = await Task.WhenAll(ImportAsync(), ImportAsync()); Assert.Equal(batches[0].Id, batches[1].Id); Assert.Equal(1, batches[0].ImportedRows);
            await using var verification = provider.CreateAsyncScope(); var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.Single(await verificationDb.LegacyCountryImportBatches.Where(item => item.MappingReviewId == review.Id).ToArrayAsync()); Assert.Single(await verificationDb.LegacyCountryImportRows.Where(item => item.BatchId == batches[0].Id).ToArrayAsync()); Assert.Single(await verificationDb.ReferenceCountries.Where(item => item.Code == $"I{suffix}").ToArrayAsync());
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); var batchIds = await db.LegacyCountryImportBatches.Where(item => item.MappingReviewId == review.Id).Select(item => item.Id).ToArrayAsync(); var countryIds = await db.LegacyCountryImportRows.Where(item => batchIds.Contains(item.BatchId) && item.TargetCountryId.HasValue).Select(item => item.TargetCountryId!.Value).ToArrayAsync(); db.LegacyCountryImportRows.RemoveRange(await db.LegacyCountryImportRows.Where(item => batchIds.Contains(item.BatchId)).ToArrayAsync()); db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => batchIds.Contains(item.Id)).ToArrayAsync()); db.ReferenceCountries.RemoveRange(await db.ReferenceCountries.Where(item => countryIds.Contains(item.Id)).ToArrayAsync()); db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == review.Id).ToArrayAsync()); db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == administrator.Id).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyTableMappingReviews_UseDatabaseOrderingWhenTimestampsMatch()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-table-review-{Guid.NewGuid():N}@local.test", "Administrador revisión SQL", now);
        var inspection = new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, new string('E', 64), false, []);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-table-review-{Guid.NewGuid():N}.xml", inspection, "<Table />", now);
        const string mappingJson = "[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]";
        var first = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, inspection.Sha256, "Pais", false, "Primera revisión", mappingJson, now);
        var second = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, inspection.Sha256, "Pais", true, "Segunda revisión", mappingJson, now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(first);
                await db.SaveChangesAsync();
                db.LegacyXmlTableMappingReviews.Add(second);
                await db.SaveChangesAsync();
            }

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var reviews = await verificationDb.LegacyXmlTableMappingReviews.AsNoTracking().Where(item => item.StagingId == staging.Id).OrderBy(item => item.ReviewOrder).ToArrayAsync();
            Assert.Equal(2, reviews.Length);
            Assert.All(reviews, item => Assert.True(item.ReviewOrder > 0));
            Assert.True(reviews[0].ReviewOrder < reviews[1].ReviewOrder);
            Assert.Equal(second.Id, reviews[1].Id);
            Assert.Equal(now, reviews[0].CreatedAtUtc);
            Assert.Equal(now, reviews[1].CreatedAtUtc);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.StagingId == staging.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == administrator.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyXmlAuditActors_RequirePersistedUsers()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var uploader = UserAccount.Create($"sql-xml-uploader-{Guid.NewGuid():N}@local.test", "Cargador XML SQL", now);
        var reviewer = UserAccount.Create($"sql-xml-reviewer-{Guid.NewGuid():N}@local.test", "Revisor XML SQL", now);
        var inspection = new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, new string('K', 64), false, []);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(uploader.Id, $"sql-xml-actors-{Guid.NewGuid():N}.xml", inspection, "<Table />", now);
        var review = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, reviewer.Id, inspection.Sha256, "Pais", true, "Revisión con actor durable", "[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]", now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(uploader, reviewer);
                db.LegacyXmlStagingRecords.Add(staging);
                db.LegacyXmlTableMappingReviews.Add(review);
                await db.SaveChangesAsync();
            }

            await using (var verification = provider.CreateAsyncScope())
            {
                var db = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.Users.Remove(await db.Users.SingleAsync(item => item.Id == uploader.Id));
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();

                db.Users.Remove(await db.Users.SingleAsync(item => item.Id == reviewer.Id));
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == review.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            await db.SaveChangesAsync();
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == uploader.Id || item.Id == reviewer.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyXmlReviewFingerprintForeignKey_RejectsMismatchedStagingHash()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-xml-fingerprint-{Guid.NewGuid():N}@local.test", "Administrador huella XML SQL", now);
        var stagingHash = new string('L', 64);
        var reviewHash = new string('M', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-xml-fingerprint-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, stagingHash, false, []), "<Table />", now);
        var mismatchedReview = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, reviewHash, "Pais", true, "La FK debe rechazar una huella que no corresponde al staging.", """[{"SourceId":"Codigo","Disposition":"Mapped","TargetField":"Code"}]""", now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging);
                await db.SaveChangesAsync();
                db.LegacyXmlTableMappingReviews.Add(mismatchedReview);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.StagingId == staging.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyImportBatchFingerprintForeignKey_RejectsMismatchedReviewedContractHash()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-import-fingerprint-{Guid.NewGuid():N}@local.test", "Administrador huella de lote XML SQL", now);
        var reviewedHash = new string('Q', 64);
        var mismatchedHash = new string('R', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-fingerprint-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, reviewedHash, false, []), "<Table />", now);
        var review = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, reviewedHash, "Pais", true, "La FK debe rechazar una huella de contrato ajena al lote.", """[{"SourceId":"Codigo","Disposition":"Mapped","TargetField":"Code"}]""", now);
        var mismatchedBatch = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(review.Id, mismatchedHash, administrator.Id, "legacy-readonly/Pais-fingerprint.json", new string('S', 64), 1, now);
        mismatchedBatch.Complete(0, 1, 0, now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(review);
                await db.SaveChangesAsync();
                db.LegacyCountryImportBatches.Add(mismatchedBatch);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => item.MappingReviewId == review.Id).ToArrayAsync());
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == review.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyImportBatchContractForeignKey_RejectsWrongReviewedTableType()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-import-table-type-{Guid.NewGuid():N}@local.test", "Administrador tipo de lote XML SQL", now);
        var reviewedHash = new string('T', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-table-type-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "ACACurso", 2, 0, reviewedHash, false, []), "<Table />", now);
        var courseReview = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, reviewedHash, "ACACurso", true, "La FK debe rechazar una revisión de curso para un lote País.", """[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]""", now);
        var countryBatch = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(courseReview.Id, reviewedHash, administrator.Id, "legacy-readonly/Pais-table-type.json", new string('U', 64), 1, now);
        countryBatch.Complete(0, 1, 0, now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(courseReview);
                await db.SaveChangesAsync();
                db.LegacyCountryImportBatches.Add(countryBatch);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => item.MappingReviewId == courseReview.Id).ToArrayAsync());
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == courseReview.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyTableMappingReviewForeignKey_RejectsAMismatchedStagedTableContract()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-staged-table-anchor-{Guid.NewGuid():N}@local.test", "Administrador ancla de contrato XML SQL", now);
        var contractHash = new string('A', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-staged-table-anchor-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, contractHash, false, []), "<Table />", now);
        var mismatchedReview = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, contractHash, "ACACurso", true, "La FK debe rechazar una revisión cuyo TableId no coincide con el contrato staged.", """[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]""", now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(mismatchedReview);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == mismatchedReview.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyImportBatchApprovalForeignKey_RejectsAnUnapprovedMappingReview()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-import-unapproved-{Guid.NewGuid():N}@local.test", "Administrador aprobación de lote XML SQL", now);
        var contractHash = new string('A', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-unapproved-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, contractHash, false, []), "<Table />", now);
        var unapprovedReview = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, contractHash, "Pais", false, "La FK debe rechazar una revisión no aprobada para un lote.", """[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]""", now);
        var batch = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(unapprovedReview.Id, contractHash, administrator.Id, "legacy-readonly/Pais-unapproved.json", new string('B', 64), 1, now);
        batch.Complete(0, 1, 0, now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(unapprovedReview);
                await db.SaveChangesAsync();
                db.Entry(batch).Property(nameof(Chess.Domain.Legacy.LegacyCountryImportBatch.MappingReviewIsApproved)).CurrentValue = false;
                db.LegacyCountryImportBatches.Add(batch);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => item.MappingReviewId == unapprovedReview.Id).ToArrayAsync());
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == unapprovedReview.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyImportBatchReconciliationConstraint_RejectsAnIncompleteCountryBatch()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-import-reconciliation-{Guid.NewGuid():N}@local.test", "Administrador conciliación de lote XML SQL", now);
        var contractHash = new string('V', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-reconciliation-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, contractHash, false, []), "<Table />", now);
        var review = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, contractHash, "Pais", true, "La restricción debe rechazar un lote sin conciliación durable.", """[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]""", now);
        var incompleteBatch = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(review.Id, contractHash, administrator.Id, "legacy-readonly/Pais-reconciliation.json", new string('W', 64), 1, now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(review);
                await db.SaveChangesAsync();
                db.LegacyCountryImportBatches.Add(incompleteBatch);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => item.MappingReviewId == review.Id).ToArrayAsync());
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == review.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyImportBatchChronologyConstraints_RejectInvalidCompletionAndRollbackTimestamps()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-import-lifecycle-{Guid.NewGuid():N}@local.test", "Administrador de ciclo de vida XML", now);
        var contractHash = new string('X', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-lifecycle-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, contractHash, false, []), "<Table />", now);
        var review = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, contractHash, "Pais", true, "La restricción debe exigir actor y fecha de reversa.", """[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]""", now);
        var batch = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(review.Id, contractHash, administrator.Id, "legacy-readonly/Pais-lifecycle.json", new string('Y', 64), 1, now);
        batch.Complete(0, 1, 0, now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(review); db.LegacyCountryImportBatches.Add(batch);
                await db.SaveChangesAsync();

                db.Entry(batch).Property(nameof(Chess.Domain.Legacy.LegacyCountryImportBatch.LifecycleState)).CurrentValue = Chess.Domain.Legacy.LegacyImportBatchLifecycleState.Reverted;
                db.Entry(batch).Property(nameof(Chess.Domain.Legacy.LegacyCountryImportBatch.RevertedByUserId)).CurrentValue = administrator.Id;
                db.Entry(batch).Property(nameof(Chess.Domain.Legacy.LegacyCountryImportBatch.RevertedAtUtc)).CurrentValue = now.AddTicks(-1);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();

                var persisted = await db.LegacyCountryImportBatches.SingleAsync(item => item.Id == batch.Id);
                db.Entry(persisted).Property(nameof(Chess.Domain.Legacy.LegacyCountryImportBatch.CompletedAtUtc)).CurrentValue = now.AddTicks(-1);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => item.MappingReviewId == review.Id).ToArrayAsync());
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == review.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyCountryImportRowConstraints_RejectInconsistentDispositionTargets()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-import-quarantine-{Guid.NewGuid():N}@local.test", "Administrador de cuarentena XML SQL", now);
        var contractHash = new string('Q', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-quarantine-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, contractHash, false, []), "<Table />", now);
        var review = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, contractHash, "Pais", true, "La cuarentena no puede tener destino local.", """[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]""", now);
        var batch = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(review.Id, contractHash, administrator.Id, "legacy-readonly/Pais-quarantine.json", new string('R', 64), 1, now);
        batch.Complete(0, 0, 1, now);
        var row = Chess.Domain.Legacy.LegacyCountryImportRow.Create(batch.Id, "quarantined", new string('S', 64), Chess.Domain.Legacy.LegacyImportRowDisposition.Quarantined, null, "requires manual review", now);
        var country = ReferenceCountry.Create($"Q-{Guid.NewGuid():N}"[..30], "País temporal de cuarentena");

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.ReferenceCountries.Add(country); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(review); db.LegacyCountryImportBatches.Add(batch); db.LegacyCountryImportRows.Add(row);
                await db.SaveChangesAsync();

                db.Entry(row).Property(nameof(Chess.Domain.Legacy.LegacyCountryImportRow.TargetCountryId)).CurrentValue = country.Id;
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();

                var persisted = await db.LegacyCountryImportRows.SingleAsync(item => item.Id == row.Id);
                db.Entry(persisted).Property(nameof(Chess.Domain.Legacy.LegacyCountryImportRow.Disposition)).CurrentValue = Chess.Domain.Legacy.LegacyImportRowDisposition.Imported;
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();

                persisted = await db.LegacyCountryImportRows.SingleAsync(item => item.Id == row.Id);
                db.Entry(persisted).Property(nameof(Chess.Domain.Legacy.LegacyCountryImportRow.Disposition)).CurrentValue = (Chess.Domain.Legacy.LegacyImportRowDisposition)99;
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyCountryImportRows.RemoveRange(await db.LegacyCountryImportRows.Where(item => item.BatchId == batch.Id).ToArrayAsync());
            db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => item.Id == batch.Id).ToArrayAsync());
            db.ReferenceCountries.RemoveRange(await db.ReferenceCountries.Where(item => item.Id == country.Id).ToArrayAsync());
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == review.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyWorkflowReviewForeignKey_RejectsANonWorkflowStagedContract()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-workflow-kind-{Guid.NewGuid():N}@local.test", "Administrador de contrato XML SQL", now);
        var contractHash = new string('W', 64);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-workflow-kind-{Guid.NewGuid():N}.xml", new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 1, 0, contractHash, false, []), "<Table />", now);
        var contract = new Chess.Domain.Legacy.LegacyWorkflowContract("WF-001", "Workflow de prueba", [], [], [], true, null);
        var review = Chess.Domain.Legacy.LegacyWorkflowDispositionReview.Create(staging.Id, administrator.Id, contractHash, contract, "Arquitectura", "La FK debe rechazar un staging que no sea Workflow.", now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging);
                await db.SaveChangesAsync();

                db.LegacyWorkflowDispositionReviews.Add(review);
                await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                db.ChangeTracker.Clear();
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyWorkflowDispositionReviews.RemoveRange(await db.LegacyWorkflowDispositionReviews.Where(item => item.StagingId == staging.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyCountryImportBatches_UseDatabaseOrderingWhenTimestampsMatch()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-import-order-{Guid.NewGuid():N}@local.test", "Administrador orden de lotes SQL", now);
        var inspection = new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, new string('F', 64), false, []);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-order-{Guid.NewGuid():N}.xml", inspection, "<Table />", now);
        const string mappingJson = "[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]";
        var review = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, inspection.Sha256, "Pais", true, "Revisión para orden SQL", mappingJson, now);
        var first = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(review.Id, inspection.Sha256, administrator.Id, "legacy-readonly/Pais-order-first.json", new string('1', 64), 1, now);
        var second = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(review.Id, inspection.Sha256, administrator.Id, "legacy-readonly/Pais-order-second.json", new string('2', 64), 1, now);
        first.Complete(0, 1, 0, now); second.Complete(0, 1, 0, now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(review); db.LegacyCountryImportBatches.Add(first);
                await db.SaveChangesAsync();
                db.LegacyCountryImportBatches.Add(second);
                await db.SaveChangesAsync();
            }

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var batches = await verificationDb.LegacyCountryImportBatches.AsNoTracking().Where(item => item.MappingReviewId == review.Id).OrderBy(item => item.BatchOrder).ToArrayAsync();
            Assert.Equal(2, batches.Length);
            Assert.All(batches, item => Assert.True(item.BatchOrder > 0));
            Assert.True(batches[0].BatchOrder < batches[1].BatchOrder);
            Assert.Equal(first.Id, batches[0].Id);
            Assert.Equal(second.Id, batches[1].Id);
            Assert.Equal(now, batches[0].CreatedAtUtc);
            Assert.Equal(now, batches[1].CreatedAtUtc);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => item.MappingReviewId == review.Id).ToArrayAsync());
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == review.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task LegacyCountryImportRows_UseDatabaseOrderingWhenTimestampsMatch()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"sql-import-row-order-{Guid.NewGuid():N}@local.test", "Administrador orden de filas SQL", now);
        var inspection = new Chess.Domain.Legacy.LegacyXmlInspectionResult("Table", "Pais", 2, 0, new string('G', 64), false, []);
        var staging = Chess.Domain.Legacy.LegacyXmlStagingRecord.Create(administrator.Id, $"sql-import-row-order-{Guid.NewGuid():N}.xml", inspection, "<Table />", now);
        const string mappingJson = "[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"}]";
        var review = Chess.Domain.Legacy.LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, inspection.Sha256, "Pais", true, "Revisión para orden de filas SQL", mappingJson, now);
        var batch = Chess.Domain.Legacy.LegacyCountryImportBatch.Create(review.Id, inspection.Sha256, administrator.Id, "legacy-readonly/Pais-row-order.json", new string('H', 64), 2, now);
        batch.Complete(0, 2, 0, now);
        var first = Chess.Domain.Legacy.LegacyCountryImportRow.Create(batch.Id, "first", new string('I', 64), Chess.Domain.Legacy.LegacyImportRowDisposition.Skipped, null, "primera", now);
        var second = Chess.Domain.Legacy.LegacyCountryImportRow.Create(batch.Id, "second", new string('J', 64), Chess.Domain.Legacy.LegacyImportRowDisposition.Skipped, null, "segunda", now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(administrator); db.LegacyXmlStagingRecords.Add(staging); db.LegacyXmlTableMappingReviews.Add(review); db.LegacyCountryImportBatches.Add(batch); db.LegacyCountryImportRows.AddRange(first, second);
                await db.SaveChangesAsync();
            }

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var rows = await verificationDb.LegacyCountryImportRows.AsNoTracking().Where(item => item.BatchId == batch.Id).OrderBy(item => item.RowOrder).ToArrayAsync();
            Assert.Equal(2, rows.Length);
            Assert.All(rows, item => Assert.True(item.RowOrder > 0));
            Assert.True(rows[0].RowOrder < rows[1].RowOrder);
            Assert.Equal(now, rows[0].CreatedAtUtc);
            Assert.Equal(now, rows[1].CreatedAtUtc);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LegacyCountryImportRows.RemoveRange(await db.LegacyCountryImportRows.Where(item => item.BatchId == batch.Id).ToArrayAsync());
            db.LegacyCountryImportBatches.RemoveRange(await db.LegacyCountryImportBatches.Where(item => item.Id == batch.Id).ToArrayAsync());
            db.LegacyXmlTableMappingReviews.RemoveRange(await db.LegacyXmlTableMappingReviews.Where(item => item.Id == review.Id).ToArrayAsync());
            db.LegacyXmlStagingRecords.RemoveRange(await db.LegacyXmlStagingRecords.Where(item => item.Id == staging.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == administrator.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task AcademyAdministrationAttendance_ConcurrentRequestsReturnTheOneDurableAttendance()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"sql-admin-att-owner-{Guid.NewGuid():N}@local.test", "Owner", now); var student = UserAccount.Create($"sql-admin-att-student-{Guid.NewGuid():N}@local.test", "Student", now);
        var academy = Academy.Create($"SQL-ADMIN-ATT-{Guid.NewGuid():N}", "Academia asistencia administrativa SQL", null, owner.Id, null, null, null, null, null, now); var course = AcademyCourse.Create(academy.Id, $"SQL-ADMIN-ATT-C-{Guid.NewGuid():N}", "Curso", null, now); var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 10m, 2, 1, null); var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 10m, 2, now); enrollment.Activate(2); var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si"); session.Open(); var userIds = new[] { owner.Id, student.Id };
        try
        {
            await using (var scope = provider.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment); db.ClassroomSessions.Add(session); await db.SaveChangesAsync(); }
            async Task<ClassroomAttendanceDto> RegisterAsync() { await using var scope = provider.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<IAcademyAdministrationService>().RegisterClassroomAttendanceAsync(academy.Id, offering.Id, session.Id, student.Id, owner.Id, CancellationToken.None); }
            var registrations = await Task.WhenAll(RegisterAsync(), RegisterAsync()); Assert.Equal(registrations[0].Id, registrations[1].Id);
            await using var verify = provider.CreateAsyncScope(); var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.Single(await verificationDb.ClassroomAttendances.Where(x => x.ClassroomSessionId == session.Id && x.StudentUserId == student.Id).ToArrayAsync()); Assert.Equal(1, (await verificationDb.Enrollments.SingleAsync(x => x.Id == enrollment.Id)).AvailableSessions);
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.ClassroomAttendances.RemoveRange(await db.ClassroomAttendances.Where(x => x.ClassroomSessionId == session.Id).ToArrayAsync()); db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(x => x.Id == session.Id).ToArrayAsync()); db.Enrollments.RemoveRange(await db.Enrollments.Where(x => x.Id == enrollment.Id).ToArrayAsync()); db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(x => x.Id == offering.Id).ToArrayAsync()); db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(x => x.Id == course.Id).ToArrayAsync()); db.Academies.RemoveRange(await db.Academies.Where(x => x.Id == academy.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(x => userIds.Contains(x.UserId)).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(x => userIds.Contains(x.Id)).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TeacherAttendance_ConcurrentRequestsPersistOneAttendanceAndConsumeOneSession()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"sql-teacher-att-owner-{Guid.NewGuid():N}@local.test", "Owner", now); owner.AddRole(SystemRole.Teacher, now); var student = UserAccount.Create($"sql-teacher-att-student-{Guid.NewGuid():N}@local.test", "Student", now);
        var academy = Academy.Create($"SQL-TEACHER-ATT-{Guid.NewGuid():N}", "Academia asistencia docente SQL", null, owner.Id, null, null, null, null, null, now); var course = AcademyCourse.Create(academy.Id, $"SQL-TEACHER-ATT-C-{Guid.NewGuid():N}", "Curso", null, now); var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 10m, 2, 1, null); var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 10m, 2, now); enrollment.Activate(2); var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si"); session.Open(); var userIds = new[] { owner.Id, student.Id };
        try
        {
            await using (var scope = provider.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment); db.ClassroomSessions.Add(session); await db.SaveChangesAsync(); }
            await using (var statusScope = provider.CreateAsyncScope())
            {
                var status = await statusScope.ServiceProvider.GetRequiredService<ITeachingService>().ChangeSessionStatusAsync(session.Id, true, owner.Id, CancellationToken.None);
                Assert.Equal(session.Id, status.Id);
                Assert.Equal("Open", status.Status);
            }
            async Task<ClassroomAttendanceDto> RegisterAsync() { await using var scope = provider.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<ITeachingService>().RegisterAttendanceAsync(session.Id, student.Id, owner.Id, CancellationToken.None); }
            var registrations = await Task.WhenAll(RegisterAsync(), RegisterAsync()); Assert.Equal(registrations[0].Id, registrations[1].Id);
            await using var verify = provider.CreateAsyncScope(); var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.Single(await verificationDb.ClassroomAttendances.Where(x => x.ClassroomSessionId == session.Id && x.StudentUserId == student.Id).ToArrayAsync()); Assert.Equal(1, (await verificationDb.Enrollments.SingleAsync(x => x.Id == enrollment.Id)).AvailableSessions);
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.ClassroomAttendances.RemoveRange(await db.ClassroomAttendances.Where(x => x.ClassroomSessionId == session.Id).ToArrayAsync()); db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(x => x.Id == session.Id).ToArrayAsync()); db.Enrollments.RemoveRange(await db.Enrollments.Where(x => x.Id == enrollment.Id).ToArrayAsync()); db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(x => x.Id == offering.Id).ToArrayAsync()); db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(x => x.Id == course.Id).ToArrayAsync()); db.Academies.RemoveRange(await db.Academies.Where(x => x.Id == academy.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(x => userIds.Contains(x.UserId)).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(x => userIds.Contains(x.Id)).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TeacherClassroomChat_PersistsAndReadsTheAuthorizedMessage()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"sql-teacher-chat-{Guid.NewGuid():N}@local.test", "Docente chat SQL", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var academy = Academy.Create($"SQL-TEACHER-CHAT-{Guid.NewGuid():N}", "Academia chat docente SQL", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SQL-TEACHER-CHAT-C-{Guid.NewGuid():N}", "Curso", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si");
        session.Open();

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(teacher); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session);
                await db.SaveChangesAsync();
            }

            ClassroomMessageDto sent;
            await using (var sendScope = provider.CreateAsyncScope())
            {
                var teaching = sendScope.ServiceProvider.GetRequiredService<ITeachingService>();
                sent = await teaching.SendMessageAsync(session.Id, new SendClassroomMessageRequest("  Mensaje durable desde SQL Server.  "), teacher.Id, CancellationToken.None);
                var listed = await teaching.ListMessagesAsync(session.Id, teacher.Id, CancellationToken.None);
                var persisted = Assert.Single(listed);
                Assert.Equal(sent.Id, persisted.Id);
                Assert.Equal("Mensaje durable desde SQL Server.", persisted.Body);
                Assert.Equal(teacher.Id, persisted.SenderUserId);
            }

            await using (var verify = provider.CreateAsyncScope())
            {
                var db = verify.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.Equal(sent.Id, (await db.ClassroomMessages.SingleAsync(item => item.ClassroomSessionId == session.Id)).Id);
            }
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.ClassroomMessages.RemoveRange(await db.ClassroomMessages.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(item => item.Id == session.Id).ToArrayAsync());
            db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(item => item.Id == offering.Id).ToArrayAsync());
            db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(item => item.Id == course.Id).ToArrayAsync());
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == teacher.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == teacher.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task TeacherClassroomChat_ConcurrentMessagesPersistBothDurably()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"sql-teacher-chat-race-{Guid.NewGuid():N}@local.test", "Docente chat concurrente SQL", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var academy = Academy.Create($"SQL-TEACHER-CHAT-RACE-{Guid.NewGuid():N}", "Academia chat concurrente SQL", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SQL-TEACHER-CHAT-RACE-C-{Guid.NewGuid():N}", "Curso", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si");
        session.Open();

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(teacher); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session);
                await db.SaveChangesAsync();
            }

            async Task<ClassroomMessageDto> SendAsync(string body)
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITeachingService>().SendMessageAsync(session.Id, new SendClassroomMessageRequest(body), teacher.Id, CancellationToken.None);
            }

            var sent = await Task.WhenAll(SendAsync("Mensaje concurrente A."), SendAsync("Mensaje concurrente B."));
            Assert.NotEqual(sent[0].Id, sent[1].Id);

            var commandId = Guid.NewGuid();
            async Task<ClassroomMessageDto> ReplayAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ITeachingService>().SendMessageAsync(session.Id, new SendClassroomMessageRequest("Mensaje idempotente.", commandId), teacher.Id, CancellationToken.None);
            }

            var replayed = await Task.WhenAll(ReplayAsync(), ReplayAsync());
            Assert.Equal(replayed[0].Id, replayed[1].Id);

            await using var verify = provider.CreateAsyncScope();
            var messages = await verify.ServiceProvider.GetRequiredService<ChessDbContext>().ClassroomMessages.AsNoTracking().Where(item => item.ClassroomSessionId == session.Id).OrderBy(item => item.Body).ToArrayAsync();
            Assert.Equal(3, messages.Length);
            Assert.Equal(["Mensaje concurrente A.", "Mensaje concurrente B.", "Mensaje idempotente."], messages.Select(item => item.Body).ToArray());
            Assert.Equal(commandId, messages.Single(item => item.Id == replayed[0].Id).CommandId);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.ClassroomMessages.RemoveRange(await db.ClassroomMessages.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(item => item.Id == session.Id).ToArrayAsync());
            db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(item => item.Id == offering.Id).ToArrayAsync());
            db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(item => item.Id == course.Id).ToArrayAsync());
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == teacher.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == teacher.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ClassroomRecording_ConcurrentStartsReturnOneDurableRecording()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"sql-recording-start-{Guid.NewGuid():N}@local.test", "Docente inicio grabación SQL", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var academy = Academy.Create($"SQL-RECORDING-START-{Guid.NewGuid():N}", "Academia inicio grabación SQL", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SQL-RECORDING-START-C-{Guid.NewGuid():N}", "Curso", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si");
        session.Open();

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(teacher); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session);
                await db.SaveChangesAsync();
            }

            async Task<ClassroomRecordingDto> StartAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<IClassroomRecordingService>().StartAsync(session.Id, teacher.Id, CancellationToken.None);
            }

            var recordings = await Task.WhenAll(StartAsync(), StartAsync());
            Assert.Equal(recordings[0].Id, recordings[1].Id);

            await using var verify = provider.CreateAsyncScope();
            var durable = await verify.ServiceProvider.GetRequiredService<ChessDbContext>().ClassroomRecordings.AsNoTracking().Where(item => item.ClassroomSessionId == session.Id && item.Status == ClassroomRecordingStatus.Recording).ToArrayAsync();
            Assert.Single(durable);
            Assert.Equal(teacher.Id, durable[0].RecorderUserId);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            var recordingIds = await db.ClassroomRecordings.Where(item => item.ClassroomSessionId == session.Id).Select(item => item.Id).ToArrayAsync();
            db.ClassroomRecordingChunks.RemoveRange(await db.ClassroomRecordingChunks.Where(item => recordingIds.Contains(item.ClassroomRecordingId)).ToArrayAsync());
            db.ClassroomRecordings.RemoveRange(await db.ClassroomRecordings.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(item => item.Id == session.Id).ToArrayAsync());
            db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(item => item.Id == offering.Id).ToArrayAsync());
            db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(item => item.Id == course.Id).ToArrayAsync());
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == teacher.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == teacher.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ClassroomRecording_ConcurrentSameFragmentPersistsOneChunkAndReturnsTheDurableRecording()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"sql-recording-teacher-{Guid.NewGuid():N}@local.test", "Docente de grabación SQL", now);
        var academy = Academy.Create($"SQL-RECORDING-{Guid.NewGuid():N}", "Academia de grabación SQL", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SQL-RECORDING-C-{Guid.NewGuid():N}", "Curso de grabación", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta de grabación", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si");
        session.Open();
        var recordingId = Guid.Empty;

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(teacher);
                db.Academies.Add(academy);
                db.AcademyCourses.Add(course);
                db.CourseOfferings.Add(offering);
                db.ClassroomSessions.Add(session);
                await db.SaveChangesAsync();
            }

            ClassroomRecordingDto recording;
            await using (var startScope = provider.CreateAsyncScope())
            {
                recording = await startScope.ServiceProvider.GetRequiredService<IClassroomRecordingService>()
                    .StartAsync(session.Id, teacher.Id, CancellationToken.None);
                recordingId = recording.Id;
            }

            var fragment = Encoding.UTF8.GetBytes("webm-fragment-concurrent-replay");
            async Task<ClassroomRecordingDto> AppendAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                await using var stream = new MemoryStream(fragment, writable: false);
                return await scope.ServiceProvider.GetRequiredService<IClassroomRecordingService>()
                    .AppendChunkAsync(session.Id, recording.Id, 0, stream, "video/webm", teacher.Id, CancellationToken.None);
            }

            var results = await Task.WhenAll(AppendAsync(), AppendAsync());
            Assert.All(results, item =>
            {
                Assert.Equal(recording.Id, item.Id);
                Assert.Equal(1, item.FragmentCount);
                Assert.Equal(fragment.LongLength, item.TotalBytes);
            });

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var storedRecording = await verificationDb.ClassroomRecordings.SingleAsync(item => item.Id == recording.Id);
            var storedChunk = Assert.Single(await verificationDb.ClassroomRecordingChunks.Where(item => item.ClassroomRecordingId == recording.Id).ToArrayAsync());
            Assert.Equal(0, storedChunk.Sequence);
            Assert.Equal(fragment, storedChunk.Payload);
            Assert.Equal(1, storedRecording.NextSequence);
            Assert.Equal(fragment.LongLength, storedRecording.TotalBytes);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.ClassroomRecordingChunks.RemoveRange(await db.ClassroomRecordingChunks.Where(item => item.ClassroomRecordingId == recordingId).ToArrayAsync());
            db.ClassroomRecordings.RemoveRange(await db.ClassroomRecordings.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
            db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(item => item.Id == session.Id).ToArrayAsync());
            db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(item => item.Id == offering.Id).ToArrayAsync());
            db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(item => item.Id == course.Id).ToArrayAsync());
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == teacher.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == teacher.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ClassroomRecordingRetention_ConcurrentPurgesCreateOneAuditAndRemoveTheExpiredMediaOnce()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"sql-retention-teacher-{Guid.NewGuid():N}@local.test", "Docente retención SQL", now);
        var academy = Academy.Create($"SQL-RETENTION-{Guid.NewGuid():N}", "Academia retención SQL", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SQL-RETENTION-C-{Guid.NewGuid():N}", "Curso retención SQL", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta retención SQL", null, now.AddDays(-40), now.AddDays(-31), 0m, 1, 1, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddDays(-40), now.AddDays(-31), "meet.jit.si");
        var recording = ClassroomRecording.Start(session.Id, teacher.Id, now.AddDays(-35), now.AddMinutes(-1));
        var fragment = Encoding.UTF8.GetBytes("expired-recording-fragment");
        recording.Append(0, fragment.LongLength);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(teacher);
                db.Academies.Add(academy);
                db.AcademyCourses.Add(course);
                db.CourseOfferings.Add(offering);
                db.ClassroomSessions.Add(session);
                db.ClassroomRecordings.Add(recording);
                db.ClassroomRecordingChunks.Add(ClassroomRecordingChunk.Create(recording.Id, 0, fragment, Convert.ToHexString(SHA256.HashData(fragment)), now.AddDays(-35)));
                await db.SaveChangesAsync();
            }

            async Task<int> PurgeAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<IClassroomRecordingRetentionService>().PurgeExpiredAsync(CancellationToken.None);
            }

            var purges = await Task.WhenAll(PurgeAsync(), PurgeAsync());
            Assert.Equal(1, purges.Sum());

            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var audit = Assert.Single(await verificationDb.ClassroomRecordingRetentionAudits.Where(item => item.ClassroomRecordingId == recording.Id).ToArrayAsync());
            Assert.Equal(recording.Id, audit.ClassroomRecordingId);
            Assert.Empty(await verificationDb.ClassroomRecordings.Where(item => item.Id == recording.Id).ToArrayAsync());
            Assert.Empty(await verificationDb.ClassroomRecordingChunks.Where(item => item.ClassroomRecordingId == recording.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.ClassroomRecordingRetentionAudits.RemoveRange(await db.ClassroomRecordingRetentionAudits.Where(item => item.ClassroomRecordingId == recording.Id).ToArrayAsync());
            db.ClassroomRecordingChunks.RemoveRange(await db.ClassroomRecordingChunks.Where(item => item.ClassroomRecordingId == recording.Id).ToArrayAsync());
            db.ClassroomRecordings.RemoveRange(await db.ClassroomRecordings.Where(item => item.Id == recording.Id).ToArrayAsync());
            db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(item => item.Id == session.Id).ToArrayAsync());
            db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(item => item.Id == offering.Id).ToArrayAsync());
            db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(item => item.Id == course.Id).ToArrayAsync());
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == teacher.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == teacher.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task AcademyAssignments_ConcurrentSamePuzzleReturnsOneDurableAssignmentAndOneStudentNotification()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"sql-assignment-owner-{Guid.NewGuid():N}@local.test", "Owner", now); var student = UserAccount.Create($"sql-assignment-student-{Guid.NewGuid():N}@local.test", "Student", now);
        var academy = Academy.Create($"SQL-ASSIGN-{Guid.NewGuid():N}", "Academia tarea SQL", null, owner.Id, null, null, null, null, null, now); var course = AcademyCourse.Create(academy.Id, $"SQL-ASSIGN-C-{Guid.NewGuid():N}", "Curso", null, now); var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null); var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si"); var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, 2, now); var topic = PuzzleTopic.Create($"SQL-ASSIGN-T-{Guid.NewGuid():N}", "Tema", null, 0, PublicationStatus.Active, now); var puzzle = Puzzle.Create(topic.Id, $"SQL-ASSIGN-P-{Guid.NewGuid():N}", "Ejercicio", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, PublicationStatus.Active, now); var userIds = new[] { owner.Id, student.Id };
        try
        {
            await using (var scope = provider.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session); db.Enrollments.Add(enrollment); db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle); await db.SaveChangesAsync(); }
            async Task<ClassroomAssignmentDto> CreateAsync() { await using var scope = provider.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<IAcademyAdministrationService>().CreateClassroomAssignmentAsync(academy.Id, offering.Id, session.Id, new CreateClassroomAssignmentRequest(puzzle.Id, null, 2), owner.Id, CancellationToken.None); }
            var assignments = await Task.WhenAll(CreateAsync(), CreateAsync()); Assert.Equal(assignments[0].Id, assignments[1].Id);
            await using var verify = provider.CreateAsyncScope(); var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.Single(await verificationDb.ClassroomAssignments.Where(x => x.ClassroomSessionId == session.Id && x.PuzzleId == puzzle.Id).ToArrayAsync()); Assert.Single(await verificationDb.UserNotifications.Where(x => x.RecipientUserId == student.Id && x.Type == "classroom.assignment").ToArrayAsync()); Assert.Single(await verificationDb.NotificationOutboxMessages.Where(x => x.RecipientUserId == student.Id).ToArrayAsync());
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.NotificationOutboxMessages.RemoveRange(await db.NotificationOutboxMessages.Where(x => x.RecipientUserId == student.Id).ToArrayAsync()); db.UserNotifications.RemoveRange(await db.UserNotifications.Where(x => x.RecipientUserId == student.Id).ToArrayAsync()); db.ClassroomAssignmentRubricCriteria.RemoveRange(await db.ClassroomAssignmentRubricCriteria.Where(x => x.ClassroomAssignmentId != Guid.Empty && db.ClassroomAssignments.Any(a => a.Id == x.ClassroomAssignmentId && a.ClassroomSessionId == session.Id)).ToArrayAsync()); db.ClassroomAssignments.RemoveRange(await db.ClassroomAssignments.Where(x => x.ClassroomSessionId == session.Id).ToArrayAsync()); db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(x => x.Id == session.Id).ToArrayAsync()); db.Enrollments.RemoveRange(await db.Enrollments.Where(x => x.Id == enrollment.Id).ToArrayAsync()); db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(x => x.Id == offering.Id).ToArrayAsync()); db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(x => x.Id == course.Id).ToArrayAsync()); db.Academies.RemoveRange(await db.Academies.Where(x => x.Id == academy.Id).ToArrayAsync()); db.Puzzles.RemoveRange(await db.Puzzles.Where(x => x.Id == puzzle.Id).ToArrayAsync()); db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(x => x.Id == topic.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(x => userIds.Contains(x.UserId)).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(x => userIds.Contains(x.Id)).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ClassroomAssignmentReview_ConcurrentWritesPersistOneReviewNotificationAndRejectTheStaleWrite()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"sql-review-owner-{Guid.NewGuid():N}@local.test", "Owner", now); var student = UserAccount.Create($"sql-review-student-{Guid.NewGuid():N}@local.test", "Student", now);
        var academy = Academy.Create($"SQL-REVIEW-{Guid.NewGuid():N}", "Academia revisión SQL", null, owner.Id, null, null, null, null, null, now); var course = AcademyCourse.Create(academy.Id, $"SQL-REVIEW-C-{Guid.NewGuid():N}", "Curso", null, now); var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null); var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si"); var topic = PuzzleTopic.Create($"SQL-REVIEW-T-{Guid.NewGuid():N}", "Tema", null, 0, PublicationStatus.Active, now); var puzzle = Puzzle.Create(topic.Id, $"SQL-REVIEW-P-{Guid.NewGuid():N}", "Ejercicio", null, 0, null, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, PublicationStatus.Active, now); var assignment = ClassroomAssignment.Create(session.Id, puzzle.Id, null, 1); var attempt = ClassroomAssignmentAttempt.Create(assignment.Id, student.Id, 1, "e2e4", true, now); var userIds = new[] { owner.Id, student.Id };
        try
        {
            await using (var scope = provider.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session); db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle); db.ClassroomAssignments.Add(assignment); db.ClassroomAssignmentAttempts.Add(attempt); await db.SaveChangesAsync(); }
            var loaded = 0; var bothLoaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<bool> SaveReviewAsync(string review)
            {
                await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); var tracked = await db.ClassroomAssignmentAttempts.SingleAsync(x => x.Id == attempt.Id); tracked.UpdateTeacherFeedback(review, owner.Id, now.AddSeconds(1)); var notification = UserNotification.Create(student.Id, "classroom.review", "Tu ejercicio fue revisado", review, "/academias", now.AddSeconds(1)); db.UserNotifications.Add(notification); db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, now.AddSeconds(1)));
                if (Interlocked.Increment(ref loaded) == 2) bothLoaded.SetResult(); await bothLoaded.Task;
                try { await db.SaveChangesAsync(); return true; } catch (DbUpdateConcurrencyException) { return false; }
            }
            var outcomes = await Task.WhenAll(SaveReviewAsync("Revisión A"), SaveReviewAsync("Revisión B")); Assert.Single(outcomes, success => success); Assert.Single(outcomes, success => !success);
            await using var verify = provider.CreateAsyncScope(); var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>(); var durableAttempt = await verificationDb.ClassroomAssignmentAttempts.SingleAsync(x => x.Id == attempt.Id); Assert.True(durableAttempt.TeacherFeedback is "Revisión A" or "Revisión B"); Assert.Single(await verificationDb.UserNotifications.Where(x => x.RecipientUserId == student.Id && x.Type == "classroom.review").ToArrayAsync()); Assert.Single(await verificationDb.NotificationOutboxMessages.Where(x => x.RecipientUserId == student.Id).ToArrayAsync());
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.NotificationOutboxMessages.RemoveRange(await db.NotificationOutboxMessages.Where(x => x.RecipientUserId == student.Id).ToArrayAsync()); db.UserNotifications.RemoveRange(await db.UserNotifications.Where(x => x.RecipientUserId == student.Id).ToArrayAsync()); db.ClassroomAssignmentAttempts.RemoveRange(await db.ClassroomAssignmentAttempts.Where(x => x.ClassroomAssignmentId == assignment.Id).ToArrayAsync()); db.ClassroomAssignments.RemoveRange(await db.ClassroomAssignments.Where(x => x.Id == assignment.Id).ToArrayAsync()); db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(x => x.Id == session.Id).ToArrayAsync()); db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(x => x.Id == offering.Id).ToArrayAsync()); db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(x => x.Id == course.Id).ToArrayAsync()); db.Academies.RemoveRange(await db.Academies.Where(x => x.Id == academy.Id).ToArrayAsync()); db.Puzzles.RemoveRange(await db.Puzzles.Where(x => x.Id == puzzle.Id).ToArrayAsync()); db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(x => x.Id == topic.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(x => userIds.Contains(x.UserId)).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(x => userIds.Contains(x.Id)).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ClassroomBoard_ConcurrentMovesWithSameRevisionPersistExactlyOneMove()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"sql-board-owner-{Guid.NewGuid():N}@local.test", "Owner", now);
        var academy = Academy.Create($"SQL-BOARD-{Guid.NewGuid():N}", "Academia tablero SQL", null, owner.Id, null, null, null, null, null, now); var course = AcademyCourse.Create(academy.Id, $"SQL-BOARD-C-{Guid.NewGuid():N}", "Curso", null, now); var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null); var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si"); session.Open();
        try
        {
            await using (var scope = provider.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.Add(owner); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session); await db.SaveChangesAsync(); }
            async Task<BoardMoveOutcome> MoveAsync(string from, string to)
            {
                await using var scope = provider.CreateAsyncScope();
                try { return BoardMoveOutcome.Accepted(await scope.ServiceProvider.GetRequiredService<ITeachingService>().MakeClassroomBoardMoveAsync(session.Id, new MakeClassroomBoardMoveRequest(from, to, null, 0), owner.Id, CancellationToken.None)); }
                catch (DomainException exception) { return BoardMoveOutcome.Rejected(exception.Code); }
            }
            var outcomes = await Task.WhenAll(MoveAsync("e2", "e4"), MoveAsync("d2", "d4"));
            var accepted = Assert.Single(outcomes, item => item.IsAccepted);
            var rejected = Assert.Single(outcomes, item => !item.IsAccepted);
            Assert.Equal("classroom.board_conflict", rejected.ErrorCode);
            await using var verify = provider.CreateAsyncScope(); var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>(); var stored = await verificationDb.ClassroomSessions.SingleAsync(x => x.Id == session.Id); Assert.Equal(1, stored.BoardRevision); Assert.Equal(accepted.Board!.Fen, stored.CurrentFen);
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(x => x.Id == session.Id).ToArrayAsync()); db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(x => x.Id == offering.Id).ToArrayAsync()); db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(x => x.Id == course.Id).ToArrayAsync()); db.Academies.RemoveRange(await db.Academies.Where(x => x.Id == academy.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(x => x.UserId == owner.Id).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(x => x.Id == owner.Id).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ClassroomBoardAnnotations_ConcurrentWritesWithSameRevisionPersistExactlyOneSnapshot()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>();
        await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"sql-board-annotations-owner-{Guid.NewGuid():N}@local.test", "Owner", now);
        var academy = Academy.Create($"SQL-BOARD-ANNOTATIONS-{Guid.NewGuid():N}", "Academia anotaciones SQL", null, owner.Id, null, null, null, null, null, now); var course = AcademyCourse.Create(academy.Id, $"SQL-BOARD-ANNOTATIONS-C-{Guid.NewGuid():N}", "Curso", null, now); var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta", null, now.AddDays(-1), now.AddDays(1), 0m, 2, 1, null); var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si"); session.Open();
        try
        {
            await using (var scope = provider.CreateAsyncScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); Assert.True(await db.Database.CanConnectAsync()); db.Users.Add(owner); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session); await db.SaveChangesAsync(); }
            async Task<AnnotationOutcome> CreateAsync(string kind, string from, string? to, string color)
            {
                await using var scope = provider.CreateAsyncScope();
                try { return AnnotationOutcome.Accepted(await scope.ServiceProvider.GetRequiredService<ITeachingService>().CreateClassroomBoardAnnotationAsync(session.Id, new CreateClassroomBoardAnnotationRequest(kind, from, to, color, 0), owner.Id, CancellationToken.None)); }
                catch (DomainException exception) { return AnnotationOutcome.Rejected(exception.Code); }
            }
            var outcomes = await Task.WhenAll(CreateAsync("Arrow", "e2", "e4", "green"), CreateAsync("Square", "d5", null, "yellow"));
            var accepted = Assert.Single(outcomes, item => item.IsAccepted);
            var rejected = Assert.Single(outcomes, item => !item.IsAccepted);
            Assert.Equal("classroom.annotation_conflict", rejected.ErrorCode);
            await using var verify = provider.CreateAsyncScope(); var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>(); var stored = await verificationDb.ClassroomSessions.SingleAsync(x => x.Id == session.Id); var annotations = await verificationDb.ClassroomBoardAnnotations.Where(x => x.ClassroomSessionId == session.Id).ToArrayAsync(); Assert.Equal(1, stored.AnnotationRevision); Assert.Single(annotations); Assert.Equal(accepted.Annotations!.Annotations.Single().Id, annotations.Single().Id);
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.ClassroomBoardAnnotations.RemoveRange(await db.ClassroomBoardAnnotations.Where(x => x.ClassroomSessionId == session.Id).ToArrayAsync()); db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(x => x.Id == session.Id).ToArrayAsync()); db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(x => x.Id == offering.Id).ToArrayAsync()); db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(x => x.Id == course.Id).ToArrayAsync()); db.Academies.RemoveRange(await db.Academies.Where(x => x.Id == academy.Id).ToArrayAsync()); db.UserRoles.RemoveRange(await db.UserRoles.Where(x => x.UserId == owner.Id).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(x => x.Id == owner.Id).ToArrayAsync()); await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task StudyChapters_ConcurrentSameOrderPersistsOneAndReturnsAStableConflict()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"sql-study-order-owner-{Guid.NewGuid():N}@local.test", "Owner de estudio SQL", now);
        var ownerStudy = Study.Create(owner.Id, "Estudio de autor", null, StudyVisibility.Private, PublicationStatus.Draft, now);
        var adminStudy = Study.Create(owner.Id, "Estudio administrativo", null, StudyVisibility.Private, PublicationStatus.Draft, now);
        const string initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var ownerRequest = new SaveStudyChapterRequest("Capítulo concurrente", initialFen, "*", "white", 0);
        var adminRequest = new CreateBackofficeModuleItemRequest(
            Module: "StudyChapter", ParentId: adminStudy.Id, Code: "", Name: "Capítulo administrativo", Description: null, SortOrder: 0,
            Fen: initialFen, Pgn: "*", InitialMove: null, FinalMove: null, SolutionMoves: null, Mode: "white", Hint: null,
            Difficulty: null, Rating: null, EngineConfiguration: null, MinThinkTimeSeconds: null, MaxThinkTimeSeconds: null,
            MaximumMoves: null, StartsAtUtc: null, EndsAtUtc: null, TournamentType: null, GameMode: null, Variant: null,
            InitialSeconds: null, IncrementSeconds: null, Rounds: null, MinimumRating: null, MaximumRating: null,
            MinimumPlayers: null, MaximumPlayers: null, Visibility: null, MaximumAttempts: null);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(owner); db.Studies.AddRange(ownerStudy, adminStudy); await db.SaveChangesAsync();
            }

            async Task<string?> AddAsOwnerAsync(string name)
            {
                try
                {
                    await using var scope = provider.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<IStudyService>().AddChapterAsync(ownerStudy.Id, ownerRequest with { Name = name }, owner.Id, CancellationToken.None);
                    return null;
                }
                catch (DomainException exception) { return exception.Code; }
            }
            async Task<string?> AddAsAdministratorAsync(string name)
            {
                try
                {
                    await using var scope = provider.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<IBackofficeModulesService>().CreateAsync(adminRequest with { Name = name }, owner.Id, CancellationToken.None);
                    return null;
                }
                catch (DomainException exception) { return exception.Code; }
            }

            var ownerOutcomes = await Task.WhenAll(AddAsOwnerAsync("Capítulo A"), AddAsOwnerAsync("Capítulo B"));
            Assert.Single(ownerOutcomes, result => result is null);
            Assert.Single(ownerOutcomes, result => result == "study.chapter_order_conflict");
            var adminOutcomes = await Task.WhenAll(AddAsAdministratorAsync("Capítulo C"), AddAsAdministratorAsync("Capítulo D"));
            Assert.Single(adminOutcomes, result => result is null);
            Assert.Single(adminOutcomes, result => result == "study.chapter_order_conflict");

            await using var verify = provider.CreateAsyncScope();
            var verificationDb = verify.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.StudyChapters.Where(item => item.StudyId == ownerStudy.Id && item.SortOrder == 0).ToArrayAsync());
            Assert.Single(await verificationDb.StudyChapters.Where(item => item.StudyId == adminStudy.Id && item.SortOrder == 0).ToArrayAsync());
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var studyIds = new[] { ownerStudy.Id, adminStudy.Id };
            db.StudyChapters.RemoveRange(await db.StudyChapters.Where(item => studyIds.Contains(item.StudyId)).ToArrayAsync());
            db.Studies.RemoveRange(await db.Studies.Where(item => studyIds.Contains(item.Id)).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == owner.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == owner.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task StudyVariations_ConcurrentSameSiblingOrderPersistsOneAndReturnsAStableConflict()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable); if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection(); var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ChessDatabase"] = connectionString, ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes" }).Build(); services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); await using var provider = services.BuildServiceProvider();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"sql-variation-owner-{Guid.NewGuid():N}@local.test", "Owner SQL", now); var study = Study.Create(owner.Id, "Estudio SQL", null, StudyVisibility.Private, PublicationStatus.Draft, now); const string fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"; var chapter = StudyChapter.Create(study.Id, "Capítulo SQL", fen, "*", "white", 0); var request = new SaveStudyVariationRequest(null, "Variante", fen, "1. e4", "white", 0);
        try { await using (var setup = provider.CreateAsyncScope()) { var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>(); db.Users.Add(owner); db.Studies.Add(study); db.StudyChapters.Add(chapter); await db.SaveChangesAsync(); }
            async Task<string?> AddAsync(string name) { try { await using var scope = provider.CreateAsyncScope(); await scope.ServiceProvider.GetRequiredService<IStudyService>().AddVariationAsync(study.Id, chapter.Id, request with { Name = name }, owner.Id, CancellationToken.None); return null; } catch (DomainException exception) { return exception.Code; } }
            var outcomes = await Task.WhenAll(AddAsync("Variante A"), AddAsync("Variante B")); Assert.Single(outcomes, x => x is null); Assert.Single(outcomes, x => x == "study_variation.order_conflict"); await using var verify = provider.CreateAsyncScope(); Assert.Single(await verify.ServiceProvider.GetRequiredService<ChessDbContext>().StudyVariations.Where(x => x.StudyChapterId == chapter.Id && x.ParentVariationId == null && x.SortOrder == 0).ToArrayAsync()); }
        finally { await using var cleanup = provider.CreateAsyncScope(); var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>(); db.StudyVariations.RemoveRange(await db.StudyVariations.Where(x => x.StudyChapterId == chapter.Id).ToArrayAsync()); db.StudyChapters.RemoveRange(await db.StudyChapters.Where(x => x.Id == chapter.Id).ToArrayAsync()); db.Studies.RemoveRange(await db.Studies.Where(x => x.Id == study.Id).ToArrayAsync()); db.Users.RemoveRange(await db.Users.Where(x => x.Id == owner.Id).ToArrayAsync()); await db.SaveChangesAsync(); }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task PasswordReset_ConcurrentUseOfTheSameTokenChangesPasswordExactlyOnce()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration); services.AddScoped<Chess.Application.Identity.AuthenticationService>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var user = UserAccount.Create($"sql-reset-{Guid.NewGuid():N}@local.test", "Reset SQL", now);
        user.SetPasswordHash("old-password-hash", now);
        var rawToken = $"sql-reset-{Guid.NewGuid():N}";
        var reset = PasswordResetRequest.Create(user.Id, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))), now.AddMinutes(10), now);
        try
        {
            await using (var scope = provider.CreateAsyncScope())
            {
                var setupDb = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await setupDb.Database.CanConnectAsync());
                setupDb.Users.Add(user); setupDb.PasswordResetRequests.Add(reset); await setupDb.SaveChangesAsync();
            }
            async Task<string?> ResetAsync(string password)
            {
                try
                {
                    await using var scope = provider.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<Chess.Application.Identity.AuthenticationService>()
                        .ResetPasswordAsync(new ResetPasswordRequest(rawToken, password), CancellationToken.None);
                    return null;
                }
                catch (DomainException exception) { return exception.Code; }
            }

            var outcomes = await Task.WhenAll(ResetAsync("NuevaA123!!"), ResetAsync("OtraA123!!"));
            Assert.Single(outcomes, outcome => outcome is null);
            Assert.Single(outcomes, outcome => outcome == "identity.invalid_password_reset");
            await using var verify = provider.CreateAsyncScope();
            var db = verify.ServiceProvider.GetRequiredService<ChessDbContext>();
            var storedReset = await db.PasswordResetRequests.SingleAsync(item => item.Id == reset.Id);
            var storedUser = await db.Users.SingleAsync(item => item.Id == user.Id);
            Assert.NotNull(storedReset.UsedAtUtc);
            var passwordService = verify.ServiceProvider.GetRequiredService<IPasswordService>();
            Assert.True(passwordService.Verify(storedUser, storedUser.PasswordHash, "NuevaA123!!") || passwordService.Verify(storedUser, storedUser.PasswordHash, "OtraA123!!"));
        }
        finally
        {
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.PasswordResetRequests.RemoveRange(await db.PasswordResetRequests.Where(item => item.Id == reset.Id).ToArrayAsync());
            db.RefreshSessions.RemoveRange(await db.RefreshSessions.Where(item => item.UserId == user.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == user.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == user.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task AcademyProfile_ConcurrentEditsWithTheSameRevisionPersistExactlyOneUpdate()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"sql-academy-revision-{Guid.NewGuid():N}@local.test", "Academia SQL", now);
        var academy = Academy.Create($"SQL-REV-{Guid.NewGuid():N}", "Academia inicial", null, owner.Id, null, null, null, null, null, now);
        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(owner); db.Academies.Add(academy); await db.SaveChangesAsync();
            }

            var loaded = 0;
            var bothLoaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<bool> SaveAsync(string name)
            {
                await using var scope = provider.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                var tracked = await db.Academies.SingleAsync(item => item.Id == academy.Id);
                Assert.Equal(1, tracked.Revision);
                tracked.Update(name, null, null, null, null, null, null, now.AddSeconds(1));
                if (Interlocked.Increment(ref loaded) == 2) bothLoaded.SetResult();
                await bothLoaded.Task;
                try { await db.SaveChangesAsync(); return true; }
                catch (DbUpdateConcurrencyException) { return false; }
            }

            var outcomes = await Task.WhenAll(SaveAsync("Academia SQL A"), SaveAsync("Academia SQL B"));
            Assert.Single(outcomes, success => success);
            Assert.Single(outcomes, success => !success);
            await using var verification = provider.CreateAsyncScope();
            var persisted = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().Academies.SingleAsync(item => item.Id == academy.Id);
            Assert.True(persisted.Name is "Academia SQL A" or "Academia SQL B");
            Assert.Equal(2, persisted.Revision);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == owner.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == owner.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task SocialFriends_ConcurrentSameAddPersistsOneDirectionalRelation()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"sql-friend-owner-{Guid.NewGuid():N}@local.test", "Propietario social SQL", now);
        var friend = UserAccount.Create($"sql-friend-target-{Guid.NewGuid():N}@local.test", "Amigo social SQL", now);
        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(owner, friend);
                await db.SaveChangesAsync();
            }
            async Task<FriendRequestDto> SendAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ISocialService>().SendFriendRequestAsync(owner.Id, new AddFriendRequest(friend.Id), CancellationToken.None);
            }
            var results = await Task.WhenAll(SendAsync(), SendAsync());
            Assert.All(results, result => Assert.Equal(friend.Id, result.RecipientUserId));
            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Empty(await verificationDb.UserFriends.Where(item => item.UserId == owner.Id && item.FriendUserId == friend.Id).ToArrayAsync());
            Assert.Single(await verificationDb.UserFriendRequests.Where(item => item.RequesterUserId == owner.Id && item.RecipientUserId == friend.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.UserFriends.RemoveRange(await db.UserFriends.Where(item => item.UserId == owner.Id || item.FriendUserId == owner.Id || item.UserId == friend.Id || item.FriendUserId == friend.Id).ToArrayAsync());
            db.UserFriendRequests.RemoveRange(await db.UserFriendRequests.Where(item => item.RequesterUserId == owner.Id || item.RecipientUserId == owner.Id || item.RequesterUserId == friend.Id || item.RecipientUserId == friend.Id).ToArrayAsync());
            var notifications = await db.UserNotifications.Where(item => item.RecipientUserId == owner.Id || item.RecipientUserId == friend.Id).ToArrayAsync();
            var notificationIds = notifications.Select(item => item.Id).ToArray();
            db.NotificationOutboxMessages.RemoveRange(await db.NotificationOutboxMessages.Where(item => notificationIds.Contains(item.UserNotificationId)).ToArrayAsync());
            db.UserNotifications.RemoveRange(notifications);
            await db.SaveChangesAsync();
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == owner.Id || item.UserId == friend.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == owner.Id || item.Id == friend.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task SocialFriends_ConcurrentSameRemoveIsIdempotentAndLeavesNoRelation()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"sql-friend-remove-owner-{Guid.NewGuid():N}@local.test", "Propietario baja social SQL", now);
        var friend = UserAccount.Create($"sql-friend-remove-target-{Guid.NewGuid():N}@local.test", "Amigo baja social SQL", now);
        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(owner, friend);
                db.UserFriends.Add(UserFriend.Create(owner.Id, friend.Id, now));
                await db.SaveChangesAsync();
            }

            async Task RemoveAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ISocialService>().RemoveFriendAsync(owner.Id, friend.Id, CancellationToken.None);
            }

            await Task.WhenAll(RemoveAsync(), RemoveAsync());
            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Empty(await verificationDb.UserFriends.Where(item => item.UserId == owner.Id && item.FriendUserId == friend.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.UserFriends.RemoveRange(await db.UserFriends.Where(item => item.UserId == owner.Id || item.FriendUserId == owner.Id || item.UserId == friend.Id || item.FriendUserId == friend.Id).ToArrayAsync());
            await db.SaveChangesAsync();
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == owner.Id || item.UserId == friend.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == owner.Id || item.Id == friend.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task Matchmaking_ConcurrentSameCancelReturnsTheDurableCancelledTicket()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddChessInfrastructure(configuration);
        services.AddScoped<MatchmakingService>();
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"sql-matchmaking-cancel-{Guid.NewGuid():N}@local.test", "Jugador cancela SQL", now);
        var ticket = GameMatchmakingTicket.Create(player.Id, "5+3", now, now.AddMinutes(5));
        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.Add(player); db.GameMatchmakingTickets.Add(ticket);
                await db.SaveChangesAsync();
            }

            async Task<MatchmakingTicketDto> CancelAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<MatchmakingService>().CancelAsync(player.Id, CancellationToken.None);
            }

            var results = await Task.WhenAll(CancelAsync(), CancelAsync());
            Assert.All(results, result => Assert.Equal("Cancelled", result.Status));
            Assert.All(results, result => Assert.Equal(ticket.Id, result.Id));
            await using var verification = provider.CreateAsyncScope();
            var persisted = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().GameMatchmakingTickets.SingleAsync(item => item.Id == ticket.Id);
            Assert.Equal(GameMatchmakingTicketStatus.Cancelled, persisted.Status);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.GameMatchmakingTickets.RemoveRange(await db.GameMatchmakingTickets.Where(item => item.Id == ticket.Id).ToArrayAsync());
            await db.SaveChangesAsync();
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == player.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == player.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task ContentProgress_ConcurrentCompletionSucceedsAndPersistsOneDurableMark()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"sql-content-owner-{suffix}@local.test", "Propietario contenido SQL", now);
        var student = UserAccount.Create($"sql-content-student-{suffix}@local.test", "Alumno contenido SQL", now);
        var academy = Academy.Create($"SQL-CP-{suffix}", "Academia contenido SQL", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SQL-CP-C-{suffix}", "Curso contenido SQL", null, now);
        var module = CourseModule.Create(course.Id, "Módulo SQL", 1, now);
        var category = CourseCategory.Create(module.Id, "Categoría SQL", null, 1);
        var activity = CourseActivity.Create(category.Id, "Actividad SQL", null, "lesson", 10, null, 1);
        var sheet = CourseSheet.Create(activity.Id, "Ficha SQL", null, "Contenido", 1m, 1);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta SQL", null, now.AddDays(-1), now.AddDays(10), 0m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, offering.SessionCount, now);

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(owner, student);
                db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseModules.Add(module); db.CourseCategories.Add(category); db.CourseActivities.Add(activity); db.CourseSheets.Add(sheet); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment);
                await db.SaveChangesAsync();
            }

            async Task CompleteAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IStudentLearningService>().CompleteCourseSheetAsync(sheet.Id, student.Id, CancellationToken.None);
            }

            await Task.WhenAll(CompleteAsync(), CompleteAsync());
            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.LearningContentProgresses.Where(item => item.StudentUserId == student.Id && item.CourseSheetId == sheet.Id).ToArrayAsync());
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.LearningContentProgresses.RemoveRange(await db.LearningContentProgresses.Where(item => item.StudentUserId == student.Id || item.CourseSheetId == sheet.Id).ToArrayAsync());
            db.Enrollments.RemoveRange(await db.Enrollments.Where(item => item.Id == enrollment.Id).ToArrayAsync());
            db.CourseSheets.RemoveRange(await db.CourseSheets.Where(item => item.Id == sheet.Id).ToArrayAsync());
            db.CourseActivities.RemoveRange(await db.CourseActivities.Where(item => item.Id == activity.Id).ToArrayAsync());
            db.CourseCategories.RemoveRange(await db.CourseCategories.Where(item => item.Id == category.Id).ToArrayAsync());
            db.CourseModules.RemoveRange(await db.CourseModules.Where(item => item.Id == module.Id).ToArrayAsync());
            db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(item => item.Id == offering.Id).ToArrayAsync());
            db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(item => item.Id == course.Id).ToArrayAsync());
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            await db.SaveChangesAsync();
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == owner.Id || item.UserId == student.Id).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => item.Id == owner.Id || item.Id == student.Id).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task AssignmentProgressAndAttempts_ConcurrentFirstWritesPersistOneOfEachAndReturnStableConflicts()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ChessDatabase"] = connectionString,
            ["Jwt:SigningKey"] = "sql-server-integration-test-signing-key-with-at-least-32-bytes"
        }).Build();
        services.AddSingleton<IConfiguration>(configuration); services.AddLogging(); services.AddSingleton<IClassroomRealtimePublisher, NoopClassroomRealtimePublisher>(); services.AddChessInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var owner = UserAccount.Create($"sql-progress-owner-{suffix}@local.test", "Propietario progreso SQL", now);
        var student = UserAccount.Create($"sql-progress-student-{suffix}@local.test", "Alumno progreso SQL", now);
        var academy = Academy.Create($"SQL-PROGRESS-{suffix}", "Academia progreso SQL", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, $"SQL-PROGRESS-C-{suffix}", "Curso progreso SQL", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, owner.Id, "Oferta progreso SQL", null, now.AddDays(-1), now.AddDays(10), 0m, 3, 10, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, owner.Id, now.AddMinutes(-5), now.AddHours(1), "meet.jit.si"); session.Open();
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, offering.SessionCount, now);
        var topic = PuzzleTopic.Create($"SQL-PROGRESS-T-{suffix}", "Tema progreso SQL", null, 0, PublicationStatus.Active, now);
        var initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var puzzle = Puzzle.Create(topic.Id, $"SQL-PROGRESS-P-{suffix}", "Ejercicio progreso SQL", null, 0, initialFen, "1. e4", "e2e4", "e2e4", "e2e4", "Training", null, PublicationStatus.Active, now);
        var assignment = ClassroomAssignment.Create(session.Id, puzzle.Id, null, 2);
        var userIds = new[] { owner.Id, student.Id };

        try
        {
            await using (var setup = provider.CreateAsyncScope())
            {
                var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.True(await db.Database.CanConnectAsync());
                db.Users.AddRange(owner, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.ClassroomSessions.Add(session); db.Enrollments.Add(enrollment); db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle); db.ClassroomAssignments.Add(assignment);
                await db.SaveChangesAsync();
            }

            await using (var directSubmission = provider.CreateAsyncScope())
            {
                var service = directSubmission.ServiceProvider.GetRequiredService<IStudentLearningService>();
                var missingProgress = await Assert.ThrowsAsync<DomainException>(() =>
                    service.SubmitAssignmentAttemptAsync(assignment.Id, new SubmitClassroomAssignmentAttemptRequest("e2e4"), student.Id, CancellationToken.None));
                Assert.Equal("learning.assignment_progress_required", missingProgress.Code);
            }

            await using (var wrongAttempt = provider.CreateAsyncScope())
            {
                var service = wrongAttempt.ServiceProvider.GetRequiredService<IStudentLearningService>();
                var wrongProgress = await service.SaveAssignmentProgressMoveAsync(
                    assignment.Id,
                    new SaveClassroomAssignmentProgressMoveRequest("d2", "d4", null, 0),
                    student.Id,
                    CancellationToken.None);
                Assert.Equal("d2d4", wrongProgress.Moves);
                var result = await service.SubmitAssignmentAttemptAsync(
                    assignment.Id,
                    new SubmitClassroomAssignmentAttemptRequest("d2d4"),
                    student.Id,
                    CancellationToken.None);
                Assert.False(result.IsCorrect);
                Assert.Equal(1, result.AttemptNumber);
            }
            await using (var retryVerification = provider.CreateAsyncScope())
            {
                var retryDb = retryVerification.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.Empty(await retryDb.ClassroomAssignmentProgresses.Where(item => item.ClassroomAssignmentId == assignment.Id && item.StudentUserId == student.Id).ToArrayAsync());
                Assert.Single(await retryDb.ClassroomAssignmentAttempts.Where(item => item.ClassroomAssignmentId == assignment.Id && item.StudentUserId == student.Id).ToArrayAsync());
            }

            async Task<string> MoveAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                try
                {
                    var result = await scope.ServiceProvider.GetRequiredService<IStudentLearningService>().SaveAssignmentProgressMoveAsync(assignment.Id, new SaveClassroomAssignmentProgressMoveRequest("e2", "e4", null, 0), student.Id, CancellationToken.None);
                    return result.Revision == 1 ? "accepted" : "unexpected_revision";
                }
                catch (DomainException exception) { return exception.Code; }
            }

            var outcomes = await Task.WhenAll(MoveAsync(), MoveAsync());
            Assert.Single(outcomes, outcome => outcome == "accepted");
            Assert.Single(outcomes, outcome => outcome == "assignment_progress.conflict");
            await using var verification = provider.CreateAsyncScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            var progress = Assert.Single(await verificationDb.ClassroomAssignmentProgresses.Where(item => item.ClassroomAssignmentId == assignment.Id && item.StudentUserId == student.Id).ToArrayAsync());
            Assert.Equal(1, progress.Revision);
            Assert.Equal("e2e4", progress.Moves);

            await using (var alteredSubmission = provider.CreateAsyncScope())
            {
                var service = alteredSubmission.ServiceProvider.GetRequiredService<IStudentLearningService>();
                var mismatchedAnswer = await Assert.ThrowsAsync<DomainException>(() =>
                    service.SubmitAssignmentAttemptAsync(assignment.Id, new SubmitClassroomAssignmentAttemptRequest("d2d4"), student.Id, CancellationToken.None));
                Assert.Equal("learning.assignment_answer_mismatch", mismatchedAnswer.Code);
            }
            Assert.Single(await verificationDb.ClassroomAssignmentAttempts.Where(item => item.ClassroomAssignmentId == assignment.Id && item.StudentUserId == student.Id).ToArrayAsync());

            async Task<string> SubmitAsync()
            {
                await using var scope = provider.CreateAsyncScope();
                try
                {
                    var result = await scope.ServiceProvider.GetRequiredService<IStudentLearningService>().SubmitAssignmentAttemptAsync(assignment.Id, new SubmitClassroomAssignmentAttemptRequest("e2e4"), student.Id, CancellationToken.None);
                    return result.AttemptNumber == 2 ? "accepted" : "unexpected_attempt";
                }
                catch (DomainException exception) { return exception.Code; }
            }

            var attemptOutcomes = await Task.WhenAll(SubmitAsync(), SubmitAsync());
            Assert.Single(attemptOutcomes, outcome => outcome == "accepted");
            Assert.Single(attemptOutcomes, outcome => outcome == "assignment_attempt.conflict");
            Assert.Equal(2, await verificationDb.ClassroomAssignmentAttempts.CountAsync(item => item.ClassroomAssignmentId == assignment.Id && item.StudentUserId == student.Id));
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.ClassroomAssignmentProgresses.RemoveRange(await db.ClassroomAssignmentProgresses.Where(item => item.ClassroomAssignmentId == assignment.Id).ToArrayAsync());
            db.ClassroomAssignmentAttempts.RemoveRange(await db.ClassroomAssignmentAttempts.Where(item => item.ClassroomAssignmentId == assignment.Id).ToArrayAsync());
            db.ClassroomAssignments.RemoveRange(await db.ClassroomAssignments.Where(item => item.Id == assignment.Id).ToArrayAsync());
            db.Enrollments.RemoveRange(await db.Enrollments.Where(item => item.Id == enrollment.Id).ToArrayAsync());
            db.ClassroomSessions.RemoveRange(await db.ClassroomSessions.Where(item => item.Id == session.Id).ToArrayAsync());
            db.CourseOfferings.RemoveRange(await db.CourseOfferings.Where(item => item.Id == offering.Id).ToArrayAsync());
            db.AcademyCourses.RemoveRange(await db.AcademyCourses.Where(item => item.Id == course.Id).ToArrayAsync());
            db.Academies.RemoveRange(await db.Academies.Where(item => item.Id == academy.Id).ToArrayAsync());
            db.Puzzles.RemoveRange(await db.Puzzles.Where(item => item.Id == puzzle.Id).ToArrayAsync());
            db.PuzzleTopics.RemoveRange(await db.PuzzleTopics.Where(item => item.Id == topic.Id).ToArrayAsync());
            await db.SaveChangesAsync();
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => userIds.Contains(item.UserId)).ToArrayAsync());
            db.Users.RemoveRange(await db.Users.Where(item => userIds.Contains(item.Id)).ToArrayAsync());
            await db.SaveChangesAsync();
        }
    }

    private sealed class NoopClassroomRealtimePublisher : IClassroomRealtimePublisher
    {
        public Task PublishMessageAsync(ClassroomMessageDto message, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task PublishBoardUpdatedAsync(ClassroomBoardDto board, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task PublishBoardAnnotationsUpdatedAsync(ClassroomBoardAnnotationsDto annotations, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task PublishBoardSynchronizedAsync(ClassroomBoardSynchronizationDto synchronization, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task PublishRecordingUpdatedAsync(ClassroomRecordingDto recording, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class NoopGameRealtimePublisher : IGameRealtimePublisher
    {
        public Task PublishUpdatedAsync(GameDto game, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class RecordingNotificationPublisher : IRealtimeNotificationPublisher
    {
        public ConcurrentQueue<(Guid RecipientUserId, UserNotificationDto Notification)> Messages { get; } = new();
        public Task PublishCreatedAsync(Guid recipientUserId, UserNotificationDto notification, CancellationToken ct)
        {
            Messages.Enqueue((recipientUserId, notification));
            return Task.CompletedTask;
        }
    }

    private sealed record EnrollmentOutcome(bool IsAccepted, Guid? EnrollmentId, string? ErrorCode)
    {
        public static EnrollmentOutcome Accepted(Guid enrollmentId) => new(true, enrollmentId, null);
        public static EnrollmentOutcome Rejected(string errorCode) => new(false, null, errorCode);
    }

    private sealed record TrainingAttemptOutcome(bool IsAccepted, int? AttemptNumber, string? ErrorCode)
    {
        public static TrainingAttemptOutcome Accepted(int attemptNumber) => new(true, attemptNumber, null);
        public static TrainingAttemptOutcome Rejected(string errorCode) => new(false, null, errorCode);
    }

    private sealed record BoardMoveOutcome(bool IsAccepted, ClassroomBoardDto? Board, string? ErrorCode)
    {
        public static BoardMoveOutcome Accepted(ClassroomBoardDto board) => new(true, board, null);
        public static BoardMoveOutcome Rejected(string errorCode) => new(false, null, errorCode);
    }

    private sealed record AnnotationOutcome(bool IsAccepted, ClassroomBoardAnnotationsDto? Annotations, string? ErrorCode)
    {
        public static AnnotationOutcome Accepted(ClassroomBoardAnnotationsDto annotations) => new(true, annotations, null);
        public static AnnotationOutcome Rejected(string errorCode) => new(false, null, errorCode);
    }

    private sealed record TournamentRegistrationOutcome(bool IsAccepted, Guid? ParticipantId, string? ErrorCode)
    {
        public static TournamentRegistrationOutcome Accepted(Guid participantId) => new(true, participantId, null);
        public static TournamentRegistrationOutcome Rejected(string errorCode) => new(false, null, errorCode);
    }
}
