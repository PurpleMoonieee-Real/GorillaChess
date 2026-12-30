using System;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace GorillaChess.Networking;

// Event codes are intentionally namespaced to avoid common game/mod event IDs.
internal sealed class PhotonBridge : MonoBehaviour, IOnEventCallback
{
    internal const byte SpawnEvent = 181;
    internal const byte PoseEvent = 182;
    internal const byte LockEvent = 183;
    internal const byte RemoveEvent = 184;
    internal const byte PiecePoseEvent = 185;
    internal const byte MatchFenEvent = 186;
    internal const byte ClockEvent = 187;
    internal const byte MoveRequestEvent = 188;
    internal const byte BlackAssignmentEvent = 189;
    private float _lastPoseSend;

    private void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
    private void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);

    internal static bool InRoom => PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null;

    internal static void SendSpawn(int boardId, int ownerActor, Vector3 pos, Quaternion rot)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(SpawnEvent, new object[] { boardId, ownerActor, pos, rot },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    internal static void SendPose(int boardId, int ownerActor, Vector3 pos, Quaternion rot)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(PoseEvent, new object[] { boardId, ownerActor, pos, rot },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendUnreliable);
    }

    internal static void SendLock(int boardId, int ownerActor, bool locked)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(LockEvent, new object[] { boardId, ownerActor, locked },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    internal static void SendPiecePose(int boardId, int pieceId, Vector3 pos, Quaternion rot, bool held)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(PiecePoseEvent, new object[] { boardId, pieceId, pos, rot, held },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, held ? SendOptions.SendUnreliable : SendOptions.SendReliable);
    }

    internal static void SendMoveRequest(int boardId, int from, int to, int promotion)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(MoveRequestEvent, new object[] { boardId, from, to, promotion },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    internal static void SendBlackAssignment(int boardId, int ownerActor, int blackActor)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(BlackAssignmentEvent, new object[] { boardId, ownerActor, blackActor },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    internal static void SendMove(int boardId, int ownerActor, string fen)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(MatchFenEvent, new object[] { boardId, ownerActor, fen },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    internal static void SendClock(int boardId, int ownerActor, bool enabled)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(ClockEvent, new object[] { boardId, ownerActor, enabled },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    internal static void SendRemove(int boardId, int ownerActor)
    {
        if (!InRoom) return;
        PhotonNetwork.RaiseEvent(RemoveEvent, new object[] { boardId, ownerActor },
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.CustomData is not object[] data) return;
        try
        {
            int sender = photonEvent.Sender;
            if (photonEvent.Code == PiecePoseEvent)
            {
                if (data.Length != 5 || data[0] is not int boardId || data[1] is not int pieceId ||
                    data[2] is not Vector3 piecePos || data[3] is not Quaternion pieceRot || data[4] is not bool held)
                    return;
                Plugin.Boards.ReceivePiecePose(boardId, pieceId, sender, piecePos, pieceRot, held);
                return;
            }
            // A move request comes from the player making the move, not the board owner.
            if (photonEvent.Code == MoveRequestEvent)
            {
                if (data.Length != 4 || data[0] is not int requestBoard || data[1] is not int from ||
                    data[2] is not int to || data[3] is not int promotion) return;
                Plugin.Boards.HandleMoveRequest(requestBoard, sender, from, to, promotion);
                return;
            }

            if (photonEvent.Code == BlackAssignmentEvent)
            {
                if (data.Length != 3 || data[0] is not int assignmentBoard ||
                    data[1] is not int assignmentOwner || data[2] is not int blackActor ||
                    assignmentOwner != sender) return;
                Plugin.Boards.ReceiveBlackAssignment(assignmentBoard, sender, blackActor);
                return;
            }

            // Board transform, clock and match-state events must come from the board's spawner.
            if (data.Length < 2 || data[1] is not int claimedOwner || claimedOwner != sender) return;
            switch (photonEvent.Code)
            {
                case SpawnEvent when data.Length == 4:
                    Plugin.Boards.ReceiveSpawn((int)data[0], sender, (Vector3)data[2], (Quaternion)data[3]);
                    break;
                case PoseEvent when data.Length == 4:
                    Plugin.Boards.ReceivePose((int)data[0], sender, (Vector3)data[2], (Quaternion)data[3]);
                    break;
                case LockEvent when data.Length == 3:
                    Plugin.Boards.ReceiveLock((int)data[0], sender, (bool)data[2]);
                    break;
                case RemoveEvent when data.Length == 2:
                    Plugin.Boards.ReceiveRemove((int)data[0], sender);
                    break;
                case MatchFenEvent when data.Length == 3 && data[2] is string fen:
                    Plugin.Boards.ReceiveMatchFen((int)data[0], sender, fen);
                    break;
                case ClockEvent when data.Length == 3 && data[2] is bool enabled:
                    Plugin.Boards.ReceiveClock((int)data[0], sender, enabled);
                    break;
            }
        }
        catch (System.Exception ex) { Plugin.Instance.Logger.LogWarning($"Ignored malformed GorillaChess event: {ex.Message}"); }
    }

    internal static int LocalActor => PhotonNetwork.LocalPlayer?.ActorNumber ?? -1;
}
