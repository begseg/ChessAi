using Chess.Application.Games;
using Chess.Domain.Common;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Chess.Infrastructure.Games;

public sealed class GeraChessRulesEngine : IChessRulesEngine
{
    private static readonly Regex PgnHeader = new("^\\s*\\[(?<key>[A-Za-z]+)\\s+\\\"(?<value>(?:[^\\\"\\\\]|\\\\.)*)\\\"\\]\\s*$", RegexOptions.Multiline | RegexOptions.Compiled);
    private static readonly Regex PgnComment = new(@"\{[^{}]*\}|;[^\r\n]*", RegexOptions.Compiled);
    private static readonly Regex PgnMoveNumber = new(@"(?<!\d)(\d+)\.(?:\.\.)?", RegexOptions.Compiled);
    private static readonly Regex NumericAnnotationGlyph = new(@"^\$\d+$", RegexOptions.Compiled);

    public bool IsValidFen(string fen)
    {
        try
        {
            _ = Chess.ChessBoard.LoadFromFen(fen, Chess.AutoEndgameRules.All);
            return true;
        }
        catch (Chess.ChessArgumentException)
        {
            return false;
        }
    }

    public bool IsValidPgn(string pgn, string? initialFen = null)
    {
        var normalized = pgn?.Trim() ?? string.Empty;
        if (normalized == "*") return true;
        try { _ = LoadPgn(normalized, initialFen); return true; }
        catch { return false; }
    }

    public ChessPgnLoadResult LoadPgn(string pgn, string? initialFen = null)
    {
        var normalized = NormalizePgnText(pgn);
        if (normalized.Length == 0 || normalized.Length > 65535)
            throw new DomainException("chess.invalid_pgn", "El PGN está vacío o excede el tamaño permitido.");

        try
        {
            var headerFen = PgnHeader.Matches(normalized)
                .Cast<Match>()
                .Where(match => string.Equals(match.Groups["key"].Value, "FEN", StringComparison.OrdinalIgnoreCase))
                .Select(match => Regex.Unescape(match.Groups["value"].Value))
                .SingleOrDefault();
            if (!string.IsNullOrWhiteSpace(initialFen) && !string.IsNullOrWhiteSpace(headerFen) && !SamePosition(initialFen, headerFen))
                throw new DomainException("chess.pgn_initial_fen_conflict", "El FEN inicial no coincide con la cabecera FEN del PGN.");

            var seedFen = string.IsNullOrWhiteSpace(initialFen) ? headerFen : initialFen;
            var initialBoard = string.IsNullOrWhiteSpace(seedFen)
                ? new Chess.ChessBoard()
                : Chess.ChessBoard.LoadFromFen(seedFen, Chess.AutoEndgameRules.All);
            var canonicalInitialFen = initialBoard.ToFen();
            var moveText = PgnHeader.Replace(normalized, " ");
            moveText = PgnComment.Replace(moveText, " ");
            if (moveText.Contains('{') || moveText.Contains('}') || moveText.Contains('[') || moveText.Contains(']'))
                throw new DomainException("chess.invalid_pgn", "El PGN contiene comentarios o cabeceras incompletos.");
            moveText = Regex.Replace(moveText, @"([()])", " $1 ");
            moveText = PgnMoveNumber.Replace(moveText, " ");
            var tokens = moveText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var index = 0;
            var rootNode = new PgnNode("Inicio", canonicalInitialFen, null);
            var parsed = ParsePgnLine(tokens, ref index, canonicalInitialFen, true, rootNode);
            if (index != tokens.Length || parsed.MainlineMoves.Count == 0)
                throw new DomainException("chess.invalid_pgn", "El PGN no contiene una secuencia válida de movimientos.");
            var nodes = new List<ChessPgnNode>();
            AssignPgnPaths(rootNode, "root", 0, nodes);
            return new ChessPgnLoadResult(normalized, canonicalInitialFen, parsed.FinalFen, parsed.MainlineMoves, parsed.VariationCount, nodes, parsed.LastNode?.Path ?? "root", parsed.MainlineCoordinateMoves);
        }
        catch (DomainException) { throw; }
        catch (Exception)
        {
            throw new DomainException("chess.invalid_pgn", "El PGN contiene movimientos o cabeceras inválidos.");
        }
    }

    public ChessMoveResult ApplyMove(string fen, string fromSquare, string toSquare, string? promotion, string variant = "standard")
    {
        if (!IsSquare(fromSquare) || !IsSquare(toSquare))
        {
            throw new DomainException("chess.invalid_square", "Squares must use algebraic coordinates from a1 through h8.");
        }

        var requestedPromotion = NormalizePromotion(promotion);
        Chess.ChessBoard board;
        try
        {
            board = Chess.ChessBoard.LoadFromFen(fen, Chess.AutoEndgameRules.All);
        }
        catch (Chess.ChessArgumentException)
        {
            throw new DomainException("chess.invalid_fen", "The supplied FEN position is invalid.");
        }

        if (string.Equals(variant, Chess.Domain.Games.GameVariants.Chess960, StringComparison.OrdinalIgnoreCase) &&
            TryApplyChess960Castle(fen, fromSquare, toSquare, out var castleMove))
        {
            return castleMove;
        }

        // Gera can enumerate pseudo-moves for an already adjudicated position but throws later
        // while composing notation. A finished position must not accept another game move.
        if (board.IsEndGame)
        {
            throw new DomainException("chess.game_over", "The supplied position has already ended and cannot accept another move.");
        }

        var candidates = board.Moves()
            .Where(move =>
                string.Equals(move.OriginalPosition.ToString(), fromSquare, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(move.NewPosition.ToString(), toSquare, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var selectedMove = candidates.FirstOrDefault(move => PromotionMatches(move, requestedPromotion));
        if (selectedMove is null)
        {
            throw new DomainException("chess.illegal_move", "The requested move is not legal in the supplied position.");
        }

        var san = board.ParseToSan(selectedMove);
        board.Move(selectedMove);

        var fenAfter = board.ToFen();
        if (string.Equals(variant, Chess.Domain.Games.GameVariants.Chess960, StringComparison.OrdinalIgnoreCase))
        {
            fenAfter = PreserveChess960CastlingRights(fen, fenAfter, fromSquare, toSquare);
        }
        var sideToMove = fenAfter.Split(' ', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1);
        if (string.Equals(variant, Chess.Domain.Games.GameVariants.KingOfTheHill, StringComparison.OrdinalIgnoreCase) && IsKingOnHill(fenAfter, sideToMove))
        {
            // SideToMove has already toggled, so the opposite side made the winning move.
            return new ChessMoveResult(san, fenAfter, board.ToPgn(), true, sideToMove == "w" ? "0-1" : "1-0", "KingOfTheHill");
        }
        var isGameOver = board.IsEndGame;
        return new ChessMoveResult(san, fenAfter, board.ToPgn(), isGameOver, GetResult(board), isGameOver ? GetTerminationReason(board, san) : null);
    }

    public ChessPositionAnalysisResult AnalyzePosition(string fen, int maximumLines, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (maximumLines is < 1 or > 5)
        {
            throw new DomainException("chess.invalid_analysis_limit", "Analysis supports from one through five candidate lines.");
        }

        Chess.ChessBoard seed;
        try
        {
            seed = Chess.ChessBoard.LoadFromFen(fen, Chess.AutoEndgameRules.All);
        }
        catch (Chess.ChessArgumentException)
        {
            throw new DomainException("chess.invalid_fen", "The supplied FEN position is invalid.");
        }

        var whiteToMove = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1) == "w";
        var lines = new List<ChessAnalysisLine>();
        foreach (var seedMove in seed.Moves())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var board = Chess.ChessBoard.LoadFromFen(fen, Chess.AutoEndgameRules.All);
            var move = board.Moves().Single(candidate => IsSameMove(candidate, seedMove));
            var san = board.ParseToSan(move);
            board.Move(move);
            var fenAfter = board.ToFen();
            lines.Add(new ChessAnalysisLine(san, fenAfter, EvaluateMaterial(fenAfter)));
        }

        var ordered = (whiteToMove
                ? lines.OrderByDescending(line => line.EvaluationCentipawns)
                : lines.OrderBy(line => line.EvaluationCentipawns))
            .ThenBy(line => line.San, StringComparer.Ordinal)
            .Take(maximumLines)
            .ToArray();

        return new ChessPositionAnalysisResult(
            "Material evaluator (deterministic)",
            1,
            EvaluateMaterial(fen),
            ordered);
    }

    private static bool IsSquare(string value) =>
        value.Length == 2 &&
        value[0] is >= 'a' and <= 'h' &&
        value[1] is >= '1' and <= '8';

    private static bool TryApplyChess960Castle(string fen, string fromSquare, string toSquare, out ChessMoveResult result)
    {
        result = default!;
        var position = FenPosition.Parse(fen);
        var white = position.SideToMove == 'w';
        var homeRank = white ? 0 : 7;
        var king = white ? 'K' : 'k';
        var rook = white ? 'R' : 'r';
        var kingFile = position.Find(king, homeRank);
        if (kingFile < 0 || fromSquare != Square(kingFile, homeRank)) return false;

        var destinationFile = toSquare.Length == 2 ? toSquare[0] - 'a' : -1;
        if (toSquare[1] - '1' != homeRank || destinationFile is not (2 or 6)) return false;
        var kingSide = destinationFile == 6;
        var castlingRight = white ? (kingSide ? 'K' : 'Q') : (kingSide ? 'k' : 'q');
        if (!position.Castling.Contains(castlingRight))
            throw new DomainException("chess.illegal_move", "This Chess960 castling right is no longer available.");

        var rookFile = FindCastlingRook(position, rook, homeRank, kingFile, kingSide);
        if (rookFile < 0)
            throw new DomainException("chess.illegal_move", "The Chess960 castling rook is not available.");
        var rookDestination = kingSide ? 5 : 3;
        if (!SquaresBetweenClear(position, homeRank, kingFile, rookFile, kingFile, rookFile) ||
            !KingAndRookPathsClear(position, homeRank, kingFile, destinationFile, rookFile, rookDestination))
            throw new DomainException("chess.illegal_move", "Pieces block the Chess960 castling path.");

        // The king may neither start, cross nor finish on an attacked square. During the
        // last step the rook already occupies its Chess960 destination, matching the final position.
        foreach (var file in InclusivePath(kingFile, destinationFile))
        {
            var probe = position.Clone();
            probe.Board[homeRank, kingFile] = '\0';
            probe.Board[homeRank, rookFile] = '\0';
            probe.Board[homeRank, file] = king;
            if (file == destinationFile) probe.Board[homeRank, rookDestination] = rook;
            else probe.Board[homeRank, rookFile] = rook;
            if (IsAttacked(probe, file, homeRank, !white))
                throw new DomainException("chess.illegal_move", "The Chess960 king cannot castle through check.");
        }

        position.Board[homeRank, kingFile] = '\0';
        position.Board[homeRank, rookFile] = '\0';
        position.Board[homeRank, destinationFile] = king;
        position.Board[homeRank, rookDestination] = rook;
        position.Castling = new string(position.Castling.Where(right => right is not ('K' or 'Q') || !white).Where(right => right is not ('k' or 'q') || white).ToArray());
        if (position.Castling.Length == 0) position.Castling = "-";
        position.SideToMove = white ? 'b' : 'w';
        position.EnPassant = "-";
        position.HalfmoveClock++;
        if (!white) position.FullmoveNumber++;
        var fenAfter = position.ToFen();
        var endBoard = Chess.ChessBoard.LoadFromFen(fenAfter, Chess.AutoEndgameRules.All);
        var opponentKing = white ? 'k' : 'K';
        var opponentSquare = position.Find(opponentKing);
        var check = opponentSquare.File >= 0 && IsAttacked(position, opponentSquare.File, opponentSquare.Rank, white);
        var san = kingSide ? "O-O" : "O-O-O";
        var isGameOver = endBoard.IsEndGame;
        if (check) san += isGameOver ? "#" : "+";
        result = new ChessMoveResult(san, fenAfter, $"{(white ? position.FullmoveNumber : position.FullmoveNumber - 1)}. {san}", isGameOver, GetResult(endBoard), isGameOver ? GetTerminationReason(endBoard, san) : null);
        return true;
    }

    private static string PreserveChess960CastlingRights(string beforeFen, string afterFen, string from, string to)
    {
        var before = FenPosition.Parse(beforeFen);
        var after = FenPosition.Parse(afterFen);
        var moved = before.At(from);
        var captured = before.At(to);
        var rights = before.Castling == "-" ? string.Empty : before.Castling;
        foreach (var color in new[] { true, false })
        {
            var king = color ? 'K' : 'k';
            var rook = color ? 'R' : 'r';
            var rank = color ? 0 : 7;
            var kingFile = before.Find(king, rank);
            if (kingFile < 0) { rights = RemoveRights(rights, color); continue; }
            if (moved == king && from[1] - '1' == rank) rights = RemoveRights(rights, color);
            if (moved == rook && from[1] - '1' == rank)
            {
                var movedFile = from[0] - 'a';
                if (movedFile < kingFile) rights = rights.Replace(color ? "Q" : "q", string.Empty, StringComparison.Ordinal);
                if (movedFile > kingFile) rights = rights.Replace(color ? "K" : "k", string.Empty, StringComparison.Ordinal);
            }
            if (captured == rook && to[1] - '1' == rank)
            {
                var capturedFile = to[0] - 'a';
                if (capturedFile < kingFile) rights = rights.Replace(color ? "Q" : "q", string.Empty, StringComparison.Ordinal);
                if (capturedFile > kingFile) rights = rights.Replace(color ? "K" : "k", string.Empty, StringComparison.Ordinal);
            }
        }
        after.Castling = rights.Length == 0 ? "-" : rights;
        return after.ToFen();
    }

    private static string RemoveRights(string rights, bool white) => rights.Replace(white ? "K" : "k", string.Empty, StringComparison.Ordinal).Replace(white ? "Q" : "q", string.Empty, StringComparison.Ordinal);
    private static int FindCastlingRook(FenPosition position, char rook, int rank, int kingFile, bool kingSide) =>
        Enumerable.Range(0, 8).Where(file => position.Board[rank, file] == rook && (kingSide ? file > kingFile : file < kingFile)).DefaultIfEmpty(-1).Aggregate((left, right) => kingSide ? Math.Min(left, right) : Math.Max(left, right));
    private static bool SquaresBetweenClear(FenPosition position, int rank, int left, int right, params int[] allowed) =>
        Enumerable.Range(Math.Min(left, right) + 1, Math.Abs(right - left) - 1).All(file => position.Board[rank, file] == '\0' || allowed.Contains(file));
    private static bool KingAndRookPathsClear(FenPosition position, int rank, int kingStart, int kingDestination, int rookStart, int rookDestination) =>
        InclusivePath(kingStart, kingDestination).Concat(InclusivePath(rookStart, rookDestination)).Distinct().All(file => (file == kingStart || file == rookStart) || position.Board[rank, file] == '\0');
    private static IEnumerable<int> InclusivePath(int from, int to) { var step = Math.Sign(to - from); for (var file = from; ; file += step) { yield return file; if (file == to) yield break; } }
    private static string Square(int file, int rank) => $"{(char)('a' + file)}{rank + 1}";

    private static bool IsAttacked(FenPosition position, int file, int rank, bool byWhite)
    {
        var pawn = byWhite ? 'P' : 'p'; var knight = byWhite ? 'N' : 'n'; var bishop = byWhite ? 'B' : 'b'; var rook = byWhite ? 'R' : 'r'; var queen = byWhite ? 'Q' : 'q'; var king = byWhite ? 'K' : 'k';
        var pawnRank = rank - (byWhite ? 1 : -1);
        if (pawnRank is >= 0 and < 8 && new[] { file - 1, file + 1 }.Any(source => source is >= 0 and < 8 && position.Board[pawnRank, source] == pawn)) return true;
        var knightOffsets = new[] { (-2,-1), (-2,1), (-1,-2), (-1,2), (1,-2), (1,2), (2,-1), (2,1) };
        if (knightOffsets.Any(offset => At(position, file + offset.Item1, rank + offset.Item2) == knight)) return true;
        if (Enumerable.Range(-1, 3).SelectMany(dx => Enumerable.Range(-1, 3).Select(dy => (dx,dy))).Any(offset => (offset.dx != 0 || offset.dy != 0) && At(position, file + offset.dx, rank + offset.dy) == king)) return true;
        return RayAttacked(position, file, rank, new[] { (1,0),(-1,0),(0,1),(0,-1) }, rook, queen) || RayAttacked(position, file, rank, new[] { (1,1),(1,-1),(-1,1),(-1,-1) }, bishop, queen);
    }
    private static bool RayAttacked(FenPosition p, int file, int rank, IEnumerable<(int dx, int dy)> rays, char piece, char queen) => rays.Any(ray =>
    {
        for (int f = file + ray.dx, r = rank + ray.dy; f is >= 0 and < 8 && r is >= 0 and < 8; f += ray.dx, r += ray.dy)
        {
            var value = p.Board[r, f];
            if (value == '\0') continue;
            return value == piece || value == queen;
        }
        return false;
    });
    private static char At(FenPosition position, int file, int rank) => file is >= 0 and < 8 && rank is >= 0 and < 8 ? position.Board[rank, file] : '\0';

    private sealed class FenPosition
    {
        public char[,] Board { get; } = new char[8,8];
        public char SideToMove { get; set; }
        public string Castling { get; set; } = "-";
        public string EnPassant { get; set; } = "-";
        public int HalfmoveClock { get; set; }
        public int FullmoveNumber { get; set; }
        public static FenPosition Parse(string fen)
        {
            var fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (fields.Length != 6) throw new DomainException("chess.invalid_fen", "The supplied FEN position is invalid.");
            var parsed = new FenPosition { SideToMove = fields[1][0], Castling = fields[2], EnPassant = fields[3], HalfmoveClock = int.Parse(fields[4], CultureInfo.InvariantCulture), FullmoveNumber = int.Parse(fields[5], CultureInfo.InvariantCulture) };
            var ranks = fields[0].Split('/'); if (ranks.Length != 8) throw new DomainException("chess.invalid_fen", "The supplied FEN position is invalid.");
            for (var sourceRank = 0; sourceRank < 8; sourceRank++) { var file = 0; foreach (var token in ranks[sourceRank]) { if (char.IsDigit(token)) file += token - '0'; else parsed.Board[7-sourceRank, file++] = token; } if (file != 8) throw new DomainException("chess.invalid_fen", "The supplied FEN position is invalid."); }
            return parsed;
        }
        public char At(string square) => Board[square[1]-'1', square[0]-'a'];
        public int Find(char piece, int rank) => Enumerable.Range(0, 8).FirstOrDefault(file => Board[rank, file] == piece, -1);
        public (int File, int Rank) Find(char piece) { for (var rank = 0; rank < 8; rank++) for (var file = 0; file < 8; file++) if (Board[rank,file] == piece) return (file,rank); return (-1,-1); }
        public FenPosition Clone() { var clone = new FenPosition { SideToMove = SideToMove, Castling = Castling, EnPassant = EnPassant, HalfmoveClock = HalfmoveClock, FullmoveNumber = FullmoveNumber }; Array.Copy(Board, clone.Board, Board.Length); return clone; }
        public string ToFen() { var ranks = Enumerable.Range(0,8).Select(index => { var rank = 7-index; var empty = 0; var text = string.Empty; for (var file=0; file<8; file++) { var piece=Board[rank,file]; if(piece=='\0'){empty++; continue;} if(empty>0){text += empty; empty=0;} text += piece; } return empty > 0 ? text + empty : text; }); return $"{string.Join('/', ranks)} {SideToMove} {Castling} {EnPassant} {HalfmoveClock} {FullmoveNumber}"; }
    }

    private static bool SamePosition(string left, string right)
    {
        try
        {
            return string.Equals(
                Chess.ChessBoard.LoadFromFen(left, Chess.AutoEndgameRules.All).ToFen(),
                Chess.ChessBoard.LoadFromFen(right, Chess.AutoEndgameRules.All).ToFen(),
                StringComparison.Ordinal);
        }
        catch (Chess.ChessArgumentException)
        {
            return false;
        }
    }

    private static PgnLineResult ParsePgnLine(IReadOnlyList<string> tokens, ref int index, string startFen, bool root, PgnNode startNode)
    {
        var board = Chess.ChessBoard.LoadFromFen(startFen, Chess.AutoEndgameRules.All);
        var mainlineMoves = new List<string>();
        var mainlineCoordinateMoves = new List<string>();
        string? beforeLastMoveFen = null;
        PgnNode? beforeLastNode = null;
        var currentNode = startNode;
        var variations = 0;
        var terminated = false;
        var closed = root;

        while (index < tokens.Count)
        {
            var token = tokens[index++];
            if (token == ")") { if (root) throw new DomainException("chess.invalid_pgn", "El PGN contiene un cierre de variante inesperado."); closed = true; break; }
            if (token == "(")
            {
                if (terminated || beforeLastMoveFen is null || beforeLastNode is null) throw new DomainException("chess.invalid_pgn", "La variante PGN no tiene una posición de origen válida.");
                var branch = ParsePgnLine(tokens, ref index, beforeLastMoveFen, false, beforeLastNode);
                variations += 1 + branch.VariationCount;
                continue;
            }
            if (NumericAnnotationGlyph.IsMatch(token)) continue;
            if (token is "1-0" or "0-1" or "1/2-1/2" or "*") { terminated = true; continue; }
            if (terminated) throw new DomainException("chess.invalid_pgn", "El PGN contiene movimientos después del resultado.");

            var san = token.TrimEnd('!', '?');
            if (san.Length == 0) throw new DomainException("chess.invalid_pgn", "El PGN contiene una jugada vacía.");
            beforeLastMoveFen = board.ToFen();
            beforeLastNode = currentNode;
            var move = board.Moves().SingleOrDefault(candidate => string.Equals(board.ParseToSan(candidate), san, StringComparison.Ordinal));
            if (move is null) throw new DomainException("chess.invalid_pgn", "El PGN contiene una jugada inválida o ambigua.");
            var coordinateMove = move.OriginalPosition.ToString().ToLowerInvariant() + move.NewPosition.ToString().ToLowerInvariant() + (move.IsPromotion ? char.ToLowerInvariant(move.Promotion!.Type.AsChar) : string.Empty);
            board.Move(move);
            mainlineMoves.Add(san);
            mainlineCoordinateMoves.Add(coordinateMove);
            var node = new PgnNode(san, board.ToFen(), currentNode);
            currentNode.Children.Add(node);
            currentNode = node;
        }

        if (!closed) throw new DomainException("chess.invalid_pgn", "El PGN contiene una variante sin cierre.");
        return new PgnLineResult(board.ToFen(), mainlineMoves, mainlineCoordinateMoves, variations, currentNode == startNode ? null : currentNode);
    }

    private static void AssignPgnPaths(PgnNode node, string path, int plyIndex, ICollection<ChessPgnNode> nodes)
    {
        node.Path = path;
        nodes.Add(new ChessPgnNode(path, node.San, node.Fen, plyIndex));
        for (var index = 0; index < node.Children.Count; index++)
            AssignPgnPaths(node.Children[index], path == "root" ? index.ToString(CultureInfo.InvariantCulture) : $"{path}/{index}", plyIndex + 1, nodes);
    }

    private static string NormalizePgnText(string? pgn) => (pgn ?? string.Empty).Trim().Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    private sealed record PgnLineResult(string FinalFen, IReadOnlyList<string> MainlineMoves, IReadOnlyList<string> MainlineCoordinateMoves, int VariationCount, PgnNode? LastNode);
    private sealed class PgnNode(string san, string fen, PgnNode? parent)
    {
        public string Path { get; set; } = string.Empty;
        public string San { get; } = san;
        public string Fen { get; } = fen;
        public PgnNode? Parent { get; } = parent;
        public List<PgnNode> Children { get; } = [];
    }

    private static char? NormalizePromotion(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = char.ToLowerInvariant(value.Trim()[0]);
        if (normalized is not ('q' or 'r' or 'b' or 'n'))
        {
            throw new DomainException("chess.invalid_promotion", "Promotion must be queen, rook, bishop or knight.");
        }

        return normalized;
    }

    private static bool PromotionMatches(Chess.Move move, char? requestedPromotion)
    {
        if (!move.IsPromotion)
        {
            return requestedPromotion is null;
        }

        var effectivePromotion = requestedPromotion ?? 'q';
        return char.ToLowerInvariant(move.Promotion!.Type.AsChar) == effectivePromotion;
    }

    private static string? GetResult(Chess.ChessBoard board)
    {
        if (!board.IsEndGame)
        {
            return null;
        }

        return board.EndGame?.WonSide?.AsChar switch
        {
            'w' => "1-0",
            'b' => "0-1",
            _ => "1/2-1/2"
        };
    }

    private static string GetTerminationReason(Chess.ChessBoard board, string san) =>
        board.EndGame?.EndgameType switch
        {
            Chess.EndgameType.Checkmate => "Checkmate",
            Chess.EndgameType.Stalemate => "Stalemate",
            Chess.EndgameType.InsufficientMaterial => "InsufficientMaterial",
            Chess.EndgameType.FiftyMoveRule => "FiftyMoveRule",
            Chess.EndgameType.Repetition => "ThreefoldRepetition",
            Chess.EndgameType.DrawDeclared => "Draw",
            _ => san.Contains('#') ? "Checkmate" : "Draw"
        };

    private static bool IsKingOnHill(string fen, string? sideToMove)
    {
        var winner = sideToMove == "w" ? 'k' : 'K';
        var ranks = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].Split('/');
        foreach (var rankIndex in new[] { 3, 4 })
        {
            var file = 0;
            foreach (var token in ranks[rankIndex])
            {
                if (char.IsDigit(token)) { file += token - '0'; continue; }
                if (token == winner && file is 3 or 4) return true;
                file++;
            }
        }
        return false;
    }

    private static bool IsSameMove(Chess.Move left, Chess.Move right) =>
        left.OriginalPosition == right.OriginalPosition &&
        left.NewPosition == right.NewPosition &&
        left.IsPromotion == right.IsPromotion &&
        (!left.IsPromotion || char.ToLowerInvariant(left.Promotion!.Type.AsChar) == char.ToLowerInvariant(right.Promotion!.Type.AsChar));

    private static int EvaluateMaterial(string fen)
    {
        var score = 0;
        foreach (var piece in fen.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0])
        {
            var value = char.ToLowerInvariant(piece) switch
            {
                'p' => 100,
                'n' or 'b' => 320,
                'r' => 500,
                'q' => 900,
                _ => 0
            };
            score += char.IsUpper(piece) ? value : -value;
        }
        return score;
    }
}
