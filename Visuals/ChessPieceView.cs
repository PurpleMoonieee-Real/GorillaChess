using System;

using UnityEngine;



namespace GorillaChess.Visuals;



internal sealed class ChessPieceView : MonoBehaviour

{

    internal int BoardId;

    internal int PieceId;

    internal int CurrentSquare;

    internal int PieceCode;

    internal bool IsWhite;

    internal bool IsSetupPalettePiece;

    internal Vector3 SetupPalettePosition;

    internal int HeldByActor = -1;

    internal ChessBoardView Board = null!;



    internal void Initialize(ChessBoardView board, int pieceId, bool isWhite)

    {

        Board = board;

        BoardId = board.BoardId;

        PieceId = pieceId;

        CurrentSquare = pieceId;

        IsWhite = isWhite;

        int rank = pieceId / 8;

        PieceCode = rank == 1 || rank == 6 ? 1 : new[] { 4, 2, 3, 5, 6, 3, 2, 4 }[pieceId % 8];

    }



    internal void SetHeldBy(int actor)

    {

        HeldByActor = actor;

    }

}
