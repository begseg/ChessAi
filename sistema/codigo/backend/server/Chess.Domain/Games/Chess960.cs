using Chess.Domain.Common;

namespace Chess.Domain.Games;

/// <summary>Deterministic Chess960 starting-position generator and FEN validator.
/// The index mapping is the official Scharnagl numbering (0 through 959).
/// </summary>
public static class Chess960
{
    public const string StandardFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    public static string CreateInitialFen(int index)
    {
        if (index is < 0 or > 959)
            throw new DomainException("game.chess960_index_invalid", "Chess960 positions must have an index from 0 through 959.");

        var files = Enumerable.Repeat(' ', 8).ToArray();
        var evenFiles = new[] { 0, 2, 4, 6 };
        var oddFiles = new[] { 1, 3, 5, 7 };
        files[evenFiles[index % 4]] = 'B';
        index /= 4;
        files[oddFiles[index % 4]] = 'B';
        index /= 4;

        var available = Available(files);
        files[available[index % 6]] = 'Q';
        index /= 6;

        available = Available(files);
        var knightPair = KnightPairs[index % 10];
        files[available[knightPair.Left]] = 'N';
        files[available[knightPair.Right]] = 'N';

        available = Available(files);
        files[available[0]] = 'R';
        files[available[1]] = 'K';
        files[available[2]] = 'R';

        var white = new string(files);
        var black = white.ToLowerInvariant();
        return $"{black}/pppppppp/8/8/8/8/PPPPPPPP/{white} w KQkq - 0 1";
    }

    public static bool IsInitialFen(string fen)
    {
        var fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 6 || fields[1] != "w" || fields[2] != "KQkq" || fields[3] != "-" || fields[4] != "0" || fields[5] != "1") return false;
        var ranks = fields[0].Split('/');
        if (ranks.Length != 8 || ranks[1] != "pppppppp" || ranks[6] != "PPPPPPPP") return false;
        if (ranks[2..6].Any(rank => rank != "8")) return false;
        if (ranks[0].Length != 8 || ranks[7].Length != 8 || !string.Equals(ranks[0], ranks[7], StringComparison.OrdinalIgnoreCase)) return false;

        var backRank = ranks[7];
        if (backRank.Count(piece => piece == 'B') != 2 || backRank.Count(piece => piece == 'N') != 2 ||
            backRank.Count(piece => piece == 'R') != 2 || backRank.Count(piece => piece == 'Q') != 1 || backRank.Count(piece => piece == 'K') != 1) return false;
        var bishops = backRank.Select((piece, file) => (piece, file)).Where(item => item.piece == 'B').Select(item => item.file).ToArray();
        var king = backRank.IndexOf('K');
        var rooks = backRank.Select((piece, file) => (piece, file)).Where(item => item.piece == 'R').Select(item => item.file).ToArray();
        return bishops[0] % 2 != bishops[1] % 2 && rooks[0] < king && king < rooks[1];
    }

    private static int[] Available(char[] files) => files.Select((piece, file) => (piece, file)).Where(item => item.piece == ' ').Select(item => item.file).ToArray();

    private static readonly (int Left, int Right)[] KnightPairs =
    [
        (0, 1), (0, 2), (0, 3), (0, 4), (1, 2), (1, 3), (1, 4), (2, 3), (2, 4), (3, 4)
    ];
}
