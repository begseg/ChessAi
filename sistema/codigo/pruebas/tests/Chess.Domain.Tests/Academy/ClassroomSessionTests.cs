using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class ClassroomSessionTests
{
    [Fact]
    public void Creates_a_legacy_compatible_jitsi_room_for_an_offering()
    {
        var offeringId = Guid.NewGuid();
        var session = ClassroomSession.Create(Guid.NewGuid(), offeringId, Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");

        Assert.StartsWith($"https://jitsi2.lexonlms.com/XT.Lexon.Session.C_{offeringId:N}_S_", session.MeetingUrl);
        Assert.Equal(ClassroomStatus.Scheduled, session.Status);
    }

    [Fact]
    public void Projects_only_the_room_issued_by_the_configured_jitsi_domain()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");

        Assert.Equal(session.MeetingUrl, session.PublicMeetingUrl("jitsi2.lexonlms.com"));
        Assert.Null(session.PublicMeetingUrl("meet.jit.si"));
    }

    [Fact]
    public void Rejects_a_session_that_ends_before_it_starts()
    {
        var startsAtUtc = DateTimeOffset.UtcNow;
        var error = Assert.Throws<DomainException>(() => ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), startsAtUtc, startsAtUtc, "jitsi2.lexonlms.com"));

        Assert.Equal("classroom.invalid_dates", error.Code);
    }

    [Fact]
    public void Opens_then_closes_in_order()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        session.Open();
        session.Close();
        Assert.Equal(ClassroomStatus.Closed, session.Status);
    }

    [Fact]
    public void Starts_and_ends_a_durable_transmission_only_inside_an_open_classroom()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        var startedAt = DateTimeOffset.UtcNow;
        var endedAt = startedAt.AddMinutes(10);

        Assert.Equal("classroom.transmission_not_open", Assert.Throws<DomainException>(() => session.StartTransmission(startedAt)).Code);
        session.Open();
        session.StartTransmission(startedAt);
        session.StartTransmission(startedAt.AddMinutes(1));

        Assert.True(session.IsTransmissionActive);
        Assert.Equal(startedAt, session.TransmissionStartedAtUtc);
        session.EndTransmission(endedAt);
        session.EndTransmission(endedAt.AddMinutes(1));
        Assert.False(session.IsTransmissionActive);
        Assert.Equal(endedAt, session.TransmissionEndedAtUtc);
    }

    [Fact]
    public void Closing_the_classroom_also_ends_its_active_transmission()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        session.Open();
        session.StartTransmission(DateTimeOffset.UtcNow);

        session.Close();

        Assert.Equal(ClassroomStatus.Closed, session.Status);
        Assert.False(session.IsTransmissionActive);
        Assert.NotNull(session.TransmissionEndedAtUtc);
    }

    [Fact]
    public void ReassignsOnlyActiveClassroomsAndPreservesClosedHistory()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        var teacher = Guid.NewGuid();

        session.AssignTeacher(teacher);
        Assert.Equal(teacher, session.TeacherUserId);

        session.Open();
        session.Close();
        var error = Assert.Throws<DomainException>(() => session.AssignTeacher(Guid.NewGuid()));
        Assert.Equal("classroom.teacher_assignment_locked", error.Code);
    }

    [Fact]
    public void Cancels_only_a_scheduled_session()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");

        session.Cancel();

        Assert.Equal(ClassroomStatus.Cancelled, session.Status);
        Assert.Throws<DomainException>(() => session.Open());
    }

    [Fact]
    public void Board_annotations_require_the_current_revision_and_allow_only_safe_shapes()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        var annotation = ClassroomBoardAnnotation.Create(session.Id, Guid.NewGuid(), "Arrow", "e2", "e4", "Green", DateTimeOffset.UtcNow);

        session.ApplyAnnotationChange(0);

        Assert.Equal(ClassroomBoardAnnotationKind.Arrow, annotation.Kind);
        Assert.Equal("green", annotation.Color);
        Assert.Equal("gold", ClassroomBoardAnnotation.Create(session.Id, Guid.NewGuid(), "Square", "d4", null, "Gold", DateTimeOffset.UtcNow).Color);
        Assert.Equal(1, session.AnnotationRevision);
        Assert.Equal("classroom.annotation_conflict", Assert.Throws<DomainException>(() => session.ApplyAnnotationChange(0)).Code);
        Assert.Equal("classroom.annotation_invalid_arrow", Assert.Throws<DomainException>(() => ClassroomBoardAnnotation.Create(session.Id, Guid.NewGuid(), "Arrow", "e2", "e2", "yellow", DateTimeOffset.UtcNow)).Code);
        Assert.Equal("classroom.annotation_invalid_square", Assert.Throws<DomainException>(() => ClassroomBoardAnnotation.Create(session.Id, Guid.NewGuid(), "Square", "z9", null, "yellow", DateTimeOffset.UtcNow)).Code);
    }

    [Fact]
    public void Board_move_persists_normalized_origin_destination_and_revision()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");

        session.ApplyBoardMove(0, "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1", "E2", "E4", "e4");

        Assert.Equal("e2", session.LastMoveFrom);
        Assert.Equal("e4", session.LastMoveTo);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", session.PgnInitialFen);
        Assert.Equal("[Event \"Classroom\"]\n[Result \"*\"]\n\n1. e4 *", session.CurrentPgn);
        Assert.Equal(1, session.PgnMainlineMoveCount);
        Assert.Equal(1, session.BoardRevision);
        Assert.Equal("classroom.board_conflict", Assert.Throws<DomainException>(() => session.ApplyBoardMove(0, session.CurrentFen, "d7", "d5", "d5")).Code);
        Assert.Equal("classroom.invalid_board_move", Assert.Throws<DomainException>(() => session.ApplyBoardMove(1, session.CurrentFen, "e4", "e4", "e5")).Code);
    }

    [Fact]
    public void Board_moves_extend_the_durable_classroom_pgn_without_losing_loaded_variations()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        const string initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        const string afterE5 = "rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq e6 0 2";
        const string afterNf3 = "rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R b KQkq - 1 2";
        session.LoadBoardPgn(0, "[Event \"Classroom\"]\n[Result \"*\"]\n\n1. e4 (1. d4 d5) e5 *", initialFen, afterE5, "0/0", 2, 1);

        session.ApplyBoardMove(1, afterNf3, "g1", "f3", "Nf3");

        Assert.Equal("[Event \"Classroom\"]\n[Result \"*\"]\n\n1. e4 (1. d4 d5) e5 2. Nf3 *", session.CurrentPgn);
        Assert.Equal(initialFen, session.PgnInitialFen);
        Assert.Equal(3, session.PgnMainlineMoveCount);
        Assert.Equal(1, session.PgnVariationCount);
        Assert.Equal("0/0/0", session.PgnSelectedPath);
        Assert.Equal(2, session.BoardRevision);
    }

    [Fact]
    public void First_move_after_a_custom_black_to_move_fen_exports_legacy_setup_headers_and_numbering()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        const string initialFen = "4k3/8/8/8/8/8/8/4K3 b - - 0 7";
        session.LoadBoardFen(0, initialFen);

        session.ApplyBoardMove(1, "8/3k4/8/8/8/8/8/4K3 w - - 1 8", "e8", "d7", "Kd7");

        Assert.Equal($"[Event \"Classroom\"]\n[Result \"*\"]\n[SetUp \"1\"]\n[FEN \"{initialFen}\"]\n\n7... Kd7 *", session.CurrentPgn);
        Assert.Equal(initialFen, session.PgnInitialFen);
        Assert.Equal(1, session.PgnMainlineMoveCount);
    }

    [Fact]
    public void Fen_load_normalizes_legacy_defaults_resets_last_move_and_preserves_on_error()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        session.ApplyBoardMove(0, "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1", "e2", "e4", "e4");

        session.LoadBoardFen(1, "  4k3/8/8/8/8/8/8/4K3   w  ");

        Assert.Equal("4k3/8/8/8/8/8/8/4K3 w - - 0 1", session.CurrentFen);
        Assert.Null(session.LastMoveFrom);
        Assert.Null(session.LastMoveTo);
        Assert.Equal(2, session.BoardRevision);
        var preserved = session.CurrentFen;
        var invalid = Assert.Throws<DomainException>(() => session.LoadBoardFen(2, "8/8/8/8/8/8/8/8"));
        Assert.Equal("classroom.invalid_fen", invalid.Code);
        Assert.Equal(preserved, session.CurrentFen);
        Assert.Equal(2, session.BoardRevision);
    }

    [Fact]
    public void Pgn_load_persists_source_metadata_final_position_and_clears_it_on_a_new_position()
    {
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        const string initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        const string finalFen = "rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq e6 0 2";

        session.LoadBoardPgn(0, "[Event \"Classroom\"]\n\n1. e4 (1. d4 d5) e5 *", initialFen, finalFen, "0/0", 2, 1);

        Assert.Equal(finalFen, session.CurrentFen);
        Assert.Contains("1. e4", session.CurrentPgn, StringComparison.Ordinal);
        Assert.Equal(initialFen, session.PgnInitialFen);
        Assert.Equal(2, session.PgnMainlineMoveCount);
        Assert.Equal(1, session.PgnVariationCount);
        Assert.Equal(1, session.BoardRevision);
        Assert.Null(session.LastMoveFrom);
        Assert.Null(session.LastMoveTo);
        Assert.Equal("0/0", session.PgnSelectedPath);

        const string branchFen = "rnbqkbnr/ppp1pppp/8/3p4/3P4/8/PPP1PPPP/RNBQKBNR w KQkq d6 0 2";
        session.SelectBoardPgnNode(1, "1/0", branchFen);
        Assert.Equal(branchFen, session.CurrentFen);
        Assert.Equal("1/0", session.PgnSelectedPath);
        Assert.Equal(2, session.BoardRevision);

        session.LoadBoardFen(2, "4k3/8/8/8/8/8/8/4K3 w - - 0 1");
        Assert.Null(session.CurrentPgn);
        Assert.Null(session.PgnInitialFen);
        Assert.Null(session.PgnSelectedPath);
        Assert.Equal(0, session.PgnMainlineMoveCount);
        Assert.Equal(0, session.PgnVariationCount);
    }

    [Fact]
    public void Classroom_board_colors_are_assigned_independently_toggle_back_and_reset_to_the_teacher()
    {
        var teacher = Guid.NewGuid();
        var whiteStudent = Guid.NewGuid();
        var blackStudent = Guid.NewGuid();
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), teacher, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");

        Assert.Equal("classroom.board_assignment_not_open", Assert.Throws<DomainException>(() => session.AssignBoardColor("white", whiteStudent, 0)).Code);
        session.Open();
        session.AssignBoardColor("white", whiteStudent, 0);
        session.AssignBoardColor("black", blackStudent, 1);

        Assert.Equal(whiteStudent, session.EffectiveWhiteControllerUserId);
        Assert.Equal(blackStudent, session.EffectiveBlackControllerUserId);
        Assert.Equal("classroom.board_color_not_assigned", Assert.Throws<DomainException>(() => session.EnsureCanMoveBoard(teacher)).Code);
        session.EnsureCanMoveBoard(whiteStudent);

        session.AssignBoardColor("white", whiteStudent, 2);
        Assert.Equal(teacher, session.EffectiveWhiteControllerUserId);
        Assert.Equal(blackStudent, session.EffectiveBlackControllerUserId);

        session.AssignBoardToTeacher(3);
        Assert.Equal(teacher, session.EffectiveWhiteControllerUserId);
        Assert.Equal(teacher, session.EffectiveBlackControllerUserId);
        Assert.Equal(4, session.BoardRevision);
    }

    [Fact]
    public void Classroom_board_permission_follows_the_side_to_move_and_is_cleared_when_the_session_closes()
    {
        var teacher = Guid.NewGuid();
        var student = Guid.NewGuid();
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), teacher, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "jitsi2.lexonlms.com");
        session.Open();
        session.AssignBoardColor("black", student, 0);

        session.EnsureCanMoveBoard(teacher);
        session.ApplyBoardMove(1, "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1", "e2", "e4", "e4");
        session.EnsureCanMoveBoard(student);
        Assert.Equal("classroom.board_color_not_assigned", Assert.Throws<DomainException>(() => session.EnsureCanMoveBoard(teacher)).Code);

        session.Close();
        Assert.Equal(teacher, session.EffectiveWhiteControllerUserId);
        Assert.Equal(teacher, session.EffectiveBlackControllerUserId);
    }
}
