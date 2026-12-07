using System.Text.RegularExpressions;
using Chess.Domain.Common;

namespace Chess.Domain.Academy;

public static partial class ClassroomFen
{
    public static string Normalize(string? fen)
    {
        var normalized = Whitespace().Replace((fen ?? string.Empty).Trim(), " ");
        if (normalized.Length == 0) throw Invalid("Debe ingresar un FEN.");

        var parts = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        var rows = parts[0].Split('/');
        if (rows.Length != 8) throw Invalid("El FEN debe tener 8 filas.");

        var whiteKings = 0;
        var blackKings = 0;
        foreach (var row in rows)
        {
            var squares = 0;
            for (var index = 0; index < row.Length; index++)
            {
                var symbol = row[index];
                if (symbol is >= '1' and <= '9')
                {
                    var digits = symbol.ToString();
                    while (index + 1 < row.Length && char.IsDigit(row[index + 1])) digits += row[++index];
                    squares += int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
                    continue;
                }

                if (!"prnbqkPRNBQK".Contains(symbol, StringComparison.Ordinal)) throw Invalid("El FEN contiene una pieza inválida.");
                if (symbol == 'K') whiteKings++;
                if (symbol == 'k') blackKings++;
                squares++;
            }

            if (squares != 8) throw Invalid("Cada fila del FEN debe sumar 8 casillas.");
        }

        if (whiteKings != 1 || blackKings != 1) throw Invalid("El FEN debe tener exactamente un rey blanco y un rey negro.");
        if (parts.Count > 1 && parts[1] is not ("w" or "b")) throw Invalid("El turno activo del FEN debe ser w o b.");
        if (parts.Count > 2 && !Castling().IsMatch(parts[2])) throw Invalid("Los derechos de enroque del FEN no son válidos.");
        if (parts.Count > 3 && !EnPassant().IsMatch(parts[3])) throw Invalid("La casilla al paso del FEN no es válida.");
        if (parts.Count > 4 && !UnsignedInteger().IsMatch(parts[4])) throw Invalid("El contador de medio movimiento del FEN debe ser numérico.");
        if (parts.Count > 5 && !UnsignedInteger().IsMatch(parts[5])) throw Invalid("El número de movimiento del FEN debe ser numérico.");

        while (parts.Count < 6)
        {
            parts.Add(parts.Count switch { 1 => "w", 2 or 3 => "-", 4 => "0", _ => "1" });
        }

        return string.Join(' ', parts.Take(6));
    }

    private static DomainException Invalid(string message) => new("classroom.invalid_fen", message);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
    [GeneratedRegex(@"^(-|[KQkq]+)$")]
    private static partial Regex Castling();
    [GeneratedRegex(@"^(-|[a-h][36])$")]
    private static partial Regex EnPassant();
    [GeneratedRegex(@"^\d+$")]
    private static partial Regex UnsignedInteger();
}
