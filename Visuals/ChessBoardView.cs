using System;

using System.Collections.Generic;

using System.Linq;

using UnityEngine;

using GorillaChess.Chess;

using GorillaChess.Engine;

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

    internal Transform ResetButton = null!;

    internal Transform SetupButton = null!;

    internal Transform WhiteClockButton = null!;

    internal Transform BlackClockButton = null!;

    internal Transform BulletClockButton = null!;

    internal Transform FiveMinuteClockButton = null!;

    internal Transform TenMinuteClockButton = null!;

    internal Transform TwentyMinuteClockButton = null!;

    internal ChessMatch Match = new();

    internal PromotionPanelView? PromotionPanel;

    internal ChessPieceView? PromotionPawn;

    private TextMesh _whiteClockText = null!;

    private TextMesh _blackClockText = null!;

    internal const float BoardSize = 0.72f;

    private Material _light = null!;

    private Material _dark = null!;

    private Material _buttonBrown = null!;

    private Material _legalDotMaterial = null!;

    private Material _legalCaptureMaterial = null!;

    private TextMesh _lockIcon = null!;

    private TextMesh _cpuIcon = null!;

    private TextMesh _setupIcon = null!;

    private TextMesh _setupTurnIcon = null!;

    internal Transform SetupTurnButton = null!;

    private int _setupSideToMove = 1;

    internal bool CpuEnabled { get; private set; }

    private bool _cpuThinking;

    private bool _checkmateKingFallPlayed;

    internal bool SetupMode { get; private set; }

    private int _nextSetupPieceId = 1000;

    private readonly Dictionary<int, ChessPieceView> _pieces = new();

    private readonly List<ChessPieceView> _setupPalettePieces = new();

    private readonly List<GameObject> _setupPaletteDecorations = new();

    private readonly List<GameObject> _legalMoveHints = new();

    internal IEnumerable<ChessPieceView> Pieces => _pieces.Values;

    internal IEnumerable<ChessPieceView> GrabbablePieces => SetupMode

        ? _pieces.Values.Concat(_setupPalettePieces)

        : _pieces.Values;



    internal void Build()

    {

        _light = Mat(new Color(0.78f, 0.69f, 0.56f));

        _dark = Mat(new Color(0.34f, 0.22f, 0.14f));

        _buttonBrown = Mat(new Color(0.34f, 0.21f, 0.12f));

        _legalDotMaterial = Mat(new Color(0.07f, 0.10f, 0.09f));

        _legalCaptureMaterial = Mat(new Color(0.10f, 0.12f, 0.11f));

        var baseObj = Cube("ChessboardBase", transform, new Vector3(0, -0.035f, 0), new Vector3(0.82f, 0.07f, 0.82f), _dark);

        Surface = baseObj.transform;

        for (int rank = 0; rank < 8; rank++)

            for (int file = 0; file < 8; file++)

            {

                var mat = ((rank + file) & 1) == 1 ? _light : _dark;

                Cube($"Square_{file}_{rank}", transform,

                    new Vector3((file - 3.5f) * 0.1f, 0.005f, (rank - 3.5f) * 0.1f),

                    new Vector3(0.099f, 0.012f, 0.099f), mat);

            }

        var button = GameObject.CreatePrimitive(PrimitiveType.Cube);

        button.name = "GorillaChess_LockButton";

        button.transform.SetParent(transform, false);

        button.transform.localPosition = new Vector3(0.09f, 0.025f, -0.50f);

        button.transform.localScale = new Vector3(0.105f, 0.025f, 0.105f);

        FitButtonCollider(button);

        button.GetComponent<Renderer>().material = _buttonBrown;

        LockButton = button.transform;

        _lockIcon = CreateButtonIcon(button.transform, "LOCK", "GorillaChess_LockIcon");



        var timer = GameObject.CreatePrimitive(PrimitiveType.Cube);

        timer.name = "GorillaChess_TimerButton";

        timer.transform.SetParent(transform, false);

        timer.transform.localPosition = new Vector3(0.21f, 0.025f, -0.50f);

        timer.transform.localScale = new Vector3(0.09f, 0.025f, 0.09f);

        FitButtonCollider(timer);

        timer.GetComponent<Renderer>().material = _buttonBrown;

        TimerButton = timer.transform;

        CreateButtonIcon(timer.transform, "TIME", "GorillaChess_TimerIcon");



        var cpu = GameObject.CreatePrimitive(PrimitiveType.Cube);

        cpu.name = "GorillaChess_CpuButton";

        cpu.transform.SetParent(transform, false);

        cpu.transform.localPosition = new Vector3(0.45f, 0.025f, -0.50f);

        cpu.transform.localScale = new Vector3(0.105f, 0.025f, 0.105f);

        FitButtonCollider(cpu);

        cpu.GetComponent<Renderer>().material = _buttonBrown;

        CpuButton = cpu.transform;

        _cpuIcon = CreateButtonIcon(cpu.transform, "CPU", "GorillaChess_CpuIcon");

        var setup = GameObject.CreatePrimitive(PrimitiveType.Cube);

        setup.name = "GorillaChess_SetupButton";

        setup.transform.SetParent(transform, false);

        setup.transform.localPosition = new Vector3(0.57f, 0.025f, -0.50f);

        setup.transform.localScale = new Vector3(0.105f, 0.025f, 0.105f);

        FitButtonCollider(setup);

        setup.GetComponent<Renderer>().material = _buttonBrown;

        SetupButton = setup.transform;

        _setupIcon = CreateButtonIcon(setup.transform, "SETUP", "GorillaChess_SetupIcon");

        var setupTurn = GameObject.CreatePrimitive(PrimitiveType.Cube);

        setupTurn.name = "GorillaChess_SetupTurnButton";

        setupTurn.transform.SetParent(transform, false);

        setupTurn.transform.localPosition = new Vector3(0.69f, 0.025f, -0.50f);

        setupTurn.transform.localScale = new Vector3(0.105f, 0.025f, 0.105f);

        FitButtonCollider(setupTurn);

        setupTurn.GetComponent<Renderer>().material = _buttonBrown;

        SetupTurnButton = setupTurn.transform;

        _setupTurnIcon = CreateButtonIcon(setupTurn.transform, "TURN", "GorillaChess_SetupTurnIcon");

        var reset = GameObject.CreatePrimitive(PrimitiveType.Cube);

        reset.name = "GorillaChess_ResetButton";

        reset.transform.SetParent(transform, false);

        reset.transform.localPosition = new Vector3(0.33f, 0.025f, -0.50f);

        reset.transform.localScale = new Vector3(0.105f, 0.025f, 0.105f);

        FitButtonCollider(reset);

        reset.GetComponent<Renderer>().material = _buttonBrown;

        ResetButton = reset.transform;

        CreateButtonIcon(reset.transform, "RESET", "GorillaChess_ResetIcon");

        BuildClockModel();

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



    internal void ToggleSetupMode()

    {

        if (OwnerActor != PhotonBridge.LocalActor) return;

        if (!SetupMode)

        {

            SetupMode = true;

            _setupSideToMove = Match.Turn;

            SetLocked(true);

            Plugin.Boards.SendLock(this);

            Match.SetClockEnabled(false);

            BuildSetupPalette();

            if (_setupIcon != null) _setupIcon.text = "START";

            if (_setupTurnIcon != null) _setupTurnIcon.text = _setupSideToMove == 1 ? "WHITE" : "BLACK";

            string fen = BuildSetupFen();

            PhotonBridge.SendSetupMode(BoardId, OwnerActor, true, fen);

            SendClockState();

            Plugin.Log.LogInfo("Setup mode enabled for board " + BoardId + ". Drag pieces from the side tray; drop pieces off the board to remove them.");

            return;

        }

        if (!ValidateSetupPosition(out string reason))

        {

            if (_setupIcon != null) _setupIcon.text = "START";

            Plugin.Log.LogWarning("Board " + BoardId + " setup cannot start: " + reason);

            return;

        }

        string finalFen = BuildSetupFen();

        SetupMode = false;

        ClearSetupPalette();

        Match.ApplyRemoteFen(finalFen);

        RebuildPiecesFromPosition();

        Match.SetClockDuration(Match.Clock.InitialSeconds);

        if (_setupIcon != null) _setupIcon.text = "SETUP";

        if (_setupTurnIcon != null) _setupTurnIcon.text = "TURN";

        PhotonBridge.SendSetupMode(BoardId, OwnerActor, false, finalFen);

        SendClockState();

        if (CpuEnabled && Match.Turn == -1 && (!Match.Clock.Enabled || Match.Clock.ActiveColor == -1))

            StartCoroutine(PlayCpuMoveRoutine());

        Plugin.Log.LogInfo("Board " + BoardId + " started from the custom setup position.");

    }



    internal void ToggleSetupTurn()

    {

        if (!SetupMode || OwnerActor != PhotonBridge.LocalActor) return;

        _setupSideToMove = -_setupSideToMove;

        if (_setupTurnIcon != null) _setupTurnIcon.text = _setupSideToMove == 1 ? "WHITE" : "BLACK";

        SyncSetupPosition();

    }



    internal void SetSetupModeRemote(bool enabled, string fen)

    {

        SetupMode = enabled;

        _setupSideToMove = fen.Contains(" b ") ? -1 : 1;

        if (enabled)

        {

            SetLocked(true);

            if (_setupIcon != null) _setupIcon.text = "SETUP";

            if (_setupTurnIcon != null) _setupTurnIcon.text = _setupSideToMove == 1 ? "WHITE" : "BLACK";

            BuildSetupPalette();

        }

        else

        {

            ClearSetupPalette();

            if (_setupIcon != null) _setupIcon.text = "SETUP";

            if (_setupTurnIcon != null) _setupTurnIcon.text = "TURN";

        }

        Match.ApplyRemoteFen(fen);

        RebuildPiecesFromPosition();

    }



    private void BuildSetupPalette()

    {

        ClearSetupPalette();

        GameObject tray = GameObject.CreatePrimitive(PrimitiveType.Cube);

        tray.name = "GorillaChess_SetupTray";

        tray.transform.SetParent(transform, false);

        tray.transform.localPosition = new Vector3(0.76f, -0.012f, 0f);

        tray.transform.localScale = new Vector3(0.38f, 0.022f, 0.78f);

        Collider? trayCollider = tray.GetComponent<Collider>();

        if (trayCollider != null) Destroy(trayCollider);

        tray.GetComponent<Renderer>().material = Mat(new Color(0.12f, 0.09f, 0.07f));

        _setupPaletteDecorations.Add(tray);

        int[] codes = { 6, 5, 4, 3, 2, 1 };

        for (int side = 0; side < 2; side++)

        {

            bool white = side == 0;

            float x = white ? 0.66f : 0.84f;

            for (int index = 0; index < codes.Length; index++)

            {

                float z = (index - 2.5f) * 0.12f;

                Vector3 palettePosition = new Vector3(x, -0.005f, z);

                int paletteId = -1000 - side * 10 - index;

                ChessPieceView source = CreatePieceView(paletteId, -1, white, codes[index], palettePosition, true);

                source.SetupPalettePosition = palettePosition;

                _setupPalettePieces.Add(source);

            }

        }

        CreateSetupPaletteLabel("WHITE", new Vector3(0.66f, 0.002f, -0.39f));

        CreateSetupPaletteLabel("BLACK", new Vector3(0.84f, 0.002f, -0.39f));

    }



    private void CreateSetupPaletteLabel(string text, Vector3 position)

    {

        var labelObject = new GameObject("GorillaChess_SetupPaletteLabel");

        labelObject.transform.SetParent(transform, false);

        labelObject.transform.localPosition = position;

        labelObject.transform.localRotation = Quaternion.FromToRotation(Vector3.back, Vector3.up);

        var label = labelObject.AddComponent<TextMesh>();

        label.text = text;

        label.fontSize = 28;

        label.characterSize = 0.0045f;

        label.anchor = TextAnchor.MiddleCenter;

        label.alignment = TextAlignment.Center;

        label.color = new Color(0.95f, 0.84f, 0.62f);

        _setupPaletteDecorations.Add(labelObject);

    }



    private void ClearSetupPalette()

    {

        foreach (ChessPieceView piece in _setupPalettePieces) if (piece != null) Destroy(piece.gameObject);

        _setupPalettePieces.Clear();

        foreach (GameObject decoration in _setupPaletteDecorations) if (decoration != null) Destroy(decoration);

        _setupPaletteDecorations.Clear();

    }



    internal bool PlaceSetupPieceFromPalette(ChessPieceView source, int square)

    {

        if (!SetupMode || OwnerActor != PhotonBridge.LocalActor || !source.IsSetupPalettePiece) return false;

        if ((uint)square >= 64 || _pieces.Values.Any(piece => piece.CurrentSquare == square)) return false;

        int pieceId = _nextSetupPieceId++;

        ChessPieceView piece = CreatePieceView(pieceId, square, source.IsWhite, source.PieceCode,

            SquareLocal(square % 8, square / 8), false);

        _pieces[pieceId] = piece;

        SyncSetupPosition();

        return true;

    }



    internal bool RemoveSetupPiece(ChessPieceView piece)

    {

        if (!SetupMode || OwnerActor != PhotonBridge.LocalActor || piece.IsSetupPalettePiece ||

            !_pieces.Remove(piece.PieceId)) return false;

        Destroy(piece.gameObject);

        SyncSetupPosition();

        return true;

    }



    private bool PlaceSetupPiece(ChessPieceView piece, int square)

    {

        if (!SetupMode || OwnerActor != PhotonBridge.LocalActor || piece.IsSetupPalettePiece ||

            (uint)square >= 64 || _pieces.Values.Any(other => other != piece && other.CurrentSquare == square))

            return false;

        piece.CurrentSquare = square;

        piece.transform.localPosition = SquareLocal(square % 8, square / 8);

        piece.transform.localRotation = Quaternion.identity;

        SyncSetupPosition();

        return true;

    }



    private void SyncSetupPosition()

    {

        string fen = BuildSetupFen();

        Match.ApplyRemoteFen(fen);

        PhotonBridge.SendMove(BoardId, OwnerActor, fen);

    }



    private string BuildSetupFen()

    {

        var squares = new int[64];

        foreach (ChessPieceView piece in _pieces.Values)

            if ((uint)piece.CurrentSquare < 64) squares[piece.CurrentSquare] = piece.IsWhite ? piece.PieceCode : -piece.PieceCode;

        string[] rows = new string[8];

        for (int rank = 7; rank >= 0; rank--)

        {

            var row = new System.Text.StringBuilder();

            int empty = 0;

            for (int file = 0; file < 8; file++)

            {

                int code = squares[rank * 8 + file];

                if (code == 0) { empty++; continue; }

                if (empty > 0) { row.Append(empty); empty = 0; }

                char letter = Math.Abs(code) switch

                {

                    1 => 'p', 2 => 'n', 3 => 'b', 4 => 'r', 5 => 'q', 6 => 'k', _ => '?'

                };

                row.Append(code > 0 ? char.ToUpperInvariant(letter) : letter);

            }

            if (empty > 0) row.Append(empty);

            rows[7 - rank] = row.ToString();

        }

        return string.Join("/", rows) + (_setupSideToMove == 1 ? " w " : " b ") + "- - 0 1";

    }



    private bool ValidateSetupPosition(out string reason)

    {

        int whiteKings = _pieces.Values.Count(piece => piece.IsWhite && piece.PieceCode == 6);

        int blackKings = _pieces.Values.Count(piece => !piece.IsWhite && piece.PieceCode == 6);

        if (whiteKings != 1 || blackKings != 1)

        { reason = "place exactly one White king and one Black king"; return false; }

        if (_pieces.Values.Any(piece => piece.PieceCode == 1 &&

            (piece.CurrentSquare / 8 == 0 || piece.CurrentSquare / 8 == 7)))

        { reason = "pawns cannot start on the first or eighth rank"; return false; }

        ChessPosition position = ChessPosition.FromFen(BuildSetupFen());

        if (position.IsInCheck(1) && position.IsInCheck(-1))

        { reason = "both kings cannot be in check at once"; return false; }

        reason = string.Empty;

        return true;

    }



    private void RebuildPiecesFromPosition()

    {

        foreach (ChessPieceView piece in _pieces.Values) if (piece != null) Destroy(piece.gameObject);

        _pieces.Clear();

        for (int square = 0; square < 64; square++)

        {

            int code = Match.Position.At(square);

            if (code == 0) continue;

            ChessPieceView piece = CreatePieceView(square, square, code > 0, Math.Abs(code),

                SquareLocal(square % 8, square / 8), false);

            _pieces[square] = piece;

        }

        _nextSetupPieceId = 1000;

    }



    private void MakePiece(int file, int rank, bool white, bool pawn, int kind = 0)

    {

        int pieceId = rank * 8 + file;

        int pieceCode = rank == 1 || rank == 6 ? 1 : new[] { 4, 2, 3, 5, 6, 3, 2, 4 }[file];

        ChessPieceView piece = CreatePieceView(pieceId, pieceId, white, pieceCode, SquareLocal(file, rank), false);

        _pieces[pieceId] = piece;

    }



    private ChessPieceView CreatePieceView(int pieceId, int square, bool white, int pieceCode,

        Vector3 localPosition, bool paletteSource)

    {

        var root = new GameObject(paletteSource ? "SetupPalettePiece" : "Piece_" + pieceId);

        root.transform.SetParent(transform, false);

        root.transform.localPosition = localPosition;

        var piece = root.AddComponent<ChessPieceView>();

        piece.Board = this;

        piece.BoardId = BoardId;

        piece.PieceId = pieceId;

        piece.CurrentSquare = square;

        piece.IsWhite = white;

        piece.PieceCode = pieceCode;

        piece.IsSetupPalettePiece = paletteSource;

        BuildPieceModel(root.transform, white, pieceCode);

        return piece;

    }



    private void BuildPieceModel(Transform root, bool white, int pieceCode)

    {

        var oldParts = new List<GameObject>();

        for (int i = 0; i < root.childCount; i++) oldParts.Add(root.GetChild(i).gameObject);

        foreach (GameObject oldPart in oldParts) Destroy(oldPart);

        Material mat = Mat(white ? new Color(0.93f, 0.91f, 0.86f) : new Color(0.12f, 0.10f, 0.14f));

        Material trim = Mat(white ? new Color(0.70f, 0.48f, 0.18f) : new Color(0.48f, 0.50f, 0.56f));

        AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.008f, 0f), new Vector3(0.052f, 0.008f, 0.052f), mat);

        AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.020f, 0f), new Vector3(0.046f, 0.004f, 0.046f), trim);

        AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.030f, 0f), new Vector3(0.038f, 0.008f, 0.038f), mat);

        if (pieceCode == 1)

        {

            AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.051f, 0f), new Vector3(0.019f, 0.022f, 0.019f), mat);

            AddPiecePart(root, PrimitiveType.Sphere, new Vector3(0f, 0.083f, 0f), new Vector3(0.032f, 0.032f, 0.032f), mat);

            return;

        }

        switch (pieceCode)

        {

            case 4:

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.052f, 0f), new Vector3(0.028f, 0.024f, 0.028f), mat);

                AddPiecePart(root, PrimitiveType.Cube, new Vector3(0f, 0.084f, 0f), new Vector3(0.054f, 0.016f, 0.054f), mat);

                AddPiecePart(root, PrimitiveType.Cube, new Vector3(0f, 0.095f, 0f), new Vector3(0.058f, 0.006f, 0.058f), trim);

                for (int x = -1; x <= 1; x++)

                    for (int z = -1; z <= 1; z++)

                        if (Math.Abs(x) == 1 || Math.Abs(z) == 1)

                            AddPiecePart(root, PrimitiveType.Cube, new Vector3(x * 0.020f, 0.104f, z * 0.020f), new Vector3(0.014f, 0.014f, 0.014f), mat);

                break;

            case 2:

                AddPiecePart(root, PrimitiveType.Capsule, new Vector3(0f, 0.060f, -0.002f), new Vector3(0.023f, 0.030f, 0.024f), mat, Quaternion.Euler(0f, 0f, -20f));

                AddPiecePart(root, PrimitiveType.Capsule, new Vector3(0f, 0.090f, 0.004f), new Vector3(0.022f, 0.034f, 0.021f), mat, Quaternion.Euler(0f, 0f, -24f));

                AddPiecePart(root, PrimitiveType.Sphere, new Vector3(0f, 0.110f, 0.024f), new Vector3(0.028f, 0.021f, 0.032f), mat);

                AddPiecePart(root, PrimitiveType.Cube, new Vector3(-0.012f, 0.127f, 0.010f), new Vector3(0.008f, 0.020f, 0.009f), mat, Quaternion.Euler(0f, 0f, -16f));

                AddPiecePart(root, PrimitiveType.Cube, new Vector3(0.012f, 0.127f, 0.010f), new Vector3(0.008f, 0.020f, 0.009f), mat, Quaternion.Euler(0f, 0f, 16f));

                AddPiecePart(root, PrimitiveType.Sphere, new Vector3(0f, 0.069f, -0.020f), new Vector3(0.030f, 0.022f, 0.020f), trim);

                break;

            case 3:

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.052f, 0f), new Vector3(0.025f, 0.020f, 0.025f), mat);

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.075f, 0f), new Vector3(0.032f, 0.005f, 0.032f), trim);

                AddPiecePart(root, PrimitiveType.Sphere, new Vector3(0f, 0.101f, 0f), new Vector3(0.048f, 0.040f, 0.048f), mat);

                AddPiecePart(root, PrimitiveType.Cube, new Vector3(0f, 0.101f, -0.037f), new Vector3(0.030f, 0.006f, 0.004f), trim, Quaternion.Euler(0f, 0f, 35f));

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.124f, 0f), new Vector3(0.013f, 0.006f, 0.013f), trim);

                break;

            case 5:

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.058f, 0f), new Vector3(0.027f, 0.026f, 0.027f), mat);

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.091f, 0f), new Vector3(0.022f, 0.014f, 0.022f), trim);

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.117f, 0f), new Vector3(0.068f, 0.010f, 0.068f), trim);

                AddPiecePart(root, PrimitiveType.Sphere, new Vector3(0f, 0.128f, 0f), new Vector3(0.014f, 0.014f, 0.014f), mat);

                for (int i = 0; i < 8; i++)

                {

                    float angle = i * Mathf.PI * 2f / 8f;

                    AddPiecePart(root, PrimitiveType.Sphere, new Vector3(Mathf.Cos(angle) * 0.030f, 0.128f, Mathf.Sin(angle) * 0.030f), Vector3.one * 0.012f, trim);

                }

                break;

            case 6:

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.058f, 0f), new Vector3(0.029f, 0.028f, 0.029f), mat);

                AddPiecePart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.098f, 0f), new Vector3(0.016f, 0.018f, 0.016f), trim);

                AddPiecePart(root, PrimitiveType.Sphere, new Vector3(0f, 0.122f, 0f), new Vector3(0.020f, 0.020f, 0.020f), mat);

                AddPiecePart(root, PrimitiveType.Cube, new Vector3(0f, 0.145f, 0f), new Vector3(0.010f, 0.034f, 0.010f), trim);

                AddPiecePart(root, PrimitiveType.Cube, new Vector3(0f, 0.148f, 0f), new Vector3(0.034f, 0.010f, 0.010f), trim);

                break;

        }

    }



    private static GameObject AddPiecePart(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Quaternion rotation = default)

    {

        GameObject part = GameObject.CreatePrimitive(type);

        part.transform.SetParent(parent, false);

        part.transform.localPosition = position;

        part.transform.localRotation = rotation == default ? Quaternion.identity : rotation;

        part.transform.localScale = scale;

        Renderer renderer = part.GetComponent<Renderer>();

        if (renderer != null) renderer.material = material;

        Collider collider = part.GetComponent<Collider>();

        if (collider != null) UnityEngine.Object.Destroy(collider);

        return part;

    }



    internal bool TryGetPiece(int pieceId, out ChessPieceView piece) => _pieces.TryGetValue(pieceId, out piece!);



    internal bool HasLegalMoveFrom(int square) =>

        Match.Position.GetLegalMoves().Any(move => move.From == square);



    internal void ShowLegalMoveHints(int fromSquare)

    {

        ClearLegalMoveHints();

        foreach (ChessMove move in Match.Position.GetLegalMoves().Where(move => move.From == fromSquare))

        {

            Vector3 square = SquareLocal(move.To % 8, move.To / 8);

            bool capture = Match.Position.At(move.To) != 0 ||

                (Math.Abs(Match.Position.At(move.From)) == 1 && move.To == Match.Position.EnPassant);

            if (!capture)

            {

                GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);

                dot.name = "GorillaChess_LegalMoveDot";

                dot.transform.SetParent(transform, false);

                dot.transform.localPosition = square + Vector3.up * 0.004f;

                dot.transform.localScale = new Vector3(0.024f, 0.006f, 0.024f);

                dot.GetComponent<Renderer>().sharedMaterial = _legalDotMaterial;

                Collider? collider = dot.GetComponent<Collider>();

                if (collider != null) Destroy(collider);

                _legalMoveHints.Add(dot);

            }

            else

            {

                GameObject ringObject = new GameObject("GorillaChess_LegalCaptureRing");

                ringObject.transform.SetParent(transform, false);

                ringObject.transform.localPosition = square + Vector3.up * 0.045f;

                LineRenderer ring = ringObject.AddComponent<LineRenderer>();

                ring.useWorldSpace = false;

                ring.loop = true;

                ring.positionCount = 32;

                ring.startWidth = ring.endWidth = 0.004f;

                ring.sharedMaterial = _legalCaptureMaterial;

                for (int i = 0; i < 32; i++)

                {

                    float angle = i * Mathf.PI * 2f / 32f;

                    ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * 0.043f, 0f, Mathf.Sin(angle) * 0.043f));

                }

                _legalMoveHints.Add(ringObject);

            }

        }

    }



    internal void ClearLegalMoveHints()

    {

        foreach (GameObject hint in _legalMoveHints)

            if (hint != null) Destroy(hint);

        _legalMoveHints.Clear();

    }



    internal bool TryGetSquareOnBoard(Vector3 worldPosition, out int square)

    {

        Vector3 local = transform.InverseTransformPoint(worldPosition);

        if (local.x < -0.4f || local.x > 0.4f || local.z < -0.4f || local.z > 0.4f)

        { square = -1; return false; }

        int file = Mathf.Clamp(Mathf.RoundToInt(local.x / 0.1f + 3.5f), 0, 7);

        int rank = Mathf.Clamp(Mathf.RoundToInt(local.z / 0.1f + 3.5f), 0, 7);

        square = rank * 8 + file;

        return true;

    }



    internal bool IsHandNearPiece(ChessPieceView piece, Vector3 worldPosition)

    {

        Vector3 hand = transform.InverseTransformPoint(worldPosition);

        Vector3 origin = piece.transform.localPosition;

        float height = piece.PieceCode switch

        {

            1 => 0.105f,

            2 => 0.135f,

            3 => 0.135f,

            4 => 0.125f,

            5 => 0.140f,

            _ => 0.160f

        };

        float nearestY = Mathf.Clamp(hand.y, origin.y, origin.y + height);

        float dx = hand.x - origin.x;

        float dy = hand.y - nearestY;

        float dz = hand.z - origin.z;

        return dx * dx + dy * dy + dz * dz <= 0.055f * 0.055f;

    }



    internal bool TryGetLegalSquareUnderHand(int fromSquare, Vector3 handPosition, out int destination)

    {

        destination = fromSquare;

        Vector3 local = transform.InverseTransformPoint(handPosition);

        int file = Mathf.Clamp(Mathf.RoundToInt(local.x / 0.1f + 3.5f), 0, 7);

        int rank = Mathf.Clamp(Mathf.RoundToInt(local.z / 0.1f + 3.5f), 0, 7);

        Vector3 square = SquareLocal(file, rank);

        if (Mathf.Abs(local.x - square.x) > 0.047f || Mathf.Abs(local.z - square.z) > 0.047f)

            return false;

        int candidate = rank * 8 + file;

        if (!Match.Position.GetLegalMoves().Any(move => move.From == fromSquare && move.To == candidate))

            return false;

        destination = candidate;

        return true;

    }



    internal void ReceivePiecePose(int pieceId, int senderActor, Vector3 position, Quaternion rotation, bool held)

    {

        if (SetupMode || !_pieces.TryGetValue(pieceId, out var piece)) return;

        if (held)

        {

            if (!Locked) return;

            bool ownerGrab = senderActor == OwnerActor;

            bool blackGrab = senderActor != OwnerActor && !CpuEnabled &&

                (BlackActor == -1 || BlackActor == senderActor);

            if (!ownerGrab && !blackGrab) return;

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

        Vector3 local = transform.InverseTransformPoint(world);

        int file = Mathf.Clamp(Mathf.RoundToInt(local.x / 0.1f + 3.5f), 0, 7);

        int rank = Mathf.Clamp(Mathf.RoundToInt(local.z / 0.1f + 3.5f), 0, 7);

        return rank * 8 + file;

    }



    internal void ApplyRemoteFen(string fen)

    {

        if (SetupMode)

        {

            string[] fields = fen.Split(' ');

            if (fields.Length > 1) _setupSideToMove = fields[1] == "b" ? -1 : 1;

            if (_setupTurnIcon != null) _setupTurnIcon.text = _setupSideToMove == 1 ? "WHITE" : "BLACK";

            Match.ApplyRemoteFen(fen);

            RebuildPiecesFromPosition();

            return;

        }

        Match.ApplyRemoteFen(fen);

        var claimed = new HashSet<int>();

        var remove = new List<int>();

        foreach (var pair in _pieces)

        {

            var piece = pair.Value;

            int sign = piece.IsWhite ? 1 : -1;

            int code = Match.Position.At(piece.CurrentSquare);

            if (code != 0 && Math.Sign(code) == sign)

            {

                claimed.Add(piece.CurrentSquare);

                int pieceCode = Math.Abs(code);

                if (piece.PieceCode != pieceCode)

                {

                    piece.PieceCode = pieceCode;

                    BuildPieceModel(piece.transform, piece.IsWhite, pieceCode);

                }

                piece.transform.localPosition = SquareLocal(piece.CurrentSquare % 8, piece.CurrentSquare / 8);

                continue;

            }

            int replacement = -1;

            for (int sq = 0; sq < 64; sq++)

                if (!claimed.Contains(sq) && Math.Sign(Match.Position.At(sq)) == sign &&

                   Math.Abs(Match.Position.At(sq)) == piece.PieceCode)

                { replacement = sq; break; }

            if (replacement < 0) remove.Add(pair.Key);

            else

            {

                piece.CurrentSquare = replacement; claimed.Add(replacement);

                piece.transform.localPosition = SquareLocal(replacement % 8, replacement / 8);

            }

        }

        foreach (int id in remove) { if (_pieces.TryGetValue(id, out var victim)) Destroy(victim.gameObject); _pieces.Remove(id); }

    }



    internal void ResetBoard()

    {

        if (OwnerActor != PhotonBridge.LocalActor) return;

        ResetBoardState();

        PhotonBridge.SendReset(BoardId, OwnerActor);

        SendClockState();

    }



    internal void ResetBoardRemote() => ResetBoardState();



    private void ResetBoardState()

    {

        SetupMode = false;

        _setupSideToMove = 1;

        ClearSetupPalette();

        if (_setupIcon != null) _setupIcon.text = "SETUP";

        if (_setupTurnIcon != null) _setupTurnIcon.text = "TURN";

        if (PromotionPanel != null) Destroy(PromotionPanel.gameObject);

        PromotionPanel = null;

        PromotionPawn = null;

        foreach (ChessPieceView piece in _pieces.Values) Destroy(piece.gameObject);

        _pieces.Clear();

        Match.Reset();

        ClearLegalMoveHints();

        BuildPieces();

        _checkmateKingFallPlayed = false;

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

        if (_whiteClockText != null)

            _whiteClockText.text = "WHITE\n" + (Match.Clock.Enabled && Match.Clock.ActiveColor == 1 ? "> " : "  ") + Match.Clock.WhiteText;

        if (_blackClockText != null)

            _blackClockText.text = "BLACK\n" + (Match.Clock.Enabled && Match.Clock.ActiveColor == -1 ? "> " : "  ") + Match.Clock.BlackText;

    }



    internal void ToggleClock()

    {

        if (OwnerActor != PhotonBridge.LocalActor) return;

        Match.ToggleClock();

        Plugin.Log.LogInfo("Clock button pressed: enabled=" + Match.Clock.Enabled + ", active=" +

            (Match.Clock.ActiveColor == 1 ? "White" : "Black") + ", turn=" +

            (Match.Turn == 1 ? "White" : "Black") + ", CPU=" + CpuEnabled + ".");

        SendClockState();

        if (CpuEnabled && OwnerActor == PhotonBridge.LocalActor && Match.Turn == -1 && Match.Clock.Enabled &&

            Match.Clock.ActiveColor == -1)

            StartCoroutine(PlayCpuMoveRoutine());

    }



    internal void SetClockPreset(float seconds)

    {

        if (OwnerActor != PhotonBridge.LocalActor) return;

        Match.SetClockDuration(seconds);

        SendClockState();

        Plugin.Log.LogInfo("Board " + BoardId + " clock preset set to " + (seconds / 60f) + " minutes.");

    }



    internal void PressClock(int actor)

    {

        Plugin.Log.LogInfo("Clock button interaction on board " + BoardId + " by actor " + actor + ".");

        if (actor == OwnerActor) ToggleClock();

        else PhotonBridge.SendClockPress(BoardId);

    }



    internal void PressClockSide(int actor, int sideColor)

    {

        bool isOwner = actor == OwnerActor;

        if (sideColor != (isOwner ? 1 : -1) || (sideColor == -1 && CpuEnabled)) return;

        if (!isOwner && BlackActor != -1 && BlackActor != actor) return;

        if (Match.Clock.Enabled && (Match.Turn == sideColor || Match.Clock.ActiveColor != sideColor))

            return;



        if (!isOwner && BlackActor == -1)

        {

            BlackActor = actor;

            PhotonBridge.SendBlackAssignment(BoardId, OwnerActor, BlackActor);

        }

        if (!Match.Clock.Enabled)

        {

            Match.Clock.ToggleEnabled();

            Match.Clock.Start(Match.Turn);

        }

        else Match.Clock.OnMove(Match.Turn);



        Plugin.Log.LogInfo((sideColor == 1 ? "White" : "Black") +

            " tournament clock paddle pressed; now timing " + (Match.Clock.ActiveColor == 1 ? "White" : "Black") + ".");

        SendClockState();

        if (CpuEnabled && OwnerActor == PhotonBridge.LocalActor && Match.Turn == -1 && Match.Clock.ActiveColor == -1)

            StartCoroutine(PlayCpuMoveRoutine());

    }



    internal void HandleRemoteClockPress(int senderActor)

    {

        if (OwnerActor != PhotonBridge.LocalActor || senderActor == OwnerActor || CpuEnabled) return;

        if (BlackActor != -1 && BlackActor != senderActor) return;

        if (!Match.Clock.Enabled || Match.Clock.ActiveColor == Match.Turn) return;

        if (BlackActor == -1)

        {

            BlackActor = senderActor;

            PhotonBridge.SendBlackAssignment(BoardId, OwnerActor, BlackActor);

        }

        Match.ToggleClock();

        SendClockState();

    }



    internal void HandleRemoteClockPress(int senderActor, int sideColor) => PressClockSide(senderActor, sideColor);



    private void SendClockState() => PhotonBridge.SendClock(BoardId, OwnerActor, Match.Clock.Enabled,

        Match.Clock.ActiveColor, Match.Clock.WhiteSeconds, Match.Clock.BlackSeconds, Match.Clock.InitialSeconds);



    internal void ToggleCpu()

    {

        if (OwnerActor != PhotonBridge.LocalActor || SetupMode) return;

        if (BlackActor != -1)

        {

            Plugin.Log.LogWarning("CPU mode cannot start while another player is assigned Black.");

            return;

        }

        CpuEnabled = !CpuEnabled;

        PhotonBridge.SendCpu(BoardId, OwnerActor, CpuEnabled);

        if (_cpuIcon != null) _cpuIcon.text = CpuEnabled ? "CPU ON" : "CPU";

        Plugin.Log.LogInfo("CPU mode " + (CpuEnabled ? "enabled" : "disabled") + "; board " + BoardId +

            ", owner " + OwnerActor + ", turn " + (Match.Turn == 1 ? "White" : "Black") + ".");

        if (CpuEnabled && Plugin.Stockfish.ExecutablePath == null)

        {

            Plugin.Log.LogInfo("CPU enabled: starting Stockfish installation before Black's turn.");

            Plugin.Stockfish.EnsureInstalled();

        }

        if (CpuEnabled && Match.Turn == -1 && (!Match.Clock.Enabled || Match.Clock.ActiveColor == -1))

            StartCoroutine(PlayCpuMoveRoutine());

    }



    internal void SetCpuEnabled(bool enabled)

    {

        CpuEnabled = enabled;

        if (_cpuIcon != null) _cpuIcon.text = CpuEnabled ? "CPU ON" : "CPU";

    }



    private System.Collections.IEnumerator PlayCpuMoveRoutine()

    {

        if (_cpuThinking || SetupMode || !CpuEnabled || OwnerActor != PhotonBridge.LocalActor || Match.Turn != -1)

            yield break;

        _cpuThinking = true;

        try

        {

            if (Plugin.Stockfish.ExecutablePath == null)

            {

                Plugin.Log.LogInfo("CPU move: Stockfish is missing; requesting installation.");

                Plugin.Stockfish.EnsureInstalled();

                while (Plugin.Stockfish.IsInstalling) yield return null;

            }

            if (Plugin.Stockfish.ExecutablePath == null)

            {

                Plugin.Log.LogError("CPU move cancelled: Stockfish executable was not installed. Check the BepInEx log for the download/extraction error.");

                if (_cpuIcon != null) _cpuIcon.text = "CPU!";

                yield break;

            }



            string fen = Match.Position.ToFen();

            Plugin.Log.LogInfo("CPU move: requesting Stockfish search for Black. FEN: " + fen);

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

            if (!finished || string.IsNullOrEmpty(bestMove) || bestMove == "0000" || !CpuEnabled || SetupMode)

            { Plugin.Log.LogWarning("CPU move stopped: search returned no usable move or CPU mode was disabled."); yield break; }

            if (bestMove.Length < 4) { Plugin.Log.LogError("CPU move parse failed: invalid UCI move '" + bestMove + "'."); yield break; }



            int from = ParseSquare(bestMove.Substring(0, 2));

            int to = ParseSquare(bestMove.Substring(2, 2));

            if (from < 0 || to < 0) { Plugin.Log.LogError("CPU move parse failed: invalid squares in '" + bestMove + "'."); yield break; }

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

            if (mover == null) { Plugin.Log.LogError("CPU move could not find the Black piece on " + bestMove.Substring(0, 2) + "."); yield break; }

            if (!Match.TryMove(from, to, promotion)) { Plugin.Log.LogError("Stockfish returned illegal move " + bestMove + " for current FEN."); yield break; }

            Plugin.Log.LogInfo("CPU move accepted: " + bestMove + ". Applying owner-authoritative board state.");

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

        if (!Locked) return false;

        if (piece.HeldByActor != PhotonBridge.LocalActor) return false;

        if (SetupMode) return PlaceSetupPiece(piece, toSquare);

        int actor = PhotonBridge.LocalActor;

        bool isOwner = actor == OwnerActor;

        bool isWhiteTurn = Match.Turn == 1;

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

            piece.transform.localPosition = SquareLocal(toSquare % 8, toSquare / 8);

            piece.transform.localRotation = Quaternion.identity;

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

    internal bool HandleRemoteMoveRequest(int senderActor, int from, int to, int promotion)

    {

        if (PhotonBridge.LocalActor != OwnerActor || senderActor == OwnerActor || CpuEnabled || !Locked) return false;

        bool accepted = false;

        if (Match.Turn == -1 && Math.Sign(Match.Position.At(from)) == -1 &&

            (BlackActor == -1 || BlackActor == senderActor))

        {

            var mover = _pieces.Values.FirstOrDefault(x => x.CurrentSquare == from && !x.IsWhite);

            if (mover != null && Match.TryMove(from, to, promotion))

            {

                if (Match.PendingPromotion.HasValue)

                {

                    Match.CancelPromotion();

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

        if (movingKind == 6 && Math.Abs(to - from) == 2)

        {

            int rookFrom = to > from ? from + 3 : from - 4;

            int rookTo = to > from ? from + 1 : from - 1;

            foreach (var rook in _pieces.Values)

                if (rook.CurrentSquare == rookFrom)

                { rook.CurrentSquare = rookTo; rook.transform.localPosition = SquareLocal(rookTo % 8, rookTo / 8); break; }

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



        mover.CurrentSquare = to;

        if (promotion != 0)

        {

            mover.PieceCode = promotion;

            BuildPieceModel(mover.transform, mover.IsWhite, promotion);

        }

        mover.transform.localPosition = SquareLocal(to % 8, to / 8);

        mover.transform.localRotation = Quaternion.identity;

        if (sendRequest)

            PhotonBridge.SendMoveRequest(BoardId, from, to, promotion);

        else

            PhotonBridge.SendMove(BoardId, OwnerActor, Match.Position.ToFen());



        if (CpuEnabled && !sendRequest && OwnerActor == PhotonBridge.LocalActor &&

            Match.Turn == 1 && !mover.IsWhite && Match.Clock.Enabled)

        {

            Match.Clock.OnMove(1);

            SendClockState();

        }

        if (CpuEnabled && !sendRequest && OwnerActor == PhotonBridge.LocalActor && Match.Turn == -1 &&

            (!Match.Clock.Enabled || Match.Clock.ActiveColor == -1))

            StartCoroutine(PlayCpuMoveRoutine());

    }



    private void RefreshClock()

    {

        if (!Match.Position.IsCheckmate)

        {

            _checkmateKingFallPlayed = false;

            return;

        }

        if (SetupMode)

        {

            _checkmateKingFallPlayed = false;

            return;

        }

        if (_checkmateKingFallPlayed) return;

        _checkmateKingFallPlayed = true;

        bool losingKingIsWhite = Match.Turn == 1;

        ChessPieceView? king = _pieces.Values.FirstOrDefault(piece =>

            piece.PieceCode == 6 && piece.IsWhite == losingKingIsWhite);

        if (king != null) StartCoroutine(FallCheckmatedKing(king));

    }



    private System.Collections.IEnumerator FallCheckmatedKing(ChessPieceView king)

    {

        Quaternion startRotation = king.transform.localRotation;

        Vector3 startPosition = king.transform.localPosition;

        Quaternion endRotation = startRotation * Quaternion.Euler(0f, 0f, 82f);

        Vector3 endPosition = startPosition + new Vector3(0f, -0.008f, 0f);

        float elapsed = 0f;

        const float duration = 0.8f;

        while (elapsed < duration && king != null)

        {

            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float smooth = t * t * (3f - 2f * t);

            king.transform.localRotation = Quaternion.Slerp(startRotation, endRotation, smooth);

            king.transform.localPosition = Vector3.Lerp(startPosition, endPosition, smooth);

            yield return null;

        }

        if (king != null)

        {

            king.transform.localRotation = endRotation;

            king.transform.localPosition = endPosition;

        }

    }



    internal bool TryToggleClockAt(Vector3 handPosition)

    {

        if (OwnerActor != PhotonBridge.LocalActor) return false;

        if (Vector3.Distance(handPosition, TimerButton.position) > 0.12f) return false;

        ToggleClock(); return true;

    }



    internal void SetLocked(bool value)

    {

        Locked = value;

        Plugin.Log.LogInfo("Board " + BoardId + " lock state is now " + (Locked ? "locked (piece moves enabled)" : "unlocked (board moves enabled)") + ".");

        if (LockButton != null)

        {

            LockButton.localScale = new Vector3(0.105f, 0.025f, 0.105f) * (value ? 0.94f : 1f);

            if (_lockIcon != null) _lockIcon.text = value ? "LOCK" : "OPEN";

        }

    }



    private static TextMesh CreateButtonIcon(Transform button, string glyph, string objectName)

    {

        var labelObject = new GameObject(objectName);

        Transform board = button.parent != null ? button.parent : button;

        labelObject.transform.SetParent(board, false);

        labelObject.transform.localPosition = button.localPosition +

            Vector3.up * (button.localScale.y * 0.5f + 0.002f);

        labelObject.transform.localRotation = Quaternion.FromToRotation(Vector3.back, Vector3.up);

        labelObject.transform.localScale = Vector3.one;

        var label = labelObject.AddComponent<TextMesh>();

        label.text = glyph;

        label.fontSize = 30;

        label.characterSize = 0.0052f;

        label.anchor = TextAnchor.MiddleCenter;

        label.alignment = TextAlignment.Center;

        label.color = new Color(1f, 0.91f, 0.75f);

        return label;

    }



    private void BuildClockModel()

    {

        Vector3 center = new Vector3(0.50f, 0.045f, 0f);

        Material housing = Mat(new Color(0.12f, 0.09f, 0.07f));

        Material screen = Mat(new Color(0.025f, 0.045f, 0.035f));

        Cube("GorillaChess_ClockHousing", transform, center, new Vector3(0.16f, 0.10f, 0.34f), housing);

        Cube("GorillaChess_WhiteClockScreen", transform, center + new Vector3(-0.083f, 0f, -0.085f),

            new Vector3(0.008f, 0.072f, 0.150f), screen);

        Cube("GorillaChess_BlackClockScreen", transform, center + new Vector3(-0.083f, 0f, 0.085f),

            new Vector3(0.008f, 0.072f, 0.150f), screen);

        _whiteClockText = CreateClockDisplay(center + new Vector3(-0.089f, 0f, -0.085f), "WHITE\n  05:00");

        _blackClockText = CreateClockDisplay(center + new Vector3(-0.089f, 0f, 0.085f), "BLACK\n  05:00");

        _whiteClockText.color = new Color(0.8f, 1f, 0.82f);

        _blackClockText.color = new Color(0.8f, 1f, 0.82f);

        WhiteClockButton = CreateClockPaddle("GorillaChess_WhiteClockPaddle", "W",

            center + new Vector3(0f, 0.062f, -0.085f));

        BlackClockButton = CreateClockPaddle("GorillaChess_BlackClockPaddle", "B",

            center + new Vector3(0f, 0.062f, 0.085f));

        BulletClockButton = CreateClockPresetButton("GorillaChess_ClockBullet", "1m", center + new Vector3(0.112f, 0.061f, -0.12f));

        FiveMinuteClockButton = CreateClockPresetButton("GorillaChess_ClockFive", "5m", center + new Vector3(0.112f, 0.061f, -0.04f));

        TenMinuteClockButton = CreateClockPresetButton("GorillaChess_ClockTen", "10m", center + new Vector3(0.112f, 0.061f, 0.04f));

        TwentyMinuteClockButton = CreateClockPresetButton("GorillaChess_ClockTwenty", "20m", center + new Vector3(0.112f, 0.061f, 0.12f));

    }



    private TextMesh CreateClockDisplay(Vector3 position, string initialText)

    {

        var labelObject = new GameObject("GorillaChess_ClockDisplay");

        labelObject.transform.SetParent(transform, false);

        labelObject.transform.localPosition = position;

        labelObject.transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);

        var label = labelObject.AddComponent<TextMesh>();

        label.text = initialText;

        label.fontSize = 30;

        label.characterSize = 0.0058f;

        label.anchor = TextAnchor.MiddleCenter;

        label.alignment = TextAlignment.Center;

        return label;

    }



    private Transform CreateClockPaddle(string name, string label, Vector3 position)

    {

        GameObject paddle = GameObject.CreatePrimitive(PrimitiveType.Cube);

        paddle.name = name;

        paddle.transform.SetParent(transform, false);

        paddle.transform.localPosition = position;

        paddle.transform.localScale = new Vector3(0.090f, 0.025f, 0.100f);

        FitButtonCollider(paddle);

        paddle.GetComponent<Renderer>().material = _buttonBrown;

        CreateButtonIcon(paddle.transform, label, name + "Label");

        return paddle.transform;

    }



    private Transform CreateClockPresetButton(string name, string label, Vector3 position)

    {

        GameObject button = GameObject.CreatePrimitive(PrimitiveType.Cube);

        button.name = name;

        button.transform.SetParent(transform, false);

        button.transform.localPosition = position;

        button.transform.localScale = new Vector3(0.055f, 0.018f, 0.060f);

        FitButtonCollider(button);

        button.GetComponent<Renderer>().material = _buttonBrown;

        CreateButtonIcon(button.transform, label, name + "Label");

        return button.transform;

    }



    private static void FitButtonCollider(GameObject button)

    {

        BoxCollider? collider = button.GetComponent<BoxCollider>();

        if (collider == null) collider = button.AddComponent<BoxCollider>();

        collider.center = Vector3.zero;

        collider.size = Vector3.one;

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
