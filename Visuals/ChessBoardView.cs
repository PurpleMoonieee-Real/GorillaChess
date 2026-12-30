using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using GorillaChess.Gameplay;
using GorillaChess.Networking;

namespace GorillaChess.Visuals;

internal sealed class ChessBoardView : MonoBehaviour
{
    internal int BoardId;
    internal int OwnerActor;
    internal int WhiteActor;
    internal int BlackActor = -1;
    internal bool Locked;
    internal Transform LockButton = null!;
    internal Transform Surface = null!;
    internal Transform TimerButton = null!;
    internal Transform CpuButton = null!;
    internal ChessMatch Match = new();
    internal PromotionPanelView? PromotionPanel;
    internal ChessPieceView? PromotionPawn;
    private TextMesh _clockText = null!;
    internal const float BoardSize = 0.72f;
    private Material _light = null!;
    private Material _dark = null!;
    private Material _buttonBrown = null!;
    private TextMesh _lockIcon = null!;
    private TextMesh _cpuIcon = null!;
    internal bool CpuEnabled { get; private set; }
    private bool _cpuThinking;
    private readonly Dictionary<int, ChessPieceView> _pieces = new();
    internal IEnumerable<ChessPieceView> Pieces => _pieces.Values;

    internal void Build()
    {
        _light = Mat(new Color(0.78f, 0.69f, 0.56f));
        _dark = Mat(new Color(0.34f, 0.22f, 0.14f));
        _buttonBrown = Mat(new Color(0.34f, 0.21f, 0.12f));
        var baseObj = Cube("ChessboardBase", transform, new Vector3(0, -0.035f, 0), new Vector3(0.82f, 0.07f, 0.82f), _dark);
        Surface = baseObj.transform;
        for (int rank = 0; rank < 8; rank++)
        for (int file = 0; file < 8; file++)
        {
            var mat = ((rank + file) & 1) == 1 ? _light : _dark; // h1 is light; a1 is dark.
            Cube($"Square_{file}_{rank}", transform,
                new Vector3((file - 3.5f) * 0.1f, 0.005f, (rank - 3.5f) * 0.1f),
                new Vector3(0.099f, 0.012f, 0.099f), mat);
        }
        // Physical walnut-brown side buttons with readable raised glyph labels.
        var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
        button.name = "GorillaChess_LockButton";
        button.transform.SetParent(transform, false);
        button.transform.localPosition = new Vector3(0, 0.025f, -0.435f);
        button.transform.localScale = new Vector3(0.105f, 0.025f, 0.105f);
        button.GetComponent<Renderer>().material = _buttonBrown;
        LockButton = button.transform;
        _lockIcon = CreateButtonIcon(button.transform, "LOCK", "GorillaChess_LockIcon");

        var timer = GameObject.CreatePrimitive(PrimitiveType.Cube);
        timer.name = "GorillaChess_TimerButton";
        timer.transform.SetParent(transform, false);
        timer.transform.localPosition = new Vector3(0.13f, 0.025f, -0.435f);
        timer.transform.localScale = new Vector3(0.09f, 0.025f, 0.09f);
        timer.GetComponent<Renderer>().material = _buttonBrown;
        TimerButton = timer.transform;
        CreateButtonIcon(timer.transform, "CLOCK", "GorillaChess_TimerIcon");

        var cpu = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cpu.name = "GorillaChess_CpuButton";
        cpu.transform.SetParent(transform, false);
        cpu.transform.localPosition = new Vector3(0.25f, 0.025f, -0.435f);
        cpu.transform.localScale = new Vector3(0.105f, 0.025f, 0.105f);
        cpu.GetComponent<Renderer>().material = _buttonBrown;
        CpuButton = cpu.transform;
        _cpuIcon = CreateButtonIcon(cpu.transform, "CPU", "GorillaChess_CpuIcon");
        var clock = new GameObject("GorillaChess_ClockText").AddComponent<TextMesh>();
        clock.transform.SetParent(transform, false);
        clock.transform.localPosition = new Vector3(0, 0.11f, -0.48f);
        clock.transform.localRotation = Quaternion.Euler(90, 0, 0);
        clock.characterSize = 0.025f; clock.fontSize = 64; clock.anchor = TextAnchor.MiddleCenter;
        _clockText = clock;
        Match.Changed += RefreshClock;
        BuildPieces();
        SetLocked(false);
    }

    private void BuildPieces()
    {
        for (int file = 0; file < 8; file++)
        {
            MakePiece(file, 1, true, true);
            MakePiece(file, 6, false, true);
        }
        int[] back = { 0, 1, 2, 3, 4, 2, 1, 0 };
        for (int file = 0; file < 8; file++)
        {
            MakePiece(file, 0, true, false, back[file]);
            MakePiece(file, 7, false, false, back[file]);
        }
    }

    private void MakePiece(int file, int rank, bool white, bool pawn, int kind = 0)
    {
        int pieceId = rank * 8 + file;
        var root = new GameObject($"Piece_{file}_{rank}");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = SquareLocal(file, rank);
        var mat = Mat(white ? new Color(0.93f, 0.91f, 0.86f) : new Color(0.12f, 0.10f, 0.14f));
        var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stem.transform.SetParent(root.transform, false);
        stem.transform.localPosition = new Vector3(0, pawn ? 0.025f : 0.035f, 0);
        stem.transform.localScale = new Vector3(0.045f, pawn ? 0.025f : 0.035f, 0.045f);
        stem.GetComponent<Renderer>().material = mat;
        var top = GameObject.CreatePrimitive(kind == 1 ? PrimitiveType.Cube : PrimitiveType.Sphere);
        top.transform.SetParent(root.transform, false);
        top.transform.localPosition = new Vector3(0, pawn ? 0.065f : 0.095f, 0);
        top.transform.localScale = Vector3.one * (pawn ? 0.035f : 0.05f);
        top.GetComponent<Renderer>().material = mat;
        foreach (var col in root.GetComponentsInChildren<Collider>()) UnityEngine.Object.Destroy(col);
        var piece = root.AddComponent<ChessPieceView>();
        piece.Initialize(this, pieceId, white);
        _pieces[pieceId] = piece;
    }

    internal bool TryGetPiece(int pieceId, out ChessPieceView piece) => _pieces.TryGetValue(pieceId, out piece!);

    internal void ReceivePiecePose(int pieceId, int senderActor, Vector3 position, Quaternion rotation, bool held)
    {
        if (!_pieces.TryGetValue(pieceId, out var piece)) return;
        if (held)
        {
            if (piece.HeldByActor != -1 && piece.HeldByActor != senderActor) return;
            piece.SetHeldBy(senderActor);
        }
        else
        {
            if (piece.HeldByActor != -1 && piece.HeldByActor != senderActor) return;
            piece.HeldByActor = -1;
        }
        piece.transform.SetPositionAndRotation(position, rotation);
        if (!held) piece.CurrentSquare = SquareFromWorld(position);
    }

    internal int SquareFromWorld(Vector3 world)
    {
        Vector3 local=transform.InverseTransformPoint(world);
        int file=Mathf.Clamp(Mathf.RoundToInt(local.x/0.1f+3.5f),0,7);
        int rank=Mathf.Clamp(Mathf.RoundToInt(local.z/0.1f+3.5f),0,7);
        return rank*8+file;
    }

    internal void ApplyRemoteFen(string fen)
    {
        Match.ApplyRemoteFen(fen);
        var claimed=new HashSet<int>();
        var remove=new List<int>();
        foreach(var pair in _pieces)
        {
            var piece=pair.Value;
            int sign=piece.IsWhite?1:-1;
            int code=Match.Position.At(piece.CurrentSquare);
            if(code!=0 && Math.Sign(code)==sign)
            {
                claimed.Add(piece.CurrentSquare);
                piece.PieceCode=Math.Abs(code);
                piece.transform.localPosition=SquareLocal(piece.CurrentSquare%8,piece.CurrentSquare/8);
                continue;
            }
            int replacement=-1;
            for(int sq=0;sq<64;sq++)
                if(!claimed.Contains(sq) && Math.Sign(Match.Position.At(sq))==sign &&
                   Math.Abs(Match.Position.At(sq))==piece.PieceCode)
                { replacement=sq; break; }
            if(replacement<0) remove.Add(pair.Key);
            else
            {
                piece.CurrentSquare=replacement; claimed.Add(replacement);
                piece.transform.localPosition=SquareLocal(replacement%8,replacement/8);
            }
        }
        foreach(int id in remove){if(_pieces.TryGetValue(id,out var victim))Destroy(victim.gameObject);_pieces.Remove(id);}
    }

    internal Vector3 SquareLocal(int file, int rank) =>
        new Vector3((Mathf.Clamp(file, 0, 7) - 3.5f) * 0.1f, 0.018f, (Mathf.Clamp(rank, 0, 7) - 3.5f) * 0.1f);

    internal void SnapPiece(ChessPieceView piece)
    {
        Vector3 local = transform.InverseTransformPoint(piece.transform.position);
        int file = Mathf.Clamp(Mathf.RoundToInt(local.x / 0.1f + 3.5f), 0, 7);
        int rank = Mathf.Clamp(Mathf.RoundToInt(local.z / 0.1f + 3.5f), 0, 7);
        piece.transform.localPosition = SquareLocal(file, rank);
        piece.transform.localRotation = Quaternion.identity;
    }

    private void Update()
    {
        Match.Tick(Time.deltaTime);
        if (_clockText != null)
            _clockText.text = Match.Clock.Enabled
                ? $"{Match.Status}\nW {Match.Clock.WhiteText}   B {Match.Clock.BlackText}"
                : Match.Status + "\nCLOCK OFF";
    }

    internal void ToggleClock()
    {
        if (OwnerActor != PhotonBridge.LocalActor) return;
        Match.ToggleClock();
        PhotonBridge.SendClock(BoardId, OwnerActor, Match.Clock.Enabled);
    }

    internal void ToggleCpu()
    {
        if (OwnerActor != PhotonBridge.LocalActor || BlackActor != -1) return;
        CpuEnabled = !CpuEnabled;
        if (_cpuIcon != null) _cpuIcon.text = CpuEnabled ? "CPU ON" : "CPU";
        if (CpuEnabled && Match.Turn == -1) StartCoroutine(PlayCpuMoveRoutine());
    }

    private System.Collections.IEnumerator PlayCpuMoveRoutine()
    {
        if (_cpuThinking || !CpuEnabled || OwnerActor != PhotonBridge.LocalActor || Match.Turn != -1)
            yield break;
        _cpuThinking = true;
        try
        {
            if (Plugin.Stockfish.ExecutablePath == null)
            {
                Plugin.Stockfish.EnsureInstalled();
                while (Plugin.Stockfish.IsInstalling) yield return null;
            }
            if (Plugin.Stockfish.ExecutablePath == null) yield break;

            string fen = Match.Position.ToFen();
            int difficulty = Mathf.Clamp(Plugin.CpuDifficulty.Value, 1, 5);
            int[] skillLevels = { 0, 3, 7, 12, 18 };
            int[] moveTimes = { 250, 400, 700, 1200, 2000 };
            string? bestMove = null;
            bool finished = false;
            yield return Plugin.Stockfish.FindBestMoveRoutine(fen, skillLevels[difficulty - 1], moveTimes[difficulty - 1], value =>
            {
                bestMove = value;
                finished = true;
            });
            if (!finished || string.IsNullOrEmpty(bestMove) || bestMove == "0000" || !CpuEnabled) yield break;
            if (bestMove.Length < 4) yield break;

            int from = ParseSquare(bestMove.Substring(0, 2));
            int to = ParseSquare(bestMove.Substring(2, 2));
            if (from < 0 || to < 0) yield break;
            int promotion = 0;
            if (bestMove.Length >= 5)
            {
                switch (char.ToLowerInvariant(bestMove[4]))
                {
                    case 'q': promotion = 5; break;
                    case 'r': promotion = 4; break;
                    case 'b': promotion = 3; break;
                    case 'n': promotion = 2; break;
                }
            }
            var mover = _pieces.Values.FirstOrDefault(piece => piece.CurrentSquare == from && !piece.IsWhite);
            if (mover == null || !Match.TryMove(from, to, promotion)) yield break;
            ApplyAcceptedMove(mover, from, to, promotion, false);
        }
        finally
        {
            _cpuThinking = false;
        }
    }

    private static int ParseSquare(string square)
    {
        if (square.Length != 2 || square[0] < 'a' || square[0] > 'h' || square[1] < '1' || square[1] > '8') return -1;
        return (square[1] - '1') * 8 + square[0] - 'a';
    }

    internal bool TryPlacePiece(ChessPieceView piece, int toSquare)
    {
        if (piece.HeldByActor != PhotonBridge.LocalActor) return false;
        int actor = PhotonBridge.LocalActor;
        bool isOwner = actor == OwnerActor;
        bool isWhiteTurn = Match.Turn == 1;

        // The spawner is White. The first valid Black move claims the Black seat.
        if (isOwner)
        {
            if (!isWhiteTurn || !piece.IsWhite) return false;
        }
        else
        {
            if (isWhiteTurn || piece.IsWhite) return false;
            if (BlackActor != -1 && BlackActor != actor) return false;
        }

        int fromSquare = piece.CurrentSquare;
        if (!Match.TryMove(fromSquare, toSquare)) return false;
        if (Match.PendingPromotion.HasValue)
        {
            PromotionPawn = piece;
            if (PromotionPanel != null) Destroy(PromotionPanel.gameObject);
            var panel = new GameObject("GorillaChess_PromotionPanel");
            PromotionPanel = panel.AddComponent<PromotionPanelView>();
            PromotionPanel.Build(this, piece);
            return true;
        }

        ApplyAcceptedMove(piece, fromSquare, toSquare, 0, !isOwner);
        return true;
    }

    internal bool ChoosePromotion(Vector3 handPosition, out bool chosen)
    {
        chosen = false;
        if (PromotionPanel == null || PromotionPawn == null || !PromotionPanel.TrySelect(handPosition, out int code)) return false;
        var pawn = PromotionPawn;
        var move = Match.PendingPromotion;
        if (!move.HasValue || !Match.ChoosePromotion(code)) return false;
        bool remoteRequest = PhotonBridge.LocalActor != OwnerActor;
        ApplyAcceptedMove(pawn, move.Value.From, move.Value.To, code, remoteRequest);
        Destroy(PromotionPanel.gameObject); PromotionPanel = null; PromotionPawn = null;
        chosen = true; return true;
    }

    /// <summary>Called only on the board owner after a remote player's Photon move request.</summary>
    internal bool HandleRemoteMoveRequest(int senderActor, int from, int to, int promotion)
    {
        if (PhotonBridge.LocalActor != OwnerActor || senderActor == OwnerActor || CpuEnabled) return false;
        bool accepted = false;
        if (Match.Turn == -1 && Math.Sign(Match.Position.At(from)) == -1 &&
            (BlackActor == -1 || BlackActor == senderActor))
        {
            var mover = _pieces.Values.FirstOrDefault(x => x.CurrentSquare == from && !x.IsWhite);
            if (mover != null && Match.TryMove(from, to, promotion))
            {
                if (Match.PendingPromotion.HasValue)
                {
                    Match.CancelPromotion(); // Remote promotion must include its selected piece code.
                }
                else
                {
                    if (BlackActor == -1)
                    {
                        BlackActor = senderActor;
                        PhotonBridge.SendBlackAssignment(BoardId, OwnerActor, BlackActor);
                    }
                    ApplyAcceptedMove(mover, from, to, promotion, false);
                    accepted = true;
                }
            }
        }

        // Always return the owner's authoritative position. This also rolls back an
        // optimistic opponent-side visual move when the request was rejected.
        if (!accepted) PhotonBridge.SendMove(BoardId, OwnerActor, Match.Position.ToFen());
        return accepted;
    }

    internal void SetBlackActor(int ownerActor, int blackActor)
    {
        if (ownerActor != OwnerActor) return;
        BlackActor = blackActor;
    }

    private void ApplyAcceptedMove(ChessPieceView mover, int from, int to, int promotion, bool sendRequest)
    {
        int movingKind = mover.PieceCode;
        // Move castling rook before reconciling captured pieces.
        if (movingKind == 6 && Math.Abs(to-from)==2)
        {
            int rookFrom = to > from ? from+3 : from-4;
            int rookTo = to > from ? from+1 : from-1;
            foreach (var rook in _pieces.Values)
                if (rook.CurrentSquare == rookFrom)
                { rook.CurrentSquare=rookTo; rook.transform.localPosition=SquareLocal(rookTo%8,rookTo/8); break; }
        }

        var remove = new List<int>();
        foreach (var pair in _pieces)
        {
            var view = pair.Value;
            if (view == mover) continue;
            int code = Match.Position.At(view.CurrentSquare);
            if (code == 0 || Math.Sign(code) != (view.IsWhite ? 1 : -1)) remove.Add(pair.Key);
        }
        foreach (int id in remove)
        {
            if (_pieces.TryGetValue(id, out var victim)) Destroy(victim.gameObject);
            _pieces.Remove(id);
        }

        mover.CurrentSquare=to;
        if (promotion != 0) mover.PieceCode=promotion;
        mover.transform.localPosition=SquareLocal(to%8,to/8);
        mover.transform.localRotation=Quaternion.identity;
        if (sendRequest)
            PhotonBridge.SendMoveRequest(BoardId, from, to, promotion);
        else
            PhotonBridge.SendMove(BoardId, OwnerActor, Match.Position.ToFen());

        if (CpuEnabled && !sendRequest && OwnerActor == PhotonBridge.LocalActor && Match.Turn == -1)
            StartCoroutine(PlayCpuMoveRoutine());
    }

    private void RefreshClock() { }

    internal bool TryToggleClockAt(Vector3 handPosition)
    {
        if (OwnerActor != PhotonBridge.LocalActor) return false;
        if (Vector3.Distance(handPosition, TimerButton.position) > 0.12f) return false;
        ToggleClock(); return true;
    }

    internal void SetLocked(bool value)
    {
        Locked = value;
        if (LockButton != null)
        {
            LockButton.localScale = new Vector3(0.105f, 0.025f, 0.105f) * (value ? 0.94f : 1f);
            if (_lockIcon != null) _lockIcon.text = value ? "LOCK" : "OPEN";
        }
    }

    private static TextMesh CreateButtonIcon(Transform button, string glyph, string objectName)
    {
        var labelObject = new GameObject(objectName);
        // Parent labels to the board, not the thin button cube, so the button's
        // flattened Y scale cannot squash the text. Position just above its top face.
        Transform board = button.parent != null ? button.parent : button;
        labelObject.transform.SetParent(board, false);
        labelObject.transform.localPosition = button.localPosition +
            Vector3.up * (button.localScale.y * 0.5f + 0.002f);
        labelObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        labelObject.transform.localScale = Vector3.one;
        var label = labelObject.AddComponent<TextMesh>();
        label.text = glyph;
        label.fontSize = 72;
        label.characterSize = 0.025f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = new Color(1f, 0.91f, 0.75f);
        return label;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = mat;
        return go;
    }

    private static Material Mat(Color c)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                     Shader.Find("Sprites/Default") ??
                     Shader.Find("Standard") ??
                     Shader.Find("Hidden/InternalErrorShader");
        var m = new Material(shader);
        m.color = c;
        return m;
    }
}
