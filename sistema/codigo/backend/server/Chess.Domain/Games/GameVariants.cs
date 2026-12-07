using Chess.Domain.Common;

namespace Chess.Domain.Games;

/// <summary>Authoritative game-variant capabilities. Appearance themes are intentionally unrelated.</summary>
public static class GameVariants
{
    public const string Standard = "standard";
    public const string KingOfTheHill = "kingofthehill";
    public const string ThreeCheck = "threecheck";
    public const string Handicap = "handicap";
    public const string Chess960 = "chess960";
    public const string Blind = "blind";
    public const string Ghost = "ghost";

    public static readonly IReadOnlyCollection<GameVariantDefinition> Catalog =
    [
        new(Standard, "Estándar", "Ajedrez clásico.", true, true, true, true, false),
        new(KingOfTheHill, "Rey de la Colina", "Gana quien lleva su rey a d4, e4, d5 o e5.", true, true, true, true, false),
        new(ThreeCheck, "Tres jaques", "Gana quien da tres jaques al rival.", true, true, true, true, false),
        new(Handicap, "Handicap", "Partida estándar desde una posición FEN personalizada.", true, true, true, false, false),
        new(Chess960, "Ajedrez960", "Posición inicial Fischer aleatoria y enroque Chess960 validado por servidor.", true, true, true, true, false),
        new(Blind, "Ajedrez ciego", "Reglas estándar con notación y exportación privada ocultas durante la partida.", true, true, true, true, false),
        new(Ghost, "Ajedrez fantasma", "Reglas estándar con notación y exportación privada ocultas durante la partida.", true, true, true, true, false),
        new("crazyhouse", "Crazyhouse", "Histórica: requiere reservas, capturas a reserva y drops.", false, false, false, false, false)
    ];

    public static string NormalizeSupported(string? value)
    {
        var code = string.IsNullOrWhiteSpace(value) ? Standard : value.Trim().ToLowerInvariant();
        var definition = Catalog.SingleOrDefault(item => item.Code == code);
        if (definition is null || !definition.IsActive || !definition.IsRulesComplete)
            throw new DomainException("game.variant_unsupported", "The requested chess variant is not available for local play.");
        return code;
    }

    public static bool IsCompetitive(string value) => string.Equals(value, Standard, StringComparison.OrdinalIgnoreCase);
    /// <summary>
    /// Handicap is the legacy "posición personalizada" mode.  A player may
    /// leave its editor untouched (and start from the ordinary position), or
    /// publish a valid custom FEN.  It is therefore an allowance, not a
    /// requirement for every Handicap game.
    /// </summary>
    public static bool AllowsCustomInitialFen(string value) => string.Equals(value, Handicap, StringComparison.OrdinalIgnoreCase);
    public static bool IsChess960(string value) => string.Equals(value, Chess960, StringComparison.OrdinalIgnoreCase);

    public static bool IsThreeCheckWin(string variant, IEnumerable<string> priorSan, string nextSan) =>
        string.Equals(variant, ThreeCheck, StringComparison.OrdinalIgnoreCase) &&
        priorSan.Append(nextSan).Count(IsCheckingMove) >= 3;

    /// <summary>In King of the Hill, reaching d4/e4/d5/e5 wins immediately.</summary>
    public static bool TryGetKingOfTheHillWinner(string variant, string fenAfter, out char winner)
    {
        winner = default;
        if (!string.Equals(variant, KingOfTheHill, StringComparison.OrdinalIgnoreCase)) return false;
        var placement = fenAfter.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(placement)) return false;
        var ranks = placement.Split('/');
        if (ranks.Length != 8) return false;
        for (var rankIndex = 0; rankIndex < ranks.Length; rankIndex++)
        {
            var file = 0;
            foreach (var token in ranks[rankIndex])
            {
                if (char.IsDigit(token)) { file += token - '0'; continue; }
                if (token is 'K' or 'k' && file is 3 or 4 && rankIndex is 3 or 4)
                {
                    winner = char.IsUpper(token) ? 'w' : 'b';
                    return true;
                }
                file++;
            }
        }
        return false;
    }

    private static bool IsCheckingMove(string san) => san.Contains('+') || san.Contains('#');
}

public sealed record GameVariantDefinition(
    string Code,
    string Name,
    string Description,
    bool IsActive,
    bool IsRulesComplete,
    bool SupportsChallenges,
    bool SupportsMatchmaking,
    bool IsRated);
