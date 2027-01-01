using System.Globalization;

namespace Poyesh.ChessDiagrams;

/// <summary>A static placement with optional active colour. No move engine or game state.</summary>
public sealed class ChessPosition
{
    private readonly char[] _board;

    private ChessPosition(char[] board, string? active)
    {
        _board = board;
        SideToMove = active;
    }

    /// <summary>White, Black, or null when only the placement was provided.</summary>
    public string? SideToMove { get; }

    /// <summary>Gets the FEN symbol at a square such as e4. An empty square returns null.</summary>
    public char? At(string square)
    {
        ArgumentNullException.ThrowIfNull(square);
        if (square.Length != 2 || square[0] is < 'a' or > 'h' || square[1] is < '1' or > '8')
            throw new ArgumentException("Expected a square from a1 through h8.", nameof(square));
        char symbol = _board[('8' - square[1]) * 8 + square[0] - 'a'];
        return symbol == default ? null : symbol;
    }

    /// <summary>Parses a placement, placement with side or six-field FEN. Validates structure, not game history.</summary>
    public static bool TryParse(string? value, out ChessPosition? result, out string error)
    {
        result = null;
        error = "Provide up to 256 characters of standard chess notation.";
        if (string.IsNullOrWhiteSpace(value) || value.Length > 256)
            return false;
        string[] fields = value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        error = "Use a placement alone, a placement with side, or a full six-field FEN.";
        if (fields.Length is not (1 or 2 or 6))
            return false;
        error = "Use w or b for the active side.";
        if (fields.Length >= 2 && fields[1] is not ("w" or "b"))
            return false;
        if (fields.Length == 6)
        {
            error = "Use - or castling flags in KQkq order.";
            if (fields[2] != "-" && fields[2] != new string("KQkq".Where(c => fields[2].Contains(c)).ToArray()))
                return false;
            error = "Use - or an en passant square on rank 6 for White to move and rank 3 for Black.";
            string ep = fields[3];
            if (ep != "-" && (ep.Length != 2 || ep[0] is < 'a' or > 'h' || ep[1] != (fields[1] == "w" ? '6' : '3')))
                return false;
            error = "Use a nonnegative halfmove clock and a positive fullmove number.";
            if (!int.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out _)
                || !int.TryParse(fields[5], NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1)
                return false;
        }

        string[] rows = fields[0].Split('/');
        error = "A position needs eight ranks, starting with rank 8.";
        if (rows.Length != 8)
            return false;
        var board = new char[64];
        for (int row = 0; row < 8; row++)
        {
            int file = 0;
            bool previousDigit = false;
            error = $"Check rank {8 - row}. Use eight squares, one digit for each run of empty squares and standard piece letters.";
            foreach (char symbol in rows[row])
            {
                if (symbol is >= '1' and <= '8')
                {
                    if (previousDigit)
                        return false;
                    file += symbol - '0';
                    previousDigit = true;
                    continue;
                }
                if (file >= 8 || !"KQRBNPkqrbnp".Contains(symbol))
                    return false;
                if ((row == 0 || row == 7) && (symbol == 'P' || symbol == 'p'))
                {
                    error = "A pawn cannot remain on rank 1 or 8.";
                    return false;
                }
                board[row * 8 + file++] = symbol;
                previousDigit = false;
            }
            if (file != 8)
                return false;
        }

        error = "Place one king of each colour.";
        if (board.Count(x => x == 'K') != 1 || board.Count(x => x == 'k') != 1)
            return false;
        int first = Array.IndexOf(board, 'K'), second = Array.IndexOf(board, 'k');
        error = "The kings cannot occupy adjacent squares.";
        if (Math.Abs(first / 8 - second / 8) <= 1 && Math.Abs(first % 8 - second % 8) <= 1)
            return false;
        error = "A side can have at most 16 pieces and 8 pawns.";
        if (board.Count(char.IsUpper) > 16 || board.Count(char.IsLower) > 16 ||
            board.Count(c => c == 'p') > 8 || board.Count(c => c == 'P') > 8)
            return false;
        error = string.Empty;
        result = new ChessPosition(board, fields.Length == 1 ? null : fields[1] == "w" ? "White" : "Black");
        return true;
    }
}
