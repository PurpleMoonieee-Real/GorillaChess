using System;

using System.Collections.Generic;

using System.Linq;

using GorillaChess.Chess;

using GorillaChess.Engine;



namespace GorillaChess.Gameplay;











public sealed class ChessMatch

{

    public ChessPosition Position { get; private set; } = new();

    public ChessClock Clock { get; private set; }

    public List<int> CapturedWhite { get; } = new();

    public List<int> CapturedBlack { get; } = new();

    public ChessMove? PendingPromotion { get; private set; }

    public int Turn => Position.SideToMove;

    public string Status { get; private set; } = "White to move";

    public event Action? Changed;



    public ChessMatch(float clockSeconds = 300f) { Clock = new ChessClock(clockSeconds); Clock.Start(1); }



    public bool TryMove(int from, int to, int promotion = 0)

    {

        if (PendingPromotion.HasValue || Clock.WhiteFlagged || Clock.BlackFlagged) return false;

        var candidates = Position.GetLegalMoves().Where(m => m.From == from && m.To == to).ToList();

        if (candidates.Count == 0) return false;

        if (candidates.Any(m => m.Promotion != 0) && promotion == 0)

        {

            PendingPromotion = candidates.First();

            Status = "Choose promotion: Queen / Rook / Bishop / Knight";

            Changed?.Invoke();

            return true;

        }

        var selected = candidates.FirstOrDefault(m => m.Promotion == promotion);

        if (promotion == 0) selected = candidates[0];

        if (!candidates.Contains(selected)) return false;



        int captured = Position.At(to);

        if (Math.Abs(Position.At(from)) == 1 && to == GetEnPassantSquare(Position) && captured == 0)

            captured = -Position.SideToMove;

        int mover = Position.SideToMove;

        if (!Position.TryMove(selected)) return false;

        if (captured != 0)

        {

            if (mover == 1) CapturedWhite.Add(Math.Abs(captured));

            else CapturedBlack.Add(Math.Abs(captured));

        }

        PendingPromotion = null;

        UpdateStatus();

        Changed?.Invoke();

        return true;

    }



    public bool ChoosePromotion(int pieceCode)

    {

        if (!PendingPromotion.HasValue || !new[]{2,3,4,5}.Contains(pieceCode)) return false;

        var m = PendingPromotion.Value;

        PendingPromotion = null;

        return TryMove(m.From, m.To, pieceCode);

    }



    public void CancelPromotion() => PendingPromotion = null;

    public void Tick(float delta)

    {

        Clock.Tick(delta);

        if (Clock.WhiteFlagged) Status = "Black wins on time";

        else if (Clock.BlackFlagged) Status = "White wins on time";

        Changed?.Invoke();

    }

    public void ToggleClock()

    {

        if (!Clock.Enabled)

        {

            Clock.ToggleEnabled();

            Clock.Start(Position.SideToMove);

        }

        else if (Clock.ActiveColor != Position.SideToMove)

        {

            Clock.OnMove(Position.SideToMove);

        }

        else

        {

            Clock.ToggleEnabled();

        }

        UpdateStatus(); Changed?.Invoke();

    }

    public void ApplyRemoteFen(string fen)

    {

        Position = ChessPosition.FromFen(fen);

        UpdateStatus(); Changed?.Invoke();

    }

    public void SetClockEnabled(bool enabled)

    {

        if (Clock.Enabled != enabled) Clock.ToggleEnabled();

        Clock.Start(Position.SideToMove);

        Changed?.Invoke();

    }

    public void SetClockState(bool enabled, int activeColor, float whiteSeconds, float blackSeconds)

    {

        Clock.SetState(enabled, activeColor, whiteSeconds, blackSeconds);

        Changed?.Invoke();

    }



    public void SetClockState(bool enabled, int activeColor, float whiteSeconds, float blackSeconds,

        float initialSeconds)

    {

        if (Math.Abs(Clock.InitialSeconds - initialSeconds) > 0.01f)

            Clock = new ChessClock(initialSeconds);

        Clock.SetState(enabled, activeColor, whiteSeconds, blackSeconds);

        Changed?.Invoke();

    }



    public void SetClockDuration(float initialSeconds)

    {

        bool enabled = Clock.Enabled;

        Clock = new ChessClock(initialSeconds);

        if (enabled)

        {

            Clock.ToggleEnabled();

            Clock.Start(Position.SideToMove);

        }

        Changed?.Invoke();

    }

    public void Reset()

    {

        Position = new ChessPosition(); CapturedWhite.Clear(); CapturedBlack.Clear();

        PendingPromotion = null; Clock =ResetClock(); Status="White to move"; Changed?.Invoke();

    }

    private ChessClock ResetClock() { var c = new ChessClock(Clock.InitialSeconds); return c; }

    private void UpdateStatus()

    {

        if (Position.IsCheckmate) Status = Position.SideToMove == 1 ? "Checkmate — Black wins" : "Checkmate — White wins";

        else if (Position.IsStalemate) Status = "Draw — stalemate";

        else Status = (Position.SideToMove == 1 ? "White" : "Black") + " to move" + (Position.IsInCheck(Position.SideToMove) ? " — Check" : "");

    }

    private static int GetEnPassantSquare(ChessPosition p)

    {



        string ep = p.ToFen().Split(' ')[3];

        if (ep == "-") return -1;

        return (ep[1]-'1')*8 + ep[0]-'a';

    }

}
