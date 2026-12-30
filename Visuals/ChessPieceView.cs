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
    internal int HeldByActor = -1;
    internal ChessBoardView Board = null!;
    internal Rigidbody Body = null!;

    internal void Initialize(ChessBoardView board, int pieceId, bool isWhite)
    {
        Board = board;
        BoardId = board.BoardId;
        PieceId = pieceId;
        CurrentSquare = pieceId;
        IsWhite = isWhite;
        int rank = pieceId / 8;
        PieceCode = rank == 1 || rank == 6 ? 1 : new[] { 4, 2, 3, 5, 6, 3, 2, 4 }[pieceId % 8];
        var collider = gameObject.AddComponent<CapsuleCollider>();
        collider.radius = 0.038f;
        collider.height = 0.16f;
        collider.center = new Vector3(0f, 0.075f, 0f);
        Body = gameObject.AddComponent<Rigidbody>();
        Body.isKinematic = true;
        Body.useGravity = false;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    internal void SetHeldBy(int actor)
    {
        HeldByActor = actor;
        if (Body != null) Body.isKinematic = true;
    }
}
