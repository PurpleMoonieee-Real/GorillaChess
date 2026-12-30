using System.Collections.Generic;

namespace GorillaChess.Engine;

/// <summary>
/// Adapter implemented by GorillaChess's rules/game layer. The engine deliberately
/// asks the rules layer for legal moves rather than duplicating or weakening chess rules.
/// </summary>
public interface IChessPosition
{
    /// <summary>1 for White to move, -1 for Black to move.</summary>
    int SideToMove { get; }
    IChessPosition Clone();
    IReadOnlyList<ChessMove> GetLegalMoves();
    void MakeMove(ChessMove move);
    bool IsCheckmate();
    bool IsDraw();
    bool IsInCheck();
    int GetPieceAt(int square);
}
