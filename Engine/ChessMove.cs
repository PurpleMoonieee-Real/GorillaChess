namespace GorillaChess.Engine;

/// <summary>Square indices use a1=0, b1=1, ... h8=63.</summary>
public readonly struct ChessMove : IEquatable<ChessMove>
{
    public int From { get; }
    public int To { get; }
    public int Promotion { get; }

    public ChessMove(int from, int to, int promotion = 0)
    {
        From = from;
        To = to;
        Promotion = promotion;
    }

    public override string ToString() => $"{SquareName(From)}{SquareName(To)}" +
        (Promotion == 0 ? string.Empty : Promotion switch
        {
            2 => "n", 3 => "b", 4 => "r", 5 => "q", _ => string.Empty
        });

    public bool Equals(ChessMove other) => From == other.From && To == other.To && Promotion == other.Promotion;
    public override bool Equals(object? obj) => obj is ChessMove other && Equals(other);
    public override int GetHashCode() => (From * 397) ^ (To * 31) ^ Promotion;
    public static bool operator ==(ChessMove left, ChessMove right) => left.Equals(right);
    public static bool operator !=(ChessMove left, ChessMove right) => !left.Equals(right);

    private static string SquareName(int square)
    {
        if ((uint)square >= 64) return "??";
        return string.Concat((char)('a' + square % 8), (char)('1' + square / 8));
    }
}

/// <summary>
/// Piece codes returned by IChessPosition.GetPieceAt:
/// 0 empty; 1 pawn; 2 knight; 3 bishop; 4 rook; 5 queen; 6 king.
/// White pieces are positive and Black pieces are negative.
/// </summary>
public static class ChessPieceCode
{
    public const int Empty = 0;
    public const int Pawn = 1;
    public const int Knight = 2;
    public const int Bishop = 3;
    public const int Rook = 4;
    public const int Queen = 5;
    public const int King = 6;
}
