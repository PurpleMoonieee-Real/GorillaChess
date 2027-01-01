using System;

using System.Collections.Generic;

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

    private float _lastInputDiagnostic;

    private readonly HashSet<string> _touchingBoardButtons = new HashSet<string>();

    private const float ButtonHoldSeconds = 3f;

    private const float ButtonRadius = 0.035f;



    private void Update()

    {

        if (Time.time - _lastInputDiagnostic > 10f)

        {

            Plugin.Log.LogInfo("XR interaction status: room=" + PhotonBridge.InRoom + ", actor=" +

                PhotonBridge.LocalActor + ", leftGrip=" + XRHands.Grip(XRNode.LeftHand) +

                ", rightGrip=" + XRHands.Grip(XRNode.RightHand) + ", leftPose=" +

                XRHands.TryPose(XRNode.LeftHand, out _, out _) + ", rightPose=" +

                XRHands.TryPose(XRNode.RightHand, out _, out _) + ".");

            _lastInputDiagnostic = Time.time;

        }

        VRRig? rig = VRRig.LocalRig;

        if (rig == null || rig.leftHandTransform == null)

        {

            HandleBoards();

            HandlePieces();

            return;

        }



        EnsureWristButton();



        Transform hand = rig.leftHandTransform;

        Vector3 buttonPosition = hand.TransformPoint(new Vector3(0f, 0.045f, 0.015f));

        Quaternion buttonRotation = hand.rotation;

        _wristButton!.transform.SetPositionAndRotation(buttonPosition, buttonRotation);



        Transform? fingertip = rig.rightIndex != null ? rig.rightIndex.fingerBone3 : null;

        bool fingerTouching = fingertip != null &&

            Vector3.Distance(fingertip.position, buttonPosition) <= ButtonRadius;



        if (fingerTouching)

        {

            _hold += Time.deltaTime;

            float pulse = 1f + Mathf.PingPong(_hold * 2f, 0.08f);

            _wristButton.transform.localScale = Vector3.one * pulse;



            if (_hold >= ButtonHoldSeconds && !_spawnedThisHold)

            {

                Camera camera = Camera.main;

                if (camera != null)

                {

                    Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;

                    if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;

                    Vector3 spawnPosition = buttonPosition + hand.forward * 0.65f;

                    Plugin.Boards.SpawnLocal(

                        spawnPosition,

                        Quaternion.LookRotation(forward, Vector3.up),

                        PhotonBridge.LocalActor);

                    _spawnedThisHold = true;

                }

            }

        }

        else

        {

            _hold = 0f;

            _spawnedThisHold = false;

            _wristButton.transform.localScale = Vector3.one;

        }



        HandleBoards();

        HandlePieces();

    }



    private void EnsureWristButton()

    {

        if (_wristButton != null) return;



        _wristButton = new GameObject("GorillaChess_WristSpawnButton");

        _wristButton.transform.localScale = Vector3.one;



        MeshFilter filter = _wristButton.AddComponent<MeshFilter>();

        MeshRenderer renderer = _wristButton.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();

        Vector3[] vertices = new Vector3[14];

        const float radius = 0.015f;

        const float halfHeight = 0.005f;



        for (int i = 0; i < 6; i++)

        {

            float angle = Mathf.PI / 3f * i + Mathf.PI / 6f;

            float x = Mathf.Cos(angle) * radius;

            float z = Mathf.Sin(angle) * radius;

            vertices[i] = new Vector3(x, halfHeight, z);

            vertices[i + 6] = new Vector3(x, -halfHeight, z);

        }



        vertices[12] = new Vector3(0f, halfHeight, 0f);

        vertices[13] = new Vector3(0f, -halfHeight, 0f);



        int[] triangles = new int[72];

        int t = 0;

        for (int i = 0; i < 6; i++)

        {

            int next = (i + 1) % 6;

            triangles[t++] = 12;

            triangles[t++] = next;

            triangles[t++] = i;



            triangles[t++] = 13;

            triangles[t++] = i + 6;

            triangles[t++] = next + 6;

            triangles[t++] = i;

            triangles[t++] = i + 6;

            triangles[t++] = next + 6;

            triangles[t++] = i;

            triangles[t++] = next + 6;

            triangles[t++] = next;

        }



        mesh.vertices = vertices;

        mesh.triangles = triangles;

        mesh.RecalculateNormals();

        filter.sharedMesh = mesh;



        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ??

                        Shader.Find("Standard") ??

                        Shader.Find("Sprites/Default") ??

                        Shader.Find("Hidden/InternalErrorShader");

        Material material = new Material(shader);

        material.color = new Color(0.34f, 0.21f, 0.12f);

        if (material.HasProperty("_Cull")) material.SetInt("_Cull", 0);

        renderer.material = material;



        GameObject labelObject = new GameObject("GorillaChess_WristButtonIcon");

        labelObject.transform.SetParent(_wristButton.transform, false);

        labelObject.transform.localPosition = new Vector3(0f, halfHeight + 0.0005f, 0f);

        labelObject.transform.localRotation = Quaternion.FromToRotation(Vector3.back, Vector3.up);

        labelObject.transform.localScale = Vector3.one;



        _wristButtonLabel = labelObject.AddComponent<TextMesh>();

        Font builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (builtinFont != null) _wristButtonLabel.font = builtinFont;

        _wristButtonLabel.text = builtinFont != null && builtinFont.HasCharacter('♟') ? "♟" : "C";

        _wristButtonLabel.fontSize = 48;

        _wristButtonLabel.characterSize = 0.008f;

        _wristButtonLabel.anchor = TextAnchor.MiddleCenter;

        _wristButtonLabel.alignment = TextAlignment.Center;

        _wristButtonLabel.color = new Color(1f, 0.91f, 0.75f);

    }



    private void HandleBoards()

    {

        if (_grabbedPiece != null) return;

        bool lGrip = XRHands.Grip(XRNode.LeftHand), rGrip = XRHands.Grip(XRNode.RightHand);

        bool lTrigger = XRHands.Trigger(XRNode.LeftHand), rTrigger = XRHands.Trigger(XRNode.RightHand);

        _lastLeftTrigger = lTrigger; _lastRightTrigger = rTrigger;



        if (_grabbed == null)

        {

            bool leftPiecePriority = lGrip && XRHands.TryPose(XRNode.LeftHand, out var leftPosition, out _) &&

                HasAnyPieceInReach(leftPosition, XRNode.LeftHand);

            bool rightPiecePriority = rGrip && XRHands.TryPose(XRNode.RightHand, out var rightPosition, out _) &&

                HasAnyPieceInReach(rightPosition, XRNode.RightHand);





            foreach (var board in Plugin.Boards.All)

            {

                bool isOwner = board.OwnerActor == PhotonBridge.LocalActor;

                VRRig? localRig = VRRig.LocalRig;

                Transform? leftTip = localRig != null && localRig.leftIndex != null ? localRig.leftIndex.fingerBone3 : null;

                Transform? rightTip = localRig != null && localRig.rightIndex != null ? localRig.rightIndex.fingerBone3 : null;

                bool cpuTouch = TouchButton(board, "CPU", board.CpuButton, leftTip) | TouchButton(board, "CPU", board.CpuButton, rightTip);

                bool timerTouch = TouchButton(board, "TIMER", board.TimerButton, leftTip) | TouchButton(board, "TIMER", board.TimerButton, rightTip);

                bool resetTouch = TouchButton(board, "RESET", board.ResetButton, leftTip) | TouchButton(board, "RESET", board.ResetButton, rightTip);

                bool whiteClockTouch = TouchButton(board, "WHITE_CLOCK", board.WhiteClockButton, leftTip) |

                    TouchButton(board, "WHITE_CLOCK", board.WhiteClockButton, rightTip);

                bool blackClockTouch = TouchButton(board, "BLACK_CLOCK", board.BlackClockButton, leftTip) |

                    TouchButton(board, "BLACK_CLOCK", board.BlackClockButton, rightTip);

                bool bulletPreset = TouchButton(board, "CLOCK_BULLET", board.BulletClockButton, leftTip) |

                    TouchButton(board, "CLOCK_BULLET", board.BulletClockButton, rightTip) |

                    TriggerButton(board, "CLOCK_BULLET_L", board.BulletClockButton, XRNode.LeftHand, lTrigger) |

                    TriggerButton(board, "CLOCK_BULLET_R", board.BulletClockButton, XRNode.RightHand, rTrigger);

                bool fiveMinutePreset = TouchButton(board, "CLOCK_5M", board.FiveMinuteClockButton, leftTip) |

                    TouchButton(board, "CLOCK_5M", board.FiveMinuteClockButton, rightTip) |

                    TriggerButton(board, "CLOCK_5M_L", board.FiveMinuteClockButton, XRNode.LeftHand, lTrigger) |

                    TriggerButton(board, "CLOCK_5M_R", board.FiveMinuteClockButton, XRNode.RightHand, rTrigger);

                bool tenMinutePreset = TouchButton(board, "CLOCK_10M", board.TenMinuteClockButton, leftTip) |

                    TouchButton(board, "CLOCK_10M", board.TenMinuteClockButton, rightTip) |

                    TriggerButton(board, "CLOCK_10M_L", board.TenMinuteClockButton, XRNode.LeftHand, lTrigger) |

                    TriggerButton(board, "CLOCK_10M_R", board.TenMinuteClockButton, XRNode.RightHand, rTrigger);

                bool twentyMinutePreset = TouchButton(board, "CLOCK_20M", board.TwentyMinuteClockButton, leftTip) |

                    TouchButton(board, "CLOCK_20M", board.TwentyMinuteClockButton, rightTip) |

                    TriggerButton(board, "CLOCK_20M_L", board.TwentyMinuteClockButton, XRNode.LeftHand, lTrigger) |

                    TriggerButton(board, "CLOCK_20M_R", board.TwentyMinuteClockButton, XRNode.RightHand, rTrigger);

                bool lockTouch = TouchButton(board, "LOCK", board.LockButton, leftTip) | TouchButton(board, "LOCK", board.LockButton, rightTip);

                bool leftNearCpu = TriggerButton(board, "CPU_L", board.CpuButton, XRNode.LeftHand, lTrigger);

                bool rightNearCpu = TriggerButton(board, "CPU_R", board.CpuButton, XRNode.RightHand, rTrigger);

                bool leftNearReset = TriggerButton(board, "RESET_L", board.ResetButton, XRNode.LeftHand, lTrigger);

                bool rightNearReset = TriggerButton(board, "RESET_R", board.ResetButton, XRNode.RightHand, rTrigger);

                if (cpuTouch || leftNearCpu || rightNearCpu) { board.ToggleCpu(); break; }

                if (bulletPreset || fiveMinutePreset || tenMinutePreset || twentyMinutePreset)

                {

                    if (isOwner)

                        board.SetClockPreset(bulletPreset ? 60f : fiveMinutePreset ? 300f : tenMinutePreset ? 600f : 1200f);

                    break;

                }

                if (resetTouch || leftNearReset || rightNearReset)

                { if (isOwner) board.ResetBoard(); break; }

                bool whitePadLeft = TriggerButton(board, "WHITE_CLOCK_L", board.WhiteClockButton, XRNode.LeftHand, lTrigger);

                bool whitePadRight = TriggerButton(board, "WHITE_CLOCK_R", board.WhiteClockButton, XRNode.RightHand, rTrigger);

                if (whiteClockTouch || whitePadLeft || whitePadRight)

                { board.PressClockSide(PhotonBridge.LocalActor, 1); break; }

                bool blackPadLeft = TriggerButton(board, "BLACK_CLOCK_L", board.BlackClockButton, XRNode.LeftHand, lTrigger);

                bool blackPadRight = TriggerButton(board, "BLACK_CLOCK_R", board.BlackClockButton, XRNode.RightHand, rTrigger);

                if (blackClockTouch || blackPadLeft || blackPadRight)

                { board.PressClockSide(PhotonBridge.LocalActor, -1); break; }

                bool leftNearTimer = TriggerButton(board, "TIMER_L", board.TimerButton, XRNode.LeftHand, lTrigger);

                bool rightNearTimer = TriggerButton(board, "TIMER_R", board.TimerButton, XRNode.RightHand, rTrigger);

                if (timerTouch || leftNearTimer || rightNearTimer) { board.PressClock(PhotonBridge.LocalActor); break; }

                bool leftNearLock = TriggerButton(board, "LOCK_L", board.LockButton, XRNode.LeftHand, lTrigger);

                bool rightNearLock = TriggerButton(board, "LOCK_R", board.LockButton, XRNode.RightHand, rTrigger);

                if (lockTouch ||

                    leftNearLock || rightNearLock)

                { if (isOwner) { board.SetLocked(!board.Locked); Plugin.Boards.SendLock(board); } break; }







                if (isOwner && !board.Locked && lGrip && XRHands.TryPose(XRNode.LeftHand, out var lp, out var lr) &&

                    !leftPiecePriority && Vector3.Distance(lp, board.transform.position) < 0.65f)

                { BeginGrab(board, XRNode.LeftHand, lp, lr); break; }

                if (isOwner && !board.Locked && rGrip && XRHands.TryPose(XRNode.RightHand, out var rp, out var rr) &&

                    !rightPiecePriority && Vector3.Distance(rp, board.transform.position) < 0.65f)

                { BeginGrab(board, XRNode.RightHand, rp, rr); break; }

            }

        }

        else

        {

            bool grip = _grabHand == XRNode.LeftHand ? lGrip : rGrip;

            if (!grip)

            {

                Plugin.Boards.SendPose(_grabbed);

                _grabbed = null;

            }

            else if (XRHands.TryPose(_grabHand, out var handPos, out var handRot))

            {

                _grabbed.transform.SetPositionAndRotation(handPos + handRot * _grabOffset, handRot * _grabRotOffset);

                if (Time.time - _lastPose > 0.05f) { Plugin.Boards.SendPose(_grabbed); _lastPose = Time.time; }

            }

        }

    }



    private bool TouchButton(ChessBoardView board, string buttonName, Transform button, Transform? fingertip)

    {

        if (button == null || fingertip == null) return false;

        string key = board.BoardId + ":" + buttonName + ":" + fingertip.GetInstanceID();

        bool touching = Vector3.Distance(fingertip.position, button.position) <= 0.085f;

        bool entered = touching && !_touchingBoardButtons.Contains(key);

        if (touching) _touchingBoardButtons.Add(key);

        else _touchingBoardButtons.Remove(key);

        return entered;

    }



    private bool TriggerButton(ChessBoardView board, string buttonName, Transform button, XRNode hand, bool pressed)

    {

        string key = board.BoardId + ":" + buttonName;

        bool near = pressed && XRHands.TryPose(hand, out var position, out _) &&

            Vector3.Distance(position, button.position) <= 0.13f;

        bool entered = near && !_touchingBoardButtons.Contains(key);

        if (near) _touchingBoardButtons.Add(key);

        else _touchingBoardButtons.Remove(key);

        return entered;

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







        bool lGrip = XRHands.Grip(XRNode.LeftHand) || XRHands.Trigger(XRNode.LeftHand);

        bool rGrip = XRHands.Grip(XRNode.RightHand) || XRHands.Trigger(XRNode.RightHand);

        if (_grabbedPiece == null)

        {

            foreach (var board in Plugin.Boards.All)

                foreach (var piece in board.Pieces)

                {

                    if (!CanGrabPiece(piece)) continue;

                    VRRig? localRig = VRRig.LocalRig;

                    Transform? leftTip = localRig != null && localRig.leftIndex != null ? localRig.leftIndex.fingerBone3 : null;

                    Transform? rightTip = localRig != null && localRig.rightIndex != null ? localRig.rightIndex.fingerBone3 : null;

                    if (lGrip && XRHands.TryPose(XRNode.LeftHand, out var lp, out var lr) &&

                        IsHandNearPiece(piece, lp, leftTip))

                    { BeginPieceGrab(piece, XRNode.LeftHand, lp, lr); return; }

                    if (rGrip && XRHands.TryPose(XRNode.RightHand, out var rp, out var rr) &&

                        IsHandNearPiece(piece, rp, rightTip))

                    { BeginPieceGrab(piece, XRNode.RightHand, rp, rr); return; }

                }

            return;

        }

        bool grip = _grabHand == XRNode.LeftHand ? lGrip : rGrip;

        if (!grip)

        {

            var piece = _grabbedPiece;

            bool onBoard = piece.Board.TryGetSquareOnBoard(piece.transform.position, out int destination);

            bool accepted = onBoard && piece.Board.TryPlacePiece(piece, destination);

            if (!accepted)

            {

                piece.transform.localPosition = piece.Board.SquareLocal(piece.CurrentSquare % 8, piece.CurrentSquare / 8);

                piece.transform.localRotation = Quaternion.identity;

            }

            piece.HeldByActor = -1;

            Plugin.Boards.SendPiecePose(piece, false);

            piece.Board.ClearLegalMoveHints();

            _grabbedPiece = null;

            return;

        }

        if (XRHands.TryPose(_grabHand, out var handPos, out var handRot))

        {

            ChessPieceView piece = _grabbedPiece;

            piece.transform.SetPositionAndRotation(handPos + handRot * _grabOffset, handRot * _grabRotOffset);

            if (Time.time - _lastPose > 0.05f)

            {

                Plugin.Boards.SendPiecePose(piece, true);

                _lastPose = Time.time;

            }

        }

    }



    private static bool HasAnyPieceInReach(Vector3 handPosition, XRNode hand)

    {

        VRRig? rig = VRRig.LocalRig;

        Transform? fingertip = hand == XRNode.LeftHand

            ? rig != null && rig.leftIndex != null ? rig.leftIndex.fingerBone3 : null

            : rig != null && rig.rightIndex != null ? rig.rightIndex.fingerBone3 : null;

        foreach (ChessBoardView board in Plugin.Boards.All)

            foreach (ChessPieceView piece in board.Pieces)

                if (CanGrabPiece(piece) &&

                    IsHandNearPiece(piece, handPosition, fingertip))

                    return true;

        return false;

    }



    private static bool IsHandNearPiece(ChessPieceView piece, Vector3 handPosition, Transform? fingertip) =>

        piece.Board.IsHandNearPiece(piece, handPosition) ||

        (fingertip != null && piece.Board.IsHandNearPiece(piece, fingertip.position));



    private static bool CanGrabPiece(ChessPieceView piece)

    {

        if (piece.HeldByActor != -1 && piece.HeldByActor != PhotonBridge.LocalActor) return false;

        ChessBoardView board = piece.Board;

        if (!board.Locked) return false;

        if (PhotonBridge.LocalActor == board.OwnerActor) return true;

        return !board.CpuEnabled &&

            (board.BlackActor == -1 || board.BlackActor == PhotonBridge.LocalActor);

    }



    private void BeginPieceGrab(ChessPieceView piece, XRNode hand, Vector3 pos, Quaternion rot)

    {

        _grabbedPiece = piece;

        _grabHand = hand;

        piece.SetHeldBy(PhotonBridge.LocalActor);

        _grabOffset = Quaternion.Inverse(rot) * (piece.transform.position - pos);

        _grabRotOffset = Quaternion.Inverse(rot) * piece.transform.rotation;

        Plugin.Log.LogInfo("Grabbed piece " + piece.PieceId + " on board " + piece.BoardId +

            " with " + hand + " at " + pos + "; board locked=" + piece.Board.Locked +

            ", side to move=" + (piece.Board.Match.Turn == 1 ? "White" : "Black") + ".");

        piece.Board.ShowLegalMoveHints(piece.CurrentSquare);

        Plugin.Boards.SendPiecePose(piece, true);

    }



    private void BeginGrab(ChessBoardView board, XRNode hand, Vector3 pos, Quaternion rot)

    {

        _grabbed = board; _grabHand = hand;

        _grabOffset = Quaternion.Inverse(rot) * (board.transform.position - pos);

        _grabRotOffset = Quaternion.Inverse(rot) * board.transform.rotation;

        Plugin.Log.LogInfo("Grabbed board " + board.BoardId + " with " + hand + " at " + pos + ".");

    }

}
