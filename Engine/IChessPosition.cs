using System.Collections.Generic;



namespace GorillaChess.Engine;











public interface IChessPosition

{



    int SideToMove { get; }

    IChessPosition Clone();

    IReadOnlyList<ChessMove> GetLegalMoves();

    void MakeMove(ChessMove move);

    bool IsCheckmate();

    bool IsDraw();

    bool IsInCheck();

    int GetPieceAt(int square);

}
