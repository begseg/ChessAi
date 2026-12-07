using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Threading.Channels;
using Chess.Api.Hubs;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Backoffice;
using Chess.Domain.Identity;
using Chess.Domain.Training;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class ClassroomRealtimeTests
{
    [Fact]
    public async Task RecordedPgnAssignment_IsDurableVisibleToTheStudentAndReconstructsTheAttempt()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        using var teacherClient = factory.CreateClient();
        teacherClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
        const string pgn = "1. e4 e5 2. Nf3 *";

        var response = await teacherClient.PostAsJsonAsync($"/api/v1/teaching/sessions/{session.Id}/assignments/pgn", new CreateClassroomPgnAssignmentRequest("file", pgn, null, 2, 50m, 5m, "Reproduce la grabación", DurationMinutes: 3, FileName: "clase-apertura.pgn"));
        response.EnsureSuccessStatusCode();
        var assignment = await response.Content.ReadFromJsonAsync<ClassroomAssignmentDto>();
        Assert.NotNull(assignment);
        Assert.Null(assignment!.PuzzleId);
        Assert.Equal("file", assignment.Source);
        Assert.Equal(pgn, assignment.PuzzlePgnSnapshot);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", assignment.PuzzleFenSnapshot);

        using var studentClient = factory.CreateClient();
        studentClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        var enrollments = await studentClient.GetFromJsonAsync<StudentEnrollmentDto[]>("/api/v1/learning/mine");
        var studentAssignment = enrollments!.SelectMany(item => item.Sessions).SelectMany(item => item.Assignments).Single(item => item.Id == assignment.Id);
        Assert.Equal("file", studentAssignment.Source);
        Assert.Equal(pgn, studentAssignment.ExercisePgn);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.ClassroomAssignmentAttempts.Add(ClassroomAssignmentAttempt.Create(assignment.Id, student.Id, 1, "e2e4e7e5g1f3", true, DateTimeOffset.UtcNow, 50m));
            await db.SaveChangesAsync();
        }

        var attempts = await teacherClient.GetFromJsonAsync<ClassroomAssignmentAttemptResultDto[]>($"/api/v1/teaching/sessions/{session.Id}/assignments/{assignment.Id}/attempts");
        var attempt = Assert.Single(attempts!);
        Assert.Equal(assignment.PuzzleFenSnapshot, attempt.InitialFen);
        Assert.Contains("Nf3", attempt.AttemptPgn, StringComparison.Ordinal);
        Assert.Equal(pgn, attempt.AssignedExercisePgn);

        using var verification = factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.ClassroomAssignments.Where(item => item.Id == assignment.Id && item.PuzzleId == null).ToArrayAsync());
    }

    [Fact]
    public async Task ExerciseResults_ArePublishedDurablyToTheClassroomAndDeniedOutsideTheEnrollment()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true);
        var (teacher, student, outsider, session) = await SeedOpenedClassroomAsync(factory);
        var now = DateTimeOffset.UtcNow;
        var topic = PuzzleTopic.Create($"RESULTS-{Guid.NewGuid():N}", "Resultados", null, 1, PublicationStatus.Active, now);
        var puzzle = Puzzle.Create(topic.Id, "R-01", "Resultado inmediato", null, 1, null, "1. e4", "e2e4", "e2e4", "e2e4", "guided", null, PublicationStatus.Active, now);
        var assignment = ClassroomAssignment.Create(session.Id, puzzle.Id, null, 1, 100m, 0m);
        var attempt = ClassroomAssignmentAttempt.Create(assignment.Id, student.Id, 1, "e2e4", true, now, 100m);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.PuzzleTopics.Add(topic); db.Puzzles.Add(puzzle); db.ClassroomAssignments.Add(assignment); db.ClassroomAssignmentAttempts.Add(attempt);
            await db.SaveChangesAsync();
        }

        using var teacherClient = factory.CreateClient();
        teacherClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
        var publishedResponse = await teacherClient.PostAsync($"/api/v1/teaching/sessions/{session.Id}/exercise-results/publish", null);
        publishedResponse.EnsureSuccessStatusCode();
        var published = await publishedResponse.Content.ReadFromJsonAsync<ClassroomExerciseResultsDto>();
        Assert.NotNull(published);
        var result = Assert.Single(published!.Results);
        Assert.Equal(student.Id, result.StudentUserId);
        Assert.Equal(100m, result.Score);
        Assert.Equal(1, result.Rank);

        using var studentClient = factory.CreateClient();
        studentClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        var recovered = await studentClient.GetFromJsonAsync<ClassroomExerciseResultsDto>($"/api/v1/learning/classroom-sessions/{session.Id}/exercise-results/latest");
        Assert.Equal(published.PublicationId, recovered!.PublicationId);

        using var outsiderClient = factory.CreateClient();
        outsiderClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
        var denied = await outsiderClient.GetAsync($"/api/v1/learning/classroom-sessions/{session.Id}/exercise-results/latest");
        Assert.False(denied.IsSuccessStatusCode);

        using var verification = factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.ClassroomExerciseResultPublications.Where(item => item.Id == published.PublicationId).ToArrayAsync());
    }

    [Fact]
    public async Task TeacherPuzzleSearch_LoadsOnlyActiveTopicsAndExercisesForTheSelectedDifficulty()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (teacher, _, _, session) = await SeedOpenedClassroomAsync(factory);
        var now = DateTimeOffset.UtcNow;
        var tactics = PuzzleTopic.Create($"TACTICS-{Guid.NewGuid():N}", "Táctica", null, 1, PublicationStatus.Active, now);
        var endings = PuzzleTopic.Create($"ENDINGS-{Guid.NewGuid():N}", "Finales", null, 2, PublicationStatus.Active, now);
        var archived = PuzzleTopic.Create($"ARCHIVED-{Guid.NewGuid():N}", "Archivado", null, 3, PublicationStatus.Archived, now);
        var normalFirst = Puzzle.Create(tactics.Id, "10", "Normal diez", "Ejercicio", 1, null, "1. e4", "e2e4", "e7e5", "e2e4 e7e5", "guided", null, PublicationStatus.Active, now, difficulty: BattleRushDifficulty.Normal);
        var normalSecond = Puzzle.Create(tactics.Id, "02", "Normal dos", "Ejercicio", 2, null, "1. d4", "d2d4", "d7d5", "d2d4 d7d5", "guided", null, PublicationStatus.Active, now, difficulty: BattleRushDifficulty.Normal);
        var ending = Puzzle.Create(endings.Id, "20", "Final", "Ejercicio", 1, null, "1. Kf2", "e1f2", "e8f7", "e1f2 e8f7", "guided", null, PublicationStatus.Active, now, difficulty: BattleRushDifficulty.Normal);
        var easy = Puzzle.Create(tactics.Id, "01", "Fácil", "Ejercicio", 0, null, "1. c4", "c2c4", "e7e5", "c2c4 e7e5", "guided", null, PublicationStatus.Active, now, difficulty: BattleRushDifficulty.Easy);
        var hidden = Puzzle.Create(archived.Id, "99", "Oculto", "Ejercicio", 1, null, "1. Nf3", "g1f3", "g8f6", "g1f3 g8f6", "guided", null, PublicationStatus.Active, now, difficulty: BattleRushDifficulty.Normal);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.PuzzleTopics.AddRange(tactics, endings, archived);
            db.Puzzles.AddRange(normalFirst, normalSecond, ending, easy, hidden);
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
        var topics = await client.GetFromJsonAsync<List<TeacherPuzzleTopicDto>>($"/api/v1/teaching/sessions/{session.Id}/available-puzzle-topics?difficulty=Normal");
        var exercises = await client.GetFromJsonAsync<List<TeacherPuzzleDto>>($"/api/v1/teaching/sessions/{session.Id}/available-puzzles?difficulty=Normal&topicId={tactics.Id}");

        Assert.NotNull(topics);
        Assert.Equal(new[] { (tactics.Id, 2), (endings.Id, 1) }, topics!.Select(topic => (topic.Id, topic.ExerciseCount)));
        Assert.NotNull(exercises);
        Assert.Equal(new[] { normalSecond.Id, normalFirst.Id }, exercises!.Select(exercise => exercise.Id));
        Assert.All(exercises, exercise =>
        {
            Assert.Equal(tactics.Id, exercise.TopicId);
            Assert.Equal("Normal", exercise.Difficulty);
        });
    }

    [Fact]
    public async Task ClassroomPresence_RequiresAttendance_TracksMultipleConnections_AndPreservesDurableHistory()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var firstStudentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        await using var secondStudentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        var presenceEvents = ReceivePresence(teacherConnection);

        await Task.WhenAll(teacherConnection.StartAsync(), firstStudentConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), firstStudentConnection.InvokeAsync("JoinClassroom", session.Id));
            Assert.Empty(await teacherConnection.InvokeAsync<Guid[]>("GetClassroomParticipantPresence", session.Id));
            await Assert.ThrowsAsync<HubException>(() => firstStudentConnection.InvokeAsync("EnterClassroomPresence", session.Id));

            using (var attendanceScope = factory.Services.CreateScope())
            {
                var db = attendanceScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.ClassroomAttendances.Add(ClassroomAttendance.Join(session.Id, student.Id, DateTimeOffset.UtcNow));
                await db.SaveChangesAsync();
            }

            await firstStudentConnection.InvokeAsync("EnterClassroomPresence", session.Id);
            var connected = await ReadPresenceAsync(presenceEvents.Reader);
            Assert.True(connected.Connected);
            Assert.Equal(student.Id, connected.StudentUserId);
            Assert.Equal([student.Id], await teacherConnection.InvokeAsync<Guid[]>("GetClassroomParticipantPresence", session.Id));

            await secondStudentConnection.StartAsync();
            await secondStudentConnection.InvokeAsync("JoinClassroom", session.Id);
            await secondStudentConnection.InvokeAsync("EnterClassroomPresence", session.Id);
            await firstStudentConnection.StopAsync();
            Assert.Equal([student.Id], await teacherConnection.InvokeAsync<Guid[]>("GetClassroomParticipantPresence", session.Id));

            await secondStudentConnection.StopAsync();
            var disconnected = await ReadPresenceAsync(presenceEvents.Reader);
            Assert.False(disconnected.Connected);
            Assert.Equal(student.Id, disconnected.StudentUserId);
            Assert.Empty(await teacherConnection.InvokeAsync<Guid[]>("GetClassroomParticipantPresence", session.Id));

            using var verification = factory.Services.CreateScope();
            var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.ClassroomAttendances.Where(item => item.ClassroomSessionId == session.Id && item.StudentUserId == student.Id).ToArrayAsync());
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), firstStudentConnection.StopAsync(), secondStudentConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ClassroomHub_ReplicatesLegacyHandAndModeratedMicrophoneFlow()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (teacher, student, outsider, session) = await SeedOpenedClassroomAsync(factory);
        var secondStudent = UserAccount.Create($"student-live-second-{Guid.NewGuid():N}@local.test", "Segundo alumno", DateTimeOffset.UtcNow);
        using (var attendanceScope = factory.Services.CreateScope())
        {
            var db = attendanceScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(secondStudent);
            db.Enrollments.Add(Enrollment.Create(session.AcademyId, session.OfferingId, secondStudent.Id, 0m, 3, DateTimeOffset.UtcNow));
            db.ClassroomAttendances.AddRange(
                ClassroomAttendance.Join(session.Id, student.Id, DateTimeOffset.UtcNow),
                ClassroomAttendance.Join(session.Id, secondStudent.Id, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
        }
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        await using var secondStudentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, secondStudent.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(SystemRole.Player, outsider.Id));
        var hand = new TaskCompletionSource<ClassroomHandRaised>(TaskCreationOptions.RunContinuationsAsynchronously);
        var invitations = Channel.CreateUnbounded<ClassroomMicrophoneInvitation>();
        var stars = Channel.CreateUnbounded<ClassroomStarGranted>();
        var microphone = new TaskCompletionSource<ClassroomMicrophoneState>(TaskCreationOptions.RunContinuationsAsynchronously);
        teacherConnection.On<ClassroomHandRaised>("classroom.hand.raised", value => hand.TrySetResult(value));
        teacherConnection.On<ClassroomMicrophoneInvitation>("classroom.microphone.invitation", value => invitations.Writer.TryWrite(value));
        teacherConnection.On<ClassroomMicrophoneState>("classroom.microphone.state", value => microphone.TrySetResult(value));
        studentConnection.On<ClassroomStarGranted>("classroom.star.granted", value => stars.Writer.TryWrite(value));
        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync(), secondStudentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id), secondStudentConnection.InvokeAsync("JoinClassroom", session.Id));
            await studentConnection.InvokeAsync("RaiseHand", session.Id);
            Assert.Equal(student.Id, (await hand.Task.WaitAsync(TimeSpan.FromSeconds(10))).StudentUserId);
            var raisedSnapshot = await teacherConnection.InvokeAsync<ClassroomModerationSnapshot>("GetClassroomModerationSnapshot", session.Id);
            Assert.Contains(student.Id, raisedSnapshot.RaisedStudentUserIds);
            using (var durableHandScope = factory.Services.CreateScope())
            {
                var durableHandDb = durableHandScope.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.NotNull((await durableHandDb.ClassroomAttendances.SingleAsync(item => item.ClassroomSessionId == session.Id && item.StudentUserId == student.Id)).HandRaisedAtUtc);
            }

            var granted = await teacherConnection.InvokeAsync<ClassroomStarGranted>("GrantClassroomStar", session.Id, student.Id);
            Assert.Equal(student.Id, granted.StudentUserId);
            var receivedStar = await stars.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(session.Id, receivedStar.ClassroomSessionId);
            Assert.Equal(student.Id, receivedStar.StudentUserId);

            var assigned = await teacherConnection.InvokeAsync<ClassroomMicrophoneAssignment>("SetMicrophoneParticipant", session.Id, student.Id, true);
            Assert.Equal(student.Id, assigned.StudentUserId);
            var invitation = await invitations.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(student.Id, invitation.StudentUserId);
            Assert.True(invitation.Enabled);
            Assert.Equal(student.Id, (await teacherConnection.InvokeAsync<ClassroomMicrophoneAssignment>("GetClassroomMicrophoneAssignment", session.Id)).StudentUserId);
            var assignedSnapshot = await teacherConnection.InvokeAsync<ClassroomModerationSnapshot>("GetClassroomModerationSnapshot", session.Id);
            Assert.Empty(assignedSnapshot.RaisedStudentUserIds);
            Assert.Equal(student.Id, assignedSnapshot.MicrophoneStudentUserId);

            await studentConnection.InvokeAsync("ReportMicrophoneState", session.Id, true);
            Assert.True((await microphone.Task.WaitAsync(TimeSpan.FromSeconds(10))).Enabled);
            Assert.True((await teacherConnection.InvokeAsync<ClassroomMicrophoneAssignment>("GetClassroomMicrophoneAssignment", session.Id)).Enabled);

            await studentConnection.StopAsync();
            await Task.Delay(100);
            var disconnectedSnapshot = await teacherConnection.InvokeAsync<ClassroomModerationSnapshot>("GetClassroomModerationSnapshot", session.Id);
            Assert.Equal(student.Id, disconnectedSnapshot.MicrophoneStudentUserId);
            Assert.False(disconnectedSnapshot.MicrophoneEnabled);
            await studentConnection.StartAsync();
            await studentConnection.InvokeAsync("JoinClassroom", session.Id);
            var recoveredByStudent = await studentConnection.InvokeAsync<ClassroomModerationSnapshot>("GetClassroomModerationSnapshot", session.Id);
            Assert.Equal(student.Id, recoveredByStudent.MicrophoneStudentUserId);
            await studentConnection.InvokeAsync("ReportMicrophoneState", session.Id, true);

            var reassigned = await teacherConnection.InvokeAsync<ClassroomMicrophoneAssignment>("SetMicrophoneParticipant", session.Id, secondStudent.Id, true);
            Assert.Equal(secondStudent.Id, reassigned.StudentUserId);
            var revoked = await invitations.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            var invitedSecond = await invitations.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(student.Id, revoked.StudentUserId);
            Assert.False(revoked.Enabled);
            Assert.Equal(secondStudent.Id, invitedSecond.StudentUserId);
            Assert.True(invitedSecond.Enabled);
            await Assert.ThrowsAsync<HubException>(() => studentConnection.InvokeAsync("ReportMicrophoneState", session.Id, true));

            var removed = await teacherConnection.InvokeAsync<ClassroomMicrophoneAssignment>("SetMicrophoneParticipant", session.Id, secondStudent.Id, false);
            Assert.Null(removed.StudentUserId);
            Assert.Null((await teacherConnection.InvokeAsync<ClassroomMicrophoneAssignment>("GetClassroomMicrophoneAssignment", session.Id)).StudentUserId);
            await Assert.ThrowsAsync<HubException>(() => secondStudentConnection.InvokeAsync("ReportMicrophoneState", session.Id, true));
            await Assert.ThrowsAsync<HubException>(() => teacherConnection.InvokeAsync("SetMicrophoneParticipant", session.Id, outsider.Id, true));
            await Assert.ThrowsAsync<HubException>(() => teacherConnection.InvokeAsync("GrantClassroomStar", session.Id, outsider.Id));

            await Assert.ThrowsAsync<HubException>(() => studentConnection.InvokeAsync("SetMicrophoneParticipant", session.Id, student.Id, false));
            await Assert.ThrowsAsync<HubException>(() => studentConnection.InvokeAsync("GrantClassroomStar", session.Id, student.Id));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync("RaiseHand", session.Id));
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync(), secondStudentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ClassroomHub_ReplicatesTeacherVideoExpansion_AndRecoversItForLateStudents()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (teacher, student, outsider, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(SystemRole.Player, outsider.Id));
        var presentation = new TaskCompletionSource<ClassroomVideoPresentationState>(TaskCreationOptions.RunContinuationsAsynchronously);
        studentConnection.On<ClassroomVideoPresentationState>("classroom.video.presentation.updated", value => presentation.TrySetResult(value));

        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            var expanded = await teacherConnection.InvokeAsync<ClassroomVideoPresentationState>("SetClassroomVideoPresentation", session.Id, true);
            Assert.True(expanded.Expanded);
            var received = await presentation.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(session.Id, received.ClassroomSessionId);
            Assert.True(received.Expanded);

            var recovered = await studentConnection.InvokeAsync<ClassroomVideoPresentationState>("GetClassroomVideoPresentation", session.Id);
            Assert.True(recovered.Expanded);
            await Assert.ThrowsAsync<HubException>(() => studentConnection.InvokeAsync("SetClassroomVideoPresentation", session.Id, false));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync<ClassroomVideoPresentationState>("GetClassroomVideoPresentation", session.Id));

            var collapsed = await teacherConnection.InvokeAsync<ClassroomVideoPresentationState>("SetClassroomVideoPresentation", session.Id, false);
            Assert.False(collapsed.Expanded);
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ClassroomHub_ReplicatesLegacyBoardOrientationAndFullScreen_AndRecoversItForStudents()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (teacher, student, outsider, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(SystemRole.Player, outsider.Id));
        var updates = Channel.CreateUnbounded<ClassroomBoardVisualState>();
        studentConnection.On<ClassroomBoardVisualState>("classroom.board.visual.updated", value => updates.Writer.TryWrite(value));

        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));

            var changed = await teacherConnection.InvokeAsync<ClassroomBoardVisualState>("SetClassroomBoardVisualState", session.Id, true, true);
            Assert.True(changed.Flipped);
            Assert.True(changed.FullScreen);

            var received = await updates.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(session.Id, received.ClassroomSessionId);
            Assert.True(received.Flipped);
            Assert.True(received.FullScreen);

            var recovered = await studentConnection.InvokeAsync<ClassroomBoardVisualState>("GetClassroomBoardVisualState", session.Id);
            Assert.True(recovered.Flipped);
            Assert.True(recovered.FullScreen);
            await Assert.ThrowsAsync<HubException>(() => studentConnection.InvokeAsync("SetClassroomBoardVisualState", session.Id, false, false));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync<ClassroomBoardVisualState>("GetClassroomBoardVisualState", session.Id));

            var restored = await teacherConnection.InvokeAsync<ClassroomBoardVisualState>("SetClassroomBoardVisualState", session.Id, false, false);
            Assert.False(restored.Flipped);
            Assert.False(restored.FullScreen);
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ClassroomHub_ReplicatesLegacyActivityPageChange_AndRecoversItForStudents()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (teacher, student, outsider, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(SystemRole.Player, outsider.Id));
        var updates = Channel.CreateUnbounded<ClassroomActivitySelectionState>();
        studentConnection.On<ClassroomActivitySelectionState>("classroom.activity.selected", value => updates.Writer.TryWrite(value));

        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            var activityId = Guid.NewGuid();
            var changed = await teacherConnection.InvokeAsync<ClassroomActivitySelectionState>("SetClassroomActivitySelection", session.Id, activityId, "lesson");
            Assert.Equal(activityId, changed.ActivityId);
            Assert.Equal("lesson", changed.ActivityType);

            var received = await updates.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(session.Id, received.ClassroomSessionId);
            Assert.Equal(activityId, received.ActivityId);

            var recovered = await studentConnection.InvokeAsync<ClassroomActivitySelectionState?>("GetClassroomActivitySelection", session.Id);
            Assert.NotNull(recovered);
            Assert.Equal(activityId, recovered.ActivityId);
            await Assert.ThrowsAsync<HubException>(() => studentConnection.InvokeAsync("SetClassroomActivitySelection", session.Id, Guid.NewGuid(), "board"));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync<ClassroomActivitySelectionState?>("GetClassroomActivitySelection", session.Id));
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ClassroomHub_ReplicatesTransientTeacherBoardPresentation_AndRestoresAuthoritativeBoard()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (teacher, student, outsider, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(SystemRole.Player, outsider.Id));
        var updates = Channel.CreateUnbounded<ClassroomBoardPresentationState>();
        studentConnection.On<ClassroomBoardPresentationState>("classroom.board.presentation.updated", value => updates.Writer.TryWrite(value));

        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            const string fen = "rnbqkbnr/ppppppp1/8/7p/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 2";
            var changed = await teacherConnection.InvokeAsync<ClassroomBoardPresentationState>(
                "SetClassroomBoardPresentation",
                session.Id,
                fen,
                "1... h5",
                3L,
                "h7",
                "h5");
            Assert.True(changed.Active);
            Assert.Equal(fen, changed.Fen);

            var received = await updates.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(received.Active);
            Assert.Equal("h7", received.LastMoveFrom);
            Assert.Equal("h5", received.LastMoveTo);

            var recovered = await studentConnection.InvokeAsync<ClassroomBoardPresentationState?>("GetClassroomBoardPresentation", session.Id);
            Assert.NotNull(recovered);
            Assert.Equal(fen, recovered.Fen);
            await Assert.ThrowsAsync<HubException>(() => studentConnection.InvokeAsync("SetClassroomBoardPresentation", session.Id, fen, null, 1L, null, null));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync<ClassroomBoardPresentationState?>("GetClassroomBoardPresentation", session.Id));

            var cleared = await teacherConnection.InvokeAsync<ClassroomBoardPresentationState>("ClearClassroomBoardPresentation", session.Id);
            Assert.False(cleared.Active);
            var clearEvent = await updates.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(clearEvent.Active);
            Assert.Null(await studentConnection.InvokeAsync<ClassroomBoardPresentationState?>("GetClassroomBoardPresentation", session.Id));
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task OpenClassroom_DeliversPersistedMessageToStudentAndTeacherAndRejectsOutsider()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var fixture = await SeedOpenedClassroomAsync(factory);
        var (teacher, student, outsider, session) = fixture;

        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(SystemRole.Player, outsider.Id));
        var teacherEvent = ReceiveMessage(teacherConnection);
        var studentEvent = ReceiveMessage(studentConnection);

        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync("JoinClassroom", session.Id));

            using var send = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{session.Id}/messages")
            {
                Content = JsonContent.Create(new SendClassroomMessageRequest("  Mensaje simultáneo.  "))
            };
            send.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            var sent = await client.SendAsync(send);
            Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
            var persisted = await sent.Content.ReadFromJsonAsync<ClassroomMessageDto>();
            Assert.NotNull(persisted);

            var messages = await Task.WhenAll(teacherEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)), studentEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.All(messages, envelope =>
            {
                Assert.Equal("classroom.message", envelope.EventName);
                Assert.Equal(1, envelope.Version);
                Assert.Equal($"classroom:{session.Id:N}:message:{persisted!.Id:N}", envelope.EventId);
                Assert.Equal(persisted.Id, envelope.Payload.Id);
                Assert.Equal(student.Id, envelope.Payload.SenderUserId);
                Assert.Equal("Mensaje simultáneo.", envelope.Payload.Body);
            });
            Assert.Equal(messages[0].EventId, messages[1].EventId);

            using var verificationScope = factory.Services.CreateScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.ClassroomMessages.Where(item => item.Id == persisted.Id && item.ClassroomSessionId == session.Id).ToArrayAsync());
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ClassroomMessages_AreIsolatedAcrossConcurrentSessions()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var first = await SeedOpenedClassroomAsync(factory);
        var second = await SeedOpenedClassroomAsync(factory);

        await using var firstTeacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, first.Teacher.Id));
        await using var secondTeacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, second.Teacher.Id));
        var firstTeacherEvents = ReceiveMessages(firstTeacherConnection);
        var secondTeacherEvents = ReceiveMessages(secondTeacherConnection);

        await Task.WhenAll(firstTeacherConnection.StartAsync(), secondTeacherConnection.StartAsync());
        try
        {
            await Task.WhenAll(
                firstTeacherConnection.InvokeAsync("JoinClassroom", first.Session.Id),
                secondTeacherConnection.InvokeAsync("JoinClassroom", second.Session.Id));

            var firstMessage = await SendMessageAsync(client, first.Session.Id, first.Student.Id, "Mensaje exclusivo del aula A.");
            var secondMessage = await SendMessageAsync(client, second.Session.Id, second.Student.Id, "Mensaje exclusivo del aula B.");

            var receivedByFirstTeacher = await ReadEventAsync(firstTeacherEvents.Reader);
            var receivedBySecondTeacher = await ReadEventAsync(secondTeacherEvents.Reader);
            Assert.Equal(firstMessage.Id, receivedByFirstTeacher.Payload.Id);
            Assert.Equal(first.Session.Id, receivedByFirstTeacher.Payload.ClassroomSessionId);
            Assert.Equal(secondMessage.Id, receivedBySecondTeacher.Payload.Id);
            Assert.Equal(second.Session.Id, receivedBySecondTeacher.Payload.ClassroomSessionId);
            Assert.False(firstTeacherEvents.Reader.TryRead(out _));
            Assert.False(secondTeacherEvents.Reader.TryRead(out _));

            var firstHistory = await GetStudentHistoryAsync(client, first.Session.Id, first.Student.Id);
            var secondHistory = await GetStudentHistoryAsync(client, second.Session.Id, second.Student.Id);
            Assert.Collection(firstHistory, message =>
            {
                Assert.Equal(firstMessage.Id, message.Id);
                Assert.Equal(first.Session.Id, message.ClassroomSessionId);
            });
            Assert.Collection(secondHistory, message =>
            {
                Assert.Equal(secondMessage.Id, message.Id);
                Assert.Equal(second.Session.Id, message.ClassroomSessionId);
            });

            using var firstStudentReadsSecondSession = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{second.Session.Id}/messages");
            firstStudentReadsSecondSession.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, first.Student.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(firstStudentReadsSecondSession)).StatusCode);

            using var firstTeacherReadsSecondSession = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/teaching/sessions/{second.Session.Id}/messages");
            firstTeacherReadsSecondSession.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, first.Teacher.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(firstTeacherReadsSecondSession)).StatusCode);

            using var verificationScope = factory.Services.CreateScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Single(await verificationDb.ClassroomMessages.Where(item => item.ClassroomSessionId == first.Session.Id && item.Id == firstMessage.Id).ToArrayAsync());
            Assert.Single(await verificationDb.ClassroomMessages.Where(item => item.ClassroomSessionId == second.Session.Id && item.Id == secondMessage.Id).ToArrayAsync());
        }
        finally
        {
            await Task.WhenAll(firstTeacherConnection.StopAsync(), secondTeacherConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ClassroomChatAttachments_AreValidatedBoundToTheSenderAndRestrictedToSessionMembers()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var first = await SeedOpenedClassroomAsync(factory);
        var second = await SeedOpenedClassroomAsync(factory);
        var png = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10, 1, 2, 3, 4 };
        var sessionStoragePath = Path.Combine(
            factory.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath,
            "App_Data",
            "classroom-chat-attachments",
            first.Session.Id.ToString("N"));

        try
        {
            var uploaded = await UploadChatAttachmentAsync(client, first.Session.Id, first.Student.Id, png, "image/png", "posición inicial.png");
            Assert.StartsWith($"{first.Session.Id:N}/{first.Student.Id:N}/", uploaded.Key, StringComparison.Ordinal);
            Assert.Equal("posición inicial.png", uploaded.FileName);
            Assert.Equal("image/png", uploaded.ContentType);

            using var send = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{first.Session.Id}/messages")
            {
                Content = JsonContent.Create(new SendClassroomMessageRequest(string.Empty, Guid.NewGuid(), uploaded.Key, uploaded.FileName, uploaded.ContentType))
            };
            send.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, first.Student.Id));
            var sentResponse = await client.SendAsync(send);
            Assert.Equal(HttpStatusCode.OK, sentResponse.StatusCode);
            var sent = await sentResponse.Content.ReadFromJsonAsync<ClassroomMessageDto>();
            Assert.NotNull(sent);
            Assert.Equal(uploaded.Key, sent.AttachmentKey);
            Assert.Equal(uploaded.FileName, sent.AttachmentFileName);
            Assert.Equal(uploaded.ContentType, sent.AttachmentContentType);

            using var teacherDownload = new HttpRequestMessage(
                HttpMethod.Get,
                $"/api/v1/classroom-sessions/{first.Session.Id}/chat-attachments?key={Uri.EscapeDataString(uploaded.Key)}&fileName={Uri.EscapeDataString("../../posición inicial.png")}");
            teacherDownload.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, first.Teacher.Id));
            var teacherDownloadResponse = await client.SendAsync(teacherDownload);
            Assert.Equal(HttpStatusCode.OK, teacherDownloadResponse.StatusCode);
            Assert.Equal("image/png", teacherDownloadResponse.Content.Headers.ContentType?.MediaType);
            Assert.Equal(png, await teacherDownloadResponse.Content.ReadAsByteArrayAsync());
            Assert.DoesNotContain("..", teacherDownloadResponse.Content.Headers.ContentDisposition?.FileNameStar ?? teacherDownloadResponse.Content.Headers.ContentDisposition?.FileName ?? string.Empty, StringComparison.Ordinal);

            using var outsiderDownload = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/classroom-sessions/{first.Session.Id}/chat-attachments?key={Uri.EscapeDataString(uploaded.Key)}&fileName={Uri.EscapeDataString(uploaded.FileName)}");
            outsiderDownload.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, first.Outsider.Id));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(outsiderDownload)).StatusCode);

            using var otherClassroomDownload = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/classroom-sessions/{second.Session.Id}/chat-attachments?key={Uri.EscapeDataString(uploaded.Key)}&fileName={Uri.EscapeDataString(uploaded.FileName)}");
            otherClassroomDownload.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, second.Student.Id));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(otherClassroomDownload)).StatusCode);

            using var teacherSpoofsStudentAttachment = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{first.Session.Id}/messages")
            {
                Content = JsonContent.Create(new SendClassroomMessageRequest("No debe asociarse.", Guid.NewGuid(), uploaded.Key, uploaded.FileName, uploaded.ContentType))
            };
            teacherSpoofsStudentAttachment.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, first.Teacher.Id));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(teacherSpoofsStudentAttachment)).StatusCode);

            using var senderSpoofsMetadata = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{first.Session.Id}/messages")
            {
                Content = JsonContent.Create(new SendClassroomMessageRequest("Metadatos falsos.", Guid.NewGuid(), uploaded.Key, "documento.pdf", "application/pdf"))
            };
            senderSpoofsMetadata.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, first.Student.Id));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(senderSpoofsMetadata)).StatusCode);

            using var invalidForm = new MultipartFormDataContent();
            using var invalidFile = new ByteArrayContent("contenido que no es una imagen"u8.ToArray());
            invalidFile.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            invalidForm.Add(invalidFile, "file", "falso.png");
            using var invalidUpload = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classroom-sessions/{first.Session.Id}/chat-attachments") { Content = invalidForm };
            invalidUpload.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, first.Student.Id));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidUpload)).StatusCode);

            using var oversizedForm = new MultipartFormDataContent();
            using var oversizedFile = new ByteArrayContent(new byte[(5 * 1024 * 1024) + 1]);
            oversizedFile.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            oversizedForm.Add(oversizedFile, "file", "demasiado-grande.png");
            using var oversizedUpload = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classroom-sessions/{first.Session.Id}/chat-attachments") { Content = oversizedForm };
            oversizedUpload.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, first.Student.Id));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(oversizedUpload)).StatusCode);

            using var verificationScope = factory.Services.CreateScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var persisted = await verificationDb.ClassroomMessages.SingleAsync(message => message.Id == sent!.Id);
            Assert.Equal(first.Session.Id, persisted.ClassroomSessionId);
            Assert.Equal(first.Student.Id, persisted.SenderUserId);
            Assert.Equal(uploaded.Key, persisted.AttachmentKey);
        }
        finally
        {
            if (Directory.Exists(sessionStoragePath)) Directory.Delete(sessionStoragePath, recursive: true);
        }
    }

    [Fact]
    public async Task ClassroomHub_RefusesAnAssignedTeacherWhoseDurableRoleWasRemovedAfterConnecting()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var owner = UserAccount.Create($"classroom-role-owner-{Guid.NewGuid():N}@local.test", "Propietario de prueba", now);
        owner.AddRole(SystemRole.AcademyOwner, now);
        var teacher = UserAccount.Create($"classroom-role-teacher-{Guid.NewGuid():N}@local.test", "Docente de prueba", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var academy = Academy.Create($"CLASSROOM-ROLE-{Guid.NewGuid():N}", "Academia de prueba", null, owner.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, "CLASSROOM-ROLE-COURSE", "Curso de prueba", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta de prueba", null, now.AddDays(-1), now.AddDays(1), 0m, 1, 10, null);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddHours(-1), now.AddHours(1), "meet.jit.si");
        session.Open();
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(owner, teacher);
            db.Academies.Add(academy);
            db.AcademyCourses.Add(course);
            db.CourseOfferings.Add(offering);
            db.ClassroomSessions.Add(session);
            await db.SaveChangesAsync();
        }
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await teacherConnection.StartAsync();
        try
        {
            using (var revocation = factory.Services.CreateScope())
            {
                var db = revocation.ServiceProvider.GetRequiredService<ChessDbContext>();
                db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == teacher.Id && item.Role == SystemRole.Teacher).ToArrayAsync());
                await db.SaveChangesAsync();
            }

            await Assert.ThrowsAsync<HubException>(() => teacherConnection.InvokeAsync("JoinClassroom", session.Id));
            using var recording = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings");
            recording.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(recording)).StatusCode);
        }
        finally
        {
            await teacherConnection.StopAsync();
        }
    }

    [Fact]
    public async Task ClassroomHub_AllowsTheDurableAcademyOwnerAndAdministratorButRejectsAnOutsider()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        var (owner, _, outsider, session) = await SeedOpenedClassroomAsync(factory);
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"classroom-hub-admin-{Guid.NewGuid():N}@local.test", "Administradora de aula", now);
        administrator.AddRole(SystemRole.Administrator, now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            // The academy owner remains valid even if they are not the assigned teacher.
            db.UserRoles.RemoveRange(await db.UserRoles.Where(item => item.UserId == owner.Id && item.Role == SystemRole.Teacher).ToArrayAsync());
            db.Users.Add(administrator);
            await db.SaveChangesAsync();
        }

        await using var ownerConnection = CreateConnection(factory, CreateToken(SystemRole.AcademyOwner, owner.Id));
        await using var administratorConnection = CreateConnection(factory, CreateToken(SystemRole.Administrator, administrator.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(SystemRole.Player, outsider.Id));
        await Task.WhenAll(ownerConnection.StartAsync(), administratorConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(ownerConnection.InvokeAsync("JoinClassroom", session.Id), administratorConnection.InvokeAsync("JoinClassroom", session.Id));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync("JoinClassroom", session.Id));
        }
        finally
        {
            await Task.WhenAll(ownerConnection.StopAsync(), administratorConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task AdministrativeClassroomChat_AllowsOwnerAndAdministratorButHidesItFromAnOutsider()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (owner, _, outsider, session) = await SeedOpenedClassroomAsync(factory);
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"classroom-chat-admin-{Guid.NewGuid():N}@local.test", "Administradora de chat", now);
        administrator.AddRole(SystemRole.Administrator, now);
        outsider.AddRole(SystemRole.AcademyOwner, now);
        var foreignAcademy = Academy.Create($"CHAT-FOREIGN-{Guid.NewGuid():N}", "Academia ajena de chat", null, outsider.Id, null, null, null, null, null, now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.Academies.Add(foreignAcademy);
            await db.SaveChangesAsync();
        }

        var route = $"/api/v1/admin/academies/{session.AcademyId}/offerings/{session.OfferingId}/classroom-sessions/{session.Id}/messages";
        using (var ownerWrite = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("  Mensaje de administración.  "))
        })
        {
            ownerWrite.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, owner.Id));
            var response = await client.SendAsync(ownerWrite);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var message = await response.Content.ReadFromJsonAsync<ClassroomMessageDto>();
            Assert.NotNull(message);
            Assert.Equal(owner.Id, message!.SenderUserId);
            Assert.Equal("Mensaje de administración.", message.Body);
        }

        using (var administratorRead = new HttpRequestMessage(HttpMethod.Get, route))
        {
            administratorRead.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
            var response = await client.SendAsync(administratorRead);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var history = await response.Content.ReadFromJsonAsync<ClassroomMessageDto[]>();
            Assert.Single(history ?? []);
            Assert.Equal(owner.Id, history![0].SenderUserId);
        }

        using (var outsiderRead = new HttpRequestMessage(HttpMethod.Get, route))
        {
            outsiderRead.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, outsider.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(outsiderRead)).StatusCode);
        }

        using (var outsiderWrite = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest("No autorizado."))
        })
        {
            outsiderWrite.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.AcademyOwner, outsider.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(outsiderWrite)).StatusCode);
        }

        using var verification = factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(await verificationDb.ClassroomMessages.Where(item => item.ClassroomSessionId == session.Id).ToArrayAsync());
        Assert.Contains(await verificationDb.AuditEvents.AsNoTracking().Where(item => item.ActorUserId == outsider.Id).ToArrayAsync(), item => item.Method == "POST" && item.Route == route && item.StatusCode == StatusCodes.Status404NotFound);
        var realtime = factory.Services.GetRequiredService<RecordingClassroomRealtimePublisher>();
        Assert.Single(realtime.Messages);
    }

    [Fact]
    public async Task RemovingTeacherRole_EvictsTheAlreadySubscribedConnectionFromClassroomEvents()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        var now = DateTimeOffset.UtcNow;
        var administrator = UserAccount.Create($"realtime-role-admin-{Guid.NewGuid():N}@local.test", "Administradora realtime", now);
        administrator.AddRole(SystemRole.Administrator, now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            await db.SaveChangesAsync();
        }

        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        var teacherEvent = ReceiveMessage(teacherConnection);
        var studentEvent = ReceiveMessage(studentConnection);
        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            using (var revoke = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{teacher.Id}/roles")
            {
                Content = JsonContent.Create(new UpdateUserRolesRequest([SystemRole.Player.ToString()]))
            })
            {
                revoke.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Administrator, administrator.Id));
                Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(revoke)).StatusCode);
            }

            var sent = await SendMessageAsync(client, session.Id, student.Id, "Mensaje posterior a revocación.");
            Assert.Equal(sent.Id, (await studentEvent.Task.WaitAsync(TimeSpan.FromSeconds(10))).Payload.Id);
            await Task.Delay(300);
            Assert.False(teacherEvent.Task.IsCompleted, "A revoked teacher connection must be removed from the classroom group before later delivery.");
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync());
        }
    }

    [Fact]
    public async Task ClassroomReconnect_RecoversOrderedHistoryAndReceivesSubsequentMessage()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        var teacherEvents = ReceiveMessages(teacherConnection);
        var studentEvents = ReceiveMessages(studentConnection);

        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            var first = await SendMessageAsync(client, session.Id, student.Id, "Primero.");
            Assert.Equal(first.Id, (await ReadEventAsync(teacherEvents.Reader)).Payload.Id);
            Assert.Equal(first.Id, (await ReadEventAsync(studentEvents.Reader)).Payload.Id);

            await studentConnection.StopAsync();
            var second = await SendMessageAsync(client, session.Id, student.Id, "Segundo durante la desconexión.");
            Assert.Equal(second.Id, (await ReadEventAsync(teacherEvents.Reader)).Payload.Id);

            await studentConnection.StartAsync();
            await studentConnection.InvokeAsync("JoinClassroom", session.Id);
            using var historyRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/messages");
            historyRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            var historyResponse = await client.SendAsync(historyRequest);
            Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
            var history = await historyResponse.Content.ReadFromJsonAsync<ClassroomMessageDto[]>();
            Assert.Equal([first.Id, second.Id], (history ?? []).Select(item => item.Id).ToArray());

            var third = await SendMessageAsync(client, session.Id, student.Id, "Tercero tras reconectar.");
            var teacherThird = await ReadEventAsync(teacherEvents.Reader);
            var studentThird = await ReadEventAsync(studentEvents.Reader);
            Assert.All(new[] { teacherThird, studentThird }, envelope =>
            {
                Assert.Equal(third.Id, envelope.Payload.Id);
                Assert.Equal($"classroom:{session.Id:N}:message:{third.Id:N}", envelope.EventId);
                Assert.Equal("Tercero tras reconectar.", envelope.Payload.Body);
            });
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync());
        }
    }

    [Fact]
    public async Task OpenClassroom_DeliversPersistedBoardRevisionToTeacherAndEnrolledStudent()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, outsider, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(SystemRole.Player, outsider.Id));
        var teacherEvent = ReceiveBoard(teacherConnection);
        var studentEvent = ReceiveBoard(studentConnection);

        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync("JoinClassroom", session.Id));

            using var moveRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/moves")
            {
                Content = JsonContent.Create(new MakeClassroomBoardMoveRequest("e2", "e4", null, 0))
            };
            moveRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            var moved = await client.SendAsync(moveRequest);
            Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
            var persisted = await moved.Content.ReadFromJsonAsync<ClassroomBoardDto>();
            Assert.NotNull(persisted);

            var boards = await Task.WhenAll(teacherEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)), studentEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.All(boards, envelope =>
            {
                Assert.Equal("classroom.board.updated", envelope.EventName);
                Assert.Equal(1, envelope.Version);
                Assert.Equal($"classroom:{session.Id:N}:board:1", envelope.EventId);
                Assert.Equal(session.Id, envelope.Payload.ClassroomSessionId);
                Assert.Equal(1, envelope.Payload.Revision);
                Assert.Equal(persisted!.Fen, envelope.Payload.Fen);
                Assert.Equal("e2", envelope.Payload.LastMoveFrom);
                Assert.Equal("e4", envelope.Payload.LastMoveTo);
                Assert.Equal("[Event \"Classroom\"]\n[Result \"*\"]\n\n1. e4 *", envelope.Payload.Pgn);
                Assert.Equal(1, envelope.Payload.PgnMainlineMoveCount);
            });

            using var verificationScope = factory.Services.CreateScope();
            var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var stored = await verificationDb.ClassroomSessions.SingleAsync(item => item.Id == session.Id);
            Assert.Equal(persisted!.Fen, stored.CurrentFen);
            Assert.Equal(1, stored.BoardRevision);
            Assert.Equal("e2", stored.LastMoveFrom);
            Assert.Equal("e4", stored.LastMoveTo);
            Assert.Equal(persisted.Pgn, stored.CurrentPgn);
            Assert.Equal(1, stored.PgnMainlineMoveCount);

            using var recoveredTeacherRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/teaching/sessions/{session.Id}/board");
            recoveredTeacherRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            var recoveredTeacherResponse = await client.SendAsync(recoveredTeacherRequest);
            var recoveredTeacher = await recoveredTeacherResponse.Content.ReadFromJsonAsync<ClassroomBoardDto>();
            Assert.Equal(HttpStatusCode.OK, recoveredTeacherResponse.StatusCode);
            Assert.Equal("e2", recoveredTeacher!.LastMoveFrom);
            Assert.Equal("e4", recoveredTeacher.LastMoveTo);
            Assert.Equal(persisted.Pgn, recoveredTeacher.Pgn);

            using var recoveredStudentRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board");
            recoveredStudentRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            var recoveredStudentResponse = await client.SendAsync(recoveredStudentRequest);
            var recoveredStudent = await recoveredStudentResponse.Content.ReadFromJsonAsync<ClassroomBoardDto>();
            Assert.Equal(HttpStatusCode.OK, recoveredStudentResponse.StatusCode);
            Assert.Equal(recoveredTeacher, recoveredStudent);
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task OpenClassroom_ManualSynchronizationPublishesEveryAuthoritativeSnapshotWithoutChangingRevision()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        var teacherEvents = ReceiveBoardSynchronizations(teacherConnection);
        var studentEvents = ReceiveBoardSynchronizations(studentConnection);
        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            async Task<ClassroomBoardSynchronizationDto> SynchronizeAsync()
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/synchronize");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
                var response = await client.SendAsync(request);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                return (await response.Content.ReadFromJsonAsync<ClassroomBoardSynchronizationDto>())!;
            }

            var first = await SynchronizeAsync();
            var second = await SynchronizeAsync();
            Assert.Equal(first.Board.Revision, second.Board.Revision);
            Assert.Equal(first.Board.Fen, second.Board.Fen);
            Assert.NotEqual(first.SynchronizationId, second.SynchronizationId);

            var delivered = new[]
            {
                await teacherEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)),
                await teacherEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)),
                await studentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)),
                await studentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)),
            };
            Assert.All(delivered, envelope =>
            {
                Assert.Equal("classroom.board.synchronized", envelope.EventName);
                Assert.Equal(session.Id, envelope.Payload.Board.ClassroomSessionId);
                Assert.Equal(0, envelope.Payload.Board.Revision);
                Assert.Equal(0, envelope.Payload.Annotations.Revision);
                Assert.Equal($"classroom:{session.Id:N}:board-sync:{envelope.Payload.SynchronizationId:N}", envelope.EventId);
            });
            Assert.Equal(2, delivered.Select(item => item.EventId).Distinct().Count());
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync());
        }
    }

    [Fact]
    public async Task OpenClassroom_LoadsNormalizedFenPersistsItAndBroadcastsTheAuthoritativePosition()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        var teacherEvent = ReceiveBoard(teacherConnection);
        var studentEvent = ReceiveBoard(studentConnection);
        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/board/fen")
            {
                Content = JsonContent.Create(new LoadClassroomBoardFenRequest(" 4k3/8/8/8/8/8/8/4K3   b ", 0))
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));

            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var loaded = await response.Content.ReadFromJsonAsync<ClassroomBoardDto>();
            Assert.NotNull(loaded);
            Assert.Equal("4k3/8/8/8/8/8/8/4K3 b - - 0 1", loaded.Fen);
            Assert.Equal(1, loaded.Revision);
            Assert.Null(loaded.LastMoveFrom);
            Assert.Null(loaded.LastMoveTo);

            var events = await Task.WhenAll(teacherEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)), studentEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.All(events, envelope =>
            {
                Assert.Equal($"classroom:{session.Id:N}:board:1", envelope.EventId);
                Assert.Equal(loaded, envelope.Payload);
            });

            using var scope = factory.Services.CreateScope();
            var stored = await scope.ServiceProvider.GetRequiredService<ChessDbContext>().ClassroomSessions.SingleAsync(item => item.Id == session.Id);
            Assert.Equal(loaded.Fen, stored.CurrentFen);
            Assert.Equal(1, stored.BoardRevision);
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync());
        }
    }

    [Fact]
    public async Task OpenClassroom_RejectsInvalidFenWithoutChangingTheDurableBoard()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, _, _, session) = await SeedOpenedClassroomAsync(factory);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/board/fen")
        {
            Content = JsonContent.Create(new LoadClassroomBoardFenRequest("8/8/8/8/8/8/8/8", 0))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<ChessDbContext>().ClassroomSessions.SingleAsync(item => item.Id == session.Id);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", stored.CurrentFen);
        Assert.Equal(0, stored.BoardRevision);
    }

    [Fact]
    public async Task OpenClassroom_LoadsPgnWithVariationsPersistsSourceAndBroadcastsItToTheStudent()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        var teacherEvent = ReceiveBoard(teacherConnection);
        var studentEvent = ReceiveBoard(studentConnection);
        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync());
        const string pgn = "[Event \"Classroom\"]\n\n1. e4 (1. d4 d5) e5 2. Nf3 *";
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/board/pgn")
            {
                Content = JsonContent.Create(new LoadClassroomBoardPgnRequest(pgn, 0, "1/0"))
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));

            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var loaded = await response.Content.ReadFromJsonAsync<ClassroomBoardDto>();
            Assert.NotNull(loaded);
            Assert.Equal(pgn, loaded.Pgn);
            Assert.Equal(3, loaded.PgnMainlineMoveCount);
            Assert.Equal(1, loaded.PgnVariationCount);
            Assert.Equal("1/0", loaded.PgnSelectedPath);
            Assert.Equal(1, loaded.Revision);
            Assert.Null(loaded.LastMoveFrom);
            Assert.Null(loaded.LastMoveTo);

            var events = await Task.WhenAll(teacherEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)), studentEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.All(events, envelope => Assert.Equal(loaded, envelope.Payload));

            var teacherSelectionEvent = ReceiveBoard(teacherConnection);
            var studentSelectionEvent = ReceiveBoard(studentConnection);
            using var selectRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/board/pgn/selection")
            {
                Content = JsonContent.Create(new SelectClassroomBoardPgnNodeRequest("0/0/0", 1))
            };
            selectRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            var selectResponse = await client.SendAsync(selectRequest);
            Assert.Equal(HttpStatusCode.OK, selectResponse.StatusCode);
            loaded = await selectResponse.Content.ReadFromJsonAsync<ClassroomBoardDto>();
            Assert.NotNull(loaded);
            Assert.Equal("0/0/0", loaded.PgnSelectedPath);
            Assert.Equal(2, loaded.Revision);
            var selectionEvents = await Task.WhenAll(teacherSelectionEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)), studentSelectionEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.All(selectionEvents, envelope => Assert.Equal(loaded, envelope.Payload));

            using var studentRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board");
            studentRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            var studentResponse = await client.SendAsync(studentRequest);
            Assert.Equal(HttpStatusCode.OK, studentResponse.StatusCode);
            Assert.Equal(loaded, await studentResponse.Content.ReadFromJsonAsync<ClassroomBoardDto>());

            using var scope = factory.Services.CreateScope();
            var stored = await scope.ServiceProvider.GetRequiredService<ChessDbContext>().ClassroomSessions.SingleAsync(item => item.Id == session.Id);
            Assert.Equal(pgn, stored.CurrentPgn);
            Assert.Equal(loaded.Fen, stored.CurrentFen);
            Assert.Equal("0/0/0", stored.PgnSelectedPath);
            Assert.Equal(2, stored.BoardRevision);
        }
        finally
        {
            await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync());
        }
    }

    [Fact]
    public async Task OpenClassroom_RejectsAnIllegalPgnVariationWithoutChangingTheDurableBoard()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, _, _, session) = await SeedOpenedClassroomAsync(factory);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/teaching/sessions/{session.Id}/board/pgn")
        {
            Content = JsonContent.Create(new LoadClassroomBoardPgnRequest("1. e4 (1. e5) e5 *", 0))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<ChessDbContext>().ClassroomSessions.SingleAsync(item => item.Id == session.Id);
        Assert.Null(stored.CurrentPgn);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", stored.CurrentFen);
        Assert.Equal(0, stored.BoardRevision);
    }

    [Fact]
    public async Task OpenClassroom_DeliversDurableAnnotationsOnlyToAuthorizedMembers()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, outsider, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        var teacherEvent = ReceiveAnnotations(teacherConnection);
        var studentEvent = ReceiveAnnotations(studentConnection);
        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync());
        try
        {
            await Task.WhenAll(teacherConnection.InvokeAsync("JoinClassroom", session.Id), studentConnection.InvokeAsync("JoinClassroom", session.Id));
            using var create = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/annotations") { Content = JsonContent.Create(new CreateClassroomBoardAnnotationRequest("Arrow", "e2", "e4", "green", 0)) };
            create.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            var response = await client.SendAsync(create);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var persisted = await response.Content.ReadFromJsonAsync<ClassroomBoardAnnotationsDto>();
            Assert.NotNull(persisted);
            Assert.Single(persisted!.Annotations);

            var delivered = await Task.WhenAll(teacherEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)), studentEvent.Task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.All(delivered, envelope => { Assert.Equal("classroom.board.annotations.updated", envelope.EventName); Assert.Equal($"classroom:{session.Id:N}:annotations:1", envelope.EventId); Assert.Equal(1, envelope.Payload.Revision); Assert.Single(envelope.Payload.Annotations); });

            using var studentRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board/annotations");
            studentRead.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(studentRead)).StatusCode);
            using var outsiderRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board/annotations");
            outsiderRead.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, outsider.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(outsiderRead)).StatusCode);

            using var outsiderDelete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/teaching/sessions/{session.Id}/board/annotations/{persisted.Annotations.Single().Id}?expectedRevision=1");
            outsiderDelete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, outsider.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(outsiderDelete)).StatusCode);

            var teacherDeletion = ReceiveAnnotations(teacherConnection);
            var studentDeletion = ReceiveAnnotations(studentConnection);
            using var delete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/teaching/sessions/{session.Id}/board/annotations/{persisted.Annotations.Single().Id}?expectedRevision=1");
            delete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            var deleted = await client.SendAsync(delete);
            Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
            var cleared = await deleted.Content.ReadFromJsonAsync<ClassroomBoardAnnotationsDto>();
            Assert.NotNull(cleared);
            Assert.Equal(2, cleared!.Revision);
            Assert.Empty(cleared.Annotations);
            var deleteEvents = await Task.WhenAll(teacherDeletion.Task.WaitAsync(TimeSpan.FromSeconds(10)), studentDeletion.Task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.All(deleteEvents, envelope => { Assert.Equal($"classroom:{session.Id:N}:annotations:2", envelope.EventId); Assert.Equal(2, envelope.Payload.Revision); Assert.Empty(envelope.Payload.Annotations); });
        }
        finally { await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync()); }
    }

    [Fact]
    public async Task OpenClassroom_AppliesLegacyAnnotationToggleReplacementAndGoldPreservation()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        var teacherToken = CreateToken(SystemRole.Teacher, teacher.Id);

        async Task<ClassroomBoardAnnotationsDto> PostAsync(string kind, string from, string? to, string color, long revision)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/board/annotations")
            {
                Content = JsonContent.Create(new CreateClassroomBoardAnnotationRequest(kind, from, to, color, revision))
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", teacherToken);
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<ClassroomBoardAnnotationsDto>())!;
        }

        var red = await PostAsync("Arrow", "d4", "e5", "red", 0);
        Assert.Single(red.Annotations);
        var removed = await PostAsync("Arrow", "d4", "e5", "red", 1);
        Assert.Empty(removed.Annotations);
        var green = await PostAsync("Arrow", "d4", "e5", "green", 2);
        Assert.Equal("green", Assert.Single(green.Annotations).Color);
        var replaced = await PostAsync("Arrow", "d4", "e5", "blue", 3);
        Assert.Equal("blue", Assert.Single(replaced.Annotations).Color);
        var withGold = await PostAsync("Square", "f6", null, "gold", 4);
        Assert.Equal(2, withGold.Annotations.Count);

        using var clear = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/teaching/sessions/{session.Id}/board/annotations?expectedRevision=5");
        clear.Headers.Authorization = new AuthenticationHeaderValue("Bearer", teacherToken);
        var clearResponse = await client.SendAsync(clear);
        Assert.Equal(HttpStatusCode.OK, clearResponse.StatusCode);
        var preserved = await clearResponse.Content.ReadFromJsonAsync<ClassroomBoardAnnotationsDto>();
        Assert.NotNull(preserved);
        var gold = Assert.Single(preserved!.Annotations);
        Assert.Equal("gold", gold.Color);
        Assert.Equal("f6", gold.FromSquare);

        using var studentRead = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{session.Id}/board/annotations");
        studentRead.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, student.Id));
        var studentResponse = await client.SendAsync(studentRead);
        Assert.Equal(HttpStatusCode.OK, studentResponse.StatusCode);
        var studentSnapshot = await studentResponse.Content.ReadFromJsonAsync<ClassroomBoardAnnotationsDto>();
        Assert.NotNull(studentSnapshot);
        Assert.Equal(preserved.ClassroomSessionId, studentSnapshot!.ClassroomSessionId);
        Assert.Equal(preserved.Revision, studentSnapshot.Revision);
        var studentGold = Assert.Single(studentSnapshot.Annotations);
        Assert.Equal(gold.Id, studentGold.Id);
        Assert.Equal(gold.Kind, studentGold.Kind);
        Assert.Equal(gold.FromSquare, studentGold.FromSquare);
        Assert.Equal(gold.Color, studentGold.Color);
    }

    [Fact]
    public async Task OpenClassroom_DeliversPersistedRecordingStateOnlyToTheAuthorizedOperator()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: false);
        using var client = factory.CreateClient();
        var (teacher, student, _, session) = await SeedOpenedClassroomAsync(factory);
        await using var teacherConnection = CreateConnection(factory, CreateToken(SystemRole.Teacher, teacher.Id));
        await using var studentConnection = CreateConnection(factory, CreateToken(SystemRole.Player, student.Id));
        var events = ReceiveRecordings(teacherConnection);
        await Task.WhenAll(teacherConnection.StartAsync(), studentConnection.StartAsync());
        try
        {
            await teacherConnection.InvokeAsync("JoinRecording", session.Id);
            await Assert.ThrowsAsync<HubException>(() => studentConnection.InvokeAsync("JoinRecording", session.Id));

            using var start = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings");
            start.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            var startedResponse = await client.SendAsync(start);
            Assert.Equal(HttpStatusCode.OK, startedResponse.StatusCode);
            var started = await startedResponse.Content.ReadFromJsonAsync<ClassroomRecordingDto>();
            Assert.NotNull(started);
            var startedEvent = await ReadRecordingAsync(events.Reader);
            Assert.Equal("classroom.recording.updated", startedEvent.EventName);
            Assert.Equal($"classroom:{session.Id:N}:recording:{started!.Id:N}:Recording:0", startedEvent.EventId);
            Assert.Equal(started.Id, startedEvent.Payload.Id);
            Assert.Equal("Recording", startedEvent.Payload.Status);

            using var append = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/classrooms/{session.Id}/recordings/{started.Id}/fragments/0") { Content = new ByteArrayContent([0x1A, 0x45, 0xDF, 0xA3]) };
            append.Content.Headers.ContentType = new MediaTypeHeaderValue("video/webm");
            append.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(append)).StatusCode);

            using var complete = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classrooms/{session.Id}/recordings/{started.Id}/complete");
            complete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Teacher, teacher.Id));
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(complete)).StatusCode);
            var completedEvent = await ReadRecordingAsync(events.Reader);
            Assert.Equal($"classroom:{session.Id:N}:recording:{started.Id:N}:Completed:1", completedEvent.EventId);
            Assert.Equal("Completed", completedEvent.Payload.Status);
            Assert.Equal(1, completedEvent.Payload.FragmentCount);
        }
        finally { await Task.WhenAll(teacherConnection.StopAsync(), studentConnection.StopAsync()); }
    }

    private static TaskCompletionSource<RealtimeEventEnvelope<ClassroomMessageDto>> ReceiveMessage(HubConnection connection)
    {
        var received = new TaskCompletionSource<RealtimeEventEnvelope<ClassroomMessageDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<RealtimeEventEnvelope<ClassroomMessageDto>>("classroom.message", message => received.TrySetResult(message));
        return received;
    }

    private static TaskCompletionSource<RealtimeEventEnvelope<ClassroomBoardDto>> ReceiveBoard(HubConnection connection)
    {
        var received = new TaskCompletionSource<RealtimeEventEnvelope<ClassroomBoardDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<RealtimeEventEnvelope<ClassroomBoardDto>>("classroom.board.updated", board => received.TrySetResult(board));
        return received;
    }

    private static TaskCompletionSource<RealtimeEventEnvelope<ClassroomBoardAnnotationsDto>> ReceiveAnnotations(HubConnection connection)
    {
        var received = new TaskCompletionSource<RealtimeEventEnvelope<ClassroomBoardAnnotationsDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<RealtimeEventEnvelope<ClassroomBoardAnnotationsDto>>("classroom.board.annotations.updated", annotations => received.TrySetResult(annotations));
        return received;
    }

    private static Channel<RealtimeEventEnvelope<ClassroomBoardSynchronizationDto>> ReceiveBoardSynchronizations(HubConnection connection)
    {
        var synchronizations = Channel.CreateUnbounded<RealtimeEventEnvelope<ClassroomBoardSynchronizationDto>>();
        connection.On<RealtimeEventEnvelope<ClassroomBoardSynchronizationDto>>("classroom.board.synchronized", synchronization => synchronizations.Writer.TryWrite(synchronization));
        return synchronizations;
    }

    private static Channel<RealtimeEventEnvelope<ClassroomRecordingDto>> ReceiveRecordings(HubConnection connection)
    {
        var recordings = Channel.CreateUnbounded<RealtimeEventEnvelope<ClassroomRecordingDto>>();
        connection.On<RealtimeEventEnvelope<ClassroomRecordingDto>>("classroom.recording.updated", recording => recordings.Writer.TryWrite(recording));
        return recordings;
    }

    private static Channel<RealtimeEventEnvelope<ClassroomMessageDto>> ReceiveMessages(HubConnection connection)
    {
        var messages = Channel.CreateUnbounded<RealtimeEventEnvelope<ClassroomMessageDto>>();
        connection.On<RealtimeEventEnvelope<ClassroomMessageDto>>("classroom.message", message => messages.Writer.TryWrite(message));
        return messages;
    }

    private static Channel<ClassroomParticipantPresenceChanged> ReceivePresence(HubConnection connection)
    {
        var events = Channel.CreateUnbounded<ClassroomParticipantPresenceChanged>();
        connection.On<ClassroomParticipantPresenceChanged>("classroom.participant.presence.updated", change => events.Writer.TryWrite(change));
        return events;
    }

    private static async Task<RealtimeEventEnvelope<ClassroomMessageDto>> ReadEventAsync(ChannelReader<RealtimeEventEnvelope<ClassroomMessageDto>> messages) =>
        await messages.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

    private static async Task<RealtimeEventEnvelope<ClassroomRecordingDto>> ReadRecordingAsync(ChannelReader<RealtimeEventEnvelope<ClassroomRecordingDto>> recordings) =>
        await recordings.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

    private static async Task<ClassroomParticipantPresenceChanged> ReadPresenceAsync(ChannelReader<ClassroomParticipantPresenceChanged> events) =>
        await events.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

    private static async Task<ClassroomMessageDto> SendMessageAsync(HttpClient client, Guid sessionId, Guid studentId, string body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/learning/classroom-sessions/{sessionId}/messages")
        {
            Content = JsonContent.Create(new SendClassroomMessageRequest(body))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, studentId));
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ClassroomMessageDto>())!;
    }

    private static async Task<ClassroomMessageDto[]> GetStudentHistoryAsync(HttpClient client, Guid sessionId, Guid studentId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/learning/classroom-sessions/{sessionId}/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, studentId));
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ClassroomMessageDto[]>())!;
    }

    private static async Task<ManagedClassroomChatAttachmentDto> UploadChatAttachmentAsync(HttpClient client, Guid sessionId, Guid actorId, byte[] bytes, string contentType, string fileName)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/classroom-sessions/{sessionId}/chat-attachments") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(SystemRole.Player, actorId));
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ManagedClassroomChatAttachmentDto>())!;
    }

    private static async Task<ClassroomFixture> SeedOpenedClassroomAsync(PublicApiFactory factory)
    {
        var now = DateTimeOffset.UtcNow;
        var teacher = UserAccount.Create($"teacher-live-{Guid.NewGuid():N}@local.test", "Docente en vivo", now);
        teacher.AddRole(SystemRole.Teacher, now);
        var student = UserAccount.Create($"student-live-{Guid.NewGuid():N}@local.test", "Alumno en vivo", now);
        var outsider = UserAccount.Create($"outsider-live-{Guid.NewGuid():N}@local.test", "Tercero en vivo", now);
        var academy = Academy.Create($"LIVE-{Guid.NewGuid():N}", "Academia en vivo", null, teacher.Id, null, null, null, null, null, now);
        var course = AcademyCourse.Create(academy.Id, "LIVE-CHAT", "Chat simultáneo", null, now);
        var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta simultánea", null, now.AddDays(-1), now.AddDays(30), 0m, 3, 10, null);
        var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, 3, now);
        var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now.AddHours(-1), now.AddHours(1), "meet.jit.si");
        session.Open();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Users.AddRange(teacher, student, outsider);
        db.Academies.Add(academy);
        db.AcademyCourses.Add(course);
        db.CourseOfferings.Add(offering);
        db.Enrollments.Add(enrollment);
        db.ClassroomSessions.Add(session);
        await db.SaveChangesAsync();
        return new ClassroomFixture(teacher, student, outsider, session);
    }

    private static HubConnection CreateConnection(PublicApiFactory factory, string token) => new HubConnectionBuilder()
        .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/classrooms"), options =>
        {
            options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling;
        })
        .Build();

    private static string CreateToken(SystemRole role, Guid subject)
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

    private sealed record ClassroomFixture(UserAccount Teacher, UserAccount Student, UserAccount Outsider, ClassroomSession Session);
}
