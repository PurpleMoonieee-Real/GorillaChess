using System;

using System.Collections.Generic;

using GorillaChess.Visuals;

using UnityEngine;



namespace GorillaChess.Networking;



internal sealed class BoardRegistry : MonoBehaviour

{

    private readonly Dictionary<int, ChessBoardView> _boards = new();

    private int _nextId;

    internal IEnumerable<ChessBoardView> All => _boards.Values;



    private void Update()

    {

        int actor = PhotonBridge.LocalActor;

        if (actor <= 0) return;

        foreach (ChessBoardView board in _boards.Values)

        {

            if (board.OwnerActor != -1) continue;

            board.OwnerActor = actor;

            board.WhiteActor = actor;

            Plugin.Log.LogInfo("Assigned offline board " + board.BoardId + " to Photon actor " + actor + ".");

            PhotonBridge.SendSpawn(board.BoardId, actor, board.transform.position, board.transform.rotation);

            PhotonBridge.SendMove(board.BoardId, actor, board.Match.Position.ToFen());

        }

    }



    internal ChessBoardView SpawnLocal(Vector3 position, Quaternion rotation, int ownerActor)

    {

        var existingIds = new List<int>();

        foreach (KeyValuePair<int, ChessBoardView> entry in _boards)
        {
            if (entry.Value.OwnerActor == ownerActor) existingIds.Add(entry.Key);
        }

        foreach (int existingId in existingIds)
        {
            PhotonBridge.SendRemove(existingId, ownerActor);
            ReceiveRemove(existingId, ownerActor);
        }

        int id = unchecked((PhotonBridge.LocalActor * 100000) + (++_nextId));

        var board = Create(id, ownerActor, position, rotation);

        PhotonBridge.SendSpawn(id, ownerActor, position, rotation);

        return board;

    }



    private ChessBoardView Create(int id, int owner, Vector3 pos, Quaternion rot)

    {

        if (_boards.TryGetValue(id, out var existing)) return existing;

        var go = new GameObject($"GorillaChess_Board_{id}");

        go.transform.SetPositionAndRotation(pos, rot);

        var view = go.AddComponent<ChessBoardView>();

        view.BoardId = id;

        view.OwnerActor = owner;

        view.WhiteActor = owner;

        view.Build();

        _boards[id] = view; return view;

    }



    internal void ReceiveSpawn(int id, int owner, Vector3 pos, Quaternion rot) => Create(id, owner, pos, rot);

    internal void ReceivePose(int id, int senderActor, Vector3 pos, Quaternion rot)

    {

        if (!_boards.TryGetValue(id, out var b) || b.OwnerActor != senderActor) return;

        if (senderActor == PhotonBridge.LocalActor) return;

        b.transform.SetPositionAndRotation(pos, rot);

    }

    internal void ReceiveLock(int id, int senderActor, bool locked)

    {

        if (_boards.TryGetValue(id, out var b) && b.OwnerActor == senderActor) b.SetLocked(locked);

    }

    internal void ReceiveRemove(int id, int senderActor)

    {

        if (!_boards.TryGetValue(id, out var b) || b.OwnerActor != senderActor) return;

        _boards.Remove(id); Destroy(b.gameObject);

    }



    internal void ReceiveReset(int id, int senderActor)

    {

        if (_boards.TryGetValue(id, out var board) && board.OwnerActor == senderActor &&

            senderActor != PhotonBridge.LocalActor)

            board.ResetBoardRemote();

    }



    internal void ReceiveSetupMode(int boardId, int senderActor, bool enabled, string fen)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == senderActor &&

            senderActor != PhotonBridge.LocalActor)

            board.SetSetupModeRemote(enabled, fen);

    }



    internal void SendPose(ChessBoardView b) => PhotonBridge.SendPose(b.BoardId, b.OwnerActor, b.transform.position, b.transform.rotation);

    internal void SendLock(ChessBoardView b) => PhotonBridge.SendLock(b.BoardId, b.OwnerActor, b.Locked);

    internal void SendPiecePose(ChessPieceView piece, bool held) =>

        PhotonBridge.SendPiecePose(piece.BoardId, piece.PieceId, piece.transform.position, piece.transform.rotation, held);



    internal void HandleMoveRequest(int boardId, int senderActor, int from, int to, int promotion)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == PhotonBridge.LocalActor)

            board.HandleRemoteMoveRequest(senderActor, from, to, promotion);

    }

    internal void ReceiveBlackAssignment(int boardId, int ownerActor, int blackActor)

    {

        if (_boards.TryGetValue(boardId, out var board)) board.SetBlackActor(ownerActor, blackActor);

    }



    internal void ReceiveMatchFen(int boardId, int senderActor, string fen)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == senderActor && senderActor != PhotonBridge.LocalActor)

            board.ApplyRemoteFen(fen);

    }

    internal void ReceiveClock(int boardId, int senderActor, bool enabled)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == senderActor && senderActor != PhotonBridge.LocalActor)

            board.Match.SetClockEnabled(enabled);

    }



    internal void ReceiveClock(int boardId, int senderActor, bool enabled, int activeColor,

        float whiteSeconds, float blackSeconds)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == senderActor && senderActor != PhotonBridge.LocalActor)

            board.Match.SetClockState(enabled, activeColor, whiteSeconds, blackSeconds);

    }



    internal void ReceiveClock(int boardId, int senderActor, bool enabled, int activeColor,

        float whiteSeconds, float blackSeconds, float initialSeconds)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == senderActor &&

            senderActor != PhotonBridge.LocalActor)

            board.Match.SetClockState(enabled, activeColor, whiteSeconds, blackSeconds, initialSeconds);

    }



    internal void HandleClockPress(int boardId, int senderActor)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == PhotonBridge.LocalActor)

            board.HandleRemoteClockPress(senderActor);

    }



    internal void HandleClockPress(int boardId, int senderActor, int sideColor)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == PhotonBridge.LocalActor)

            board.HandleRemoteClockPress(senderActor, sideColor);

    }



    internal void ReceiveCpu(int boardId, int senderActor, bool enabled)

    {

        if (_boards.TryGetValue(boardId, out var board) && board.OwnerActor == senderActor && senderActor != PhotonBridge.LocalActor)

            board.SetCpuEnabled(enabled);

    }



    internal void ReceivePiecePose(int boardId, int pieceId, int senderActor, Vector3 pos, Quaternion rot, bool held)

    {

        if (!_boards.TryGetValue(boardId, out var board)) return;

        if (!board.TryGetPiece(pieceId, out var piece)) return;

        if (senderActor == PhotonBridge.LocalActor) return;

        board.ReceivePiecePose(pieceId, senderActor, pos, rot, held);

    }

}
