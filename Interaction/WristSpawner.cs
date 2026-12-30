using System;
using GorillaChess.Networking;
using GorillaChess.Visuals;
using UnityEngine;
using UnityEngine.XR;

namespace GorillaChess.Interaction;

internal sealed class WristSpawner : MonoBehaviour
{
    private GameObject? _wristButton;
    private TextMesh? _wristButtonLabel;
    private float _hold;
    private bool _spawnedThisHold;
    private ChessBoardView? _grabbed;
    private ChessPieceView? _grabbedPiece;
    private XRNode _grabHand;
    private Vector3 _grabOffset;
    private Quaternion _grabRotOffset;
    private float _lastPose;
    private bool _lastLeftTrigger;
    private bool _lastRightTrigger;

    private void Update()
    {
        if (!XRHands.TryPose(XRNode.RightHand, out var rightPos, out var rightRot)) return;
        EnsureWristButton();
        _wristButton!.transform.SetPositionAndRotation(rightPos + rightRot * new Vector3(0.025f, -0.035f, 0.015f), rightRot);
        bool leftTrigger = XRHands.Trigger(XRNode.LeftHand);
        bool nearButton = XRHands.TryPose(XRNode.LeftHand, out var leftPos, out _) &&
                          Vector3.Distance(leftPos, _wristButton.transform.position) < 0.09f;
        if (leftTrigger && nearButton)
        {
            _hold += Time.deltaTime;
            _wristButton.transform.localScale = Vector3.one * (1f + Mathf.PingPong(_hold * 2f, 0.12f));
            if (_hold >= 3f && !_spawnedThisHold)
            {
                var spawnPos = rightPos + rightRot * new Vector3(0, 0, 0.65f);
                Plugin.Boards.SpawnLocal(spawnPos, Quaternion.LookRotation(Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized, Vector3.up), PhotonBridge.LocalActor);
                _spawnedThisHold = true;
            }
        }
        else { _hold = 0; _spawnedThisHold = false; _wristButton.transform.localScale = Vector3.one; }

        HandleBoards();
        HandlePieces();
    }

    private void EnsureWristButton()
    {
        if (_wristButton != null) return;
        _wristButton = GameObject.CreatePrimitive(PrimitiveType.Sphere); _wristButton.name = "GorillaChess_WristSpawnButton";
        _wristButton.transform.localScale = Vector3.one * 0.035f;
        var r = _wristButton.GetComponent<Renderer>();
        var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                     Shader.Find("Sprites/Default") ??
                     Shader.Find("Standard") ??
                     Shader.Find("Hidden/InternalErrorShader");
        var m = new Material(shader);
        m.color = new Color(0.34f, 0.21f, 0.12f); // walnut brown
        r.material = m;
        var c = _wristButton.GetComponent<Collider>(); if (c != null) Destroy(c);

        // TextMesh uses the game's available font. The chess-piece glyph is used
        // instead of a color emoji so it remains legible with Unity's built-in font.
        var labelObject = new GameObject("GorillaChess_WristButtonIcon");
        labelObject.transform.SetParent(_wristButton.transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 0f, 0.55f);
        labelObject.transform.localRotation = Quaternion.identity;
        // Cancel the small sphere's scale so the pawn glyph remains readable.
        labelObject.transform.localScale = Vector3.one * (1f / 0.035f);
        _wristButtonLabel = labelObject.AddComponent<TextMesh>();
        Font? builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (builtinFont != null)
        {
            _wristButtonLabel.font = builtinFont;
            _wristButtonLabel.text = builtinFont.HasCharacter('♟') ? "♟" : "CHESS";
        }
        else
        {
            _wristButtonLabel.text = "CHESS";
        }
        _wristButtonLabel.fontSize = 96;
        _wristButtonLabel.characterSize = 0.02f;
        _wristButtonLabel.anchor = TextAnchor.MiddleCenter;
        _wristButtonLabel.alignment = TextAlignment.Center;
        _wristButtonLabel.color = new Color(1f, 0.91f, 0.75f);
    }

    private void HandleBoards()
    {
        if (_grabbedPiece != null) return;
        bool lGrip = XRHands.Grip(XRNode.LeftHand), rGrip = XRHands.Grip(XRNode.RightHand);
        bool lTrigger = XRHands.Trigger(XRNode.LeftHand), rTrigger = XRHands.Trigger(XRNode.RightHand);
        bool lEdge = lTrigger && !_lastLeftTrigger, rEdge = rTrigger && !_lastRightTrigger;
        _lastLeftTrigger = lTrigger; _lastRightTrigger = rTrigger;

        if (_grabbed == null)
        {
            foreach (var board in Plugin.Boards.All)
            {
                if (board.OwnerActor != PhotonBridge.LocalActor) continue;
                if (!board.Locked && lGrip && XRHands.TryPose(XRNode.LeftHand, out var lp, out var lr) && Vector3.Distance(lp, board.transform.position) < 0.65f)
                { BeginGrab(board, XRNode.LeftHand, lp, lr); break; }
                if (!board.Locked && rGrip && XRHands.TryPose(XRNode.RightHand, out var rp, out var rr) && Vector3.Distance(rp, board.transform.position) < 0.65f)
                { BeginGrab(board, XRNode.RightHand, rp, rr); break; }
                bool leftNearCpu = lEdge && XRHands.TryPose(XRNode.LeftHand, out lp, out _) && Vector3.Distance(lp, board.CpuButton.position) < 0.12f;
                bool rightNearCpu = rEdge && XRHands.TryPose(XRNode.RightHand, out rp, out _) && Vector3.Distance(rp, board.CpuButton.position) < 0.12f;
                if (leftNearCpu || rightNearCpu) { board.ToggleCpu(); break; }
                bool leftNearTimer = lEdge && XRHands.TryPose(XRNode.LeftHand, out lp, out _) && Vector3.Distance(lp, board.TimerButton.position) < 0.12f;
                bool rightNearTimer = rEdge && XRHands.TryPose(XRNode.RightHand, out rp, out _) && Vector3.Distance(rp, board.TimerButton.position) < 0.12f;
                if (leftNearTimer || rightNearTimer) { board.ToggleClock(); break; }
                if ((lEdge && XRHands.TryPose(XRNode.LeftHand, out lp, out _) && Vector3.Distance(lp, board.LockButton.position) < 0.12f) ||
                    (rEdge && XRHands.TryPose(XRNode.RightHand, out rp, out _) && Vector3.Distance(rp, board.LockButton.position) < 0.12f))
                { board.SetLocked(!board.Locked); Plugin.Boards.SendLock(board); break; }
            }
        }
        else
        {
            bool grip = _grabHand == XRNode.LeftHand ? lGrip : rGrip;
            if (!grip) _grabbed = null;
            else if (XRHands.TryPose(_grabHand, out var handPos, out var handRot))
            {
                _grabbed.transform.SetPositionAndRotation(handPos + handRot * _grabOffset, handRot * _grabRotOffset);
                if (Time.time - _lastPose > 0.05f) { Plugin.Boards.SendPose(_grabbed); _lastPose = Time.time; }
            }
        }
    }

    private void HandlePieces()
    {
        if (_grabbed != null) return;
        foreach (var board in Plugin.Boards.All)
        {
            if (board.PromotionPanel == null) continue;
            bool lClick = XRHands.Trigger(XRNode.LeftHand), rClick = XRHands.Trigger(XRNode.RightHand);
            if (lClick && XRHands.TryPose(XRNode.LeftHand, out var lpos, out _) && board.ChoosePromotion(lpos, out _)) return;
            if (rClick && XRHands.TryPose(XRNode.RightHand, out var rpos, out _) && board.ChoosePromotion(rpos, out _)) return;
        }
        bool lGrip = XRHands.Grip(XRNode.LeftHand);
        bool rGrip = XRHands.Grip(XRNode.RightHand);
        if (_grabbedPiece == null)
        {
            foreach (var board in Plugin.Boards.All)
            foreach (var piece in board.Pieces)
            {
                if (piece.HeldByActor != -1 && piece.HeldByActor != PhotonBridge.LocalActor) continue;
                if (lGrip && XRHands.TryPose(XRNode.LeftHand, out var lp, out var lr) && Vector3.Distance(lp, piece.transform.position) < 0.12f)
                { BeginPieceGrab(piece, XRNode.LeftHand, lp, lr); return; }
                if (rGrip && XRHands.TryPose(XRNode.RightHand, out var rp, out var rr) && Vector3.Distance(rp, piece.transform.position) < 0.12f)
                { BeginPieceGrab(piece, XRNode.RightHand, rp, rr); return; }
            }
            return;
        }
        bool grip = _grabHand == XRNode.LeftHand ? lGrip : rGrip;
        if (!grip)
        {
            var piece = _grabbedPiece;
            int destination = piece.Board.SquareFromWorld(piece.transform.position);
            bool accepted = piece.Board.TryPlacePiece(piece, destination);
            if (!accepted)
            {
                piece.transform.localPosition = piece.Board.SquareLocal(piece.CurrentSquare % 8, piece.CurrentSquare / 8);
                piece.transform.localRotation = Quaternion.identity;
            }
            piece.HeldByActor = -1;
            Plugin.Boards.SendPiecePose(piece, false);
            _grabbedPiece = null;
            return;
        }
        if (XRHands.TryPose(_grabHand, out var handPos, out var handRot))
        {
            _grabbedPiece.transform.SetPositionAndRotation(handPos + handRot * _grabOffset, handRot * _grabRotOffset);
            if (Time.time - _lastPose > 0.05f)
            {
                Plugin.Boards.SendPiecePose(_grabbedPiece, true);
                _lastPose = Time.time;
            }
        }
    }

    private void BeginPieceGrab(ChessPieceView piece, XRNode hand, Vector3 pos, Quaternion rot)
    {
        _grabbedPiece = piece;
        _grabHand = hand;
        piece.SetHeldBy(PhotonBridge.LocalActor);
        _grabOffset = Quaternion.Inverse(rot) * (piece.transform.position - pos);
        _grabRotOffset = Quaternion.Inverse(rot) * piece.transform.rotation;
        Plugin.Boards.SendPiecePose(piece, true);
    }

    private void BeginGrab(ChessBoardView board, XRNode hand, Vector3 pos, Quaternion rot)
    {
        _grabbed = board; _grabHand = hand;
        _grabOffset = Quaternion.Inverse(rot) * (board.transform.position - pos);
        _grabRotOffset = Quaternion.Inverse(rot) * board.transform.rotation;
    }
}
