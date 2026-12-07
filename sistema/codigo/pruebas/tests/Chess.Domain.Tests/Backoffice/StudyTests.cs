using Chess.Domain.Backoffice;

namespace Chess.Domain.Tests.Backoffice;

public sealed class StudyTests
{
    [Fact]
    public void Update_ChangesVisibilityAndPublicationStatus()
    {
        var study = Study.Create(Guid.NewGuid(), "Ataque", "Inicial", StudyVisibility.Private, PublicationStatus.Draft, DateTimeOffset.UtcNow);

        study.Update("Ataque de rey", "Publicado", StudyVisibility.Public, PublicationStatus.Active);

        Assert.Equal("Ataque de rey", study.Title);
        Assert.Equal(StudyVisibility.Public, study.Visibility);
        Assert.Equal(PublicationStatus.Active, study.Status);
    }

    [Fact]
    public void ChapterUpdate_NormalizesOrientationAndReplacesEditableContent()
    {
        var chapter = StudyChapter.Create(
            Guid.NewGuid(),
            "Inicial",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "*",
            "WHITE",
            0);

        chapter.Update(
            "Posición editada",
            "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1",
            "1. e4",
            "Black",
            1);

        Assert.Equal("Posición editada", chapter.Name);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1", chapter.Fen);
        Assert.Equal("1. e4", chapter.Pgn);
        Assert.Equal("black", chapter.Orientation);
        Assert.Equal(1, chapter.SortOrder);
    }

    [Fact]
    public void ChapterCreate_AcceptsThePgnUnfinishedGameMarker()
    {
        var chapter = StudyChapter.Create(
            Guid.NewGuid(),
            "Inicial",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "*",
            "white",
            0);

        Assert.Equal("*", chapter.Pgn);
    }

    [Theory]
    [InlineData("green", 0, "chapter.invalid_orientation")]
    [InlineData("white", -1, "chapter.invalid_order")]
    public void ChapterUpdate_RejectsInvalidOrientationOrOrder(string orientation, int order, string expectedCode)
    {
        var chapter = StudyChapter.Create(
            Guid.NewGuid(),
            "Inicial",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "*",
            "white",
            0);

        var exception = Assert.Throws<Chess.Domain.Common.DomainException>(() => chapter.Update("Capítulo", "fen", "pgn", orientation, order));

        Assert.Equal(expectedCode, exception.Code);
    }
}
