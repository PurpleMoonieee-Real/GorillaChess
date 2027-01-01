using System;



namespace GorillaChess.Gameplay;





public sealed class ChessClock

{

    public bool Enabled { get; private set; }

    public bool Running { get; private set; }

    public int ActiveColor { get; private set; } = 1;

    public float WhiteSeconds { get; private set; }

    public float BlackSeconds { get; private set; }

    public float InitialSeconds { get; }



    public ChessClock(float initialSeconds = 300f)

    {

        InitialSeconds = Math.Max(1f, initialSeconds);

        WhiteSeconds = BlackSeconds = InitialSeconds;

    }

    public void ToggleEnabled()

    {

        Enabled = !Enabled;

        Running = Enabled;

        if (Enabled && WhiteSeconds <= 0 && BlackSeconds <= 0)

            WhiteSeconds = BlackSeconds = InitialSeconds;

    }

    public void Start(int sideToMove) { ActiveColor = sideToMove; Running = Enabled; }

    public void OnMove(int nextSide) { ActiveColor = nextSide; Running = Enabled; }

    public void SetState(bool enabled, int activeColor, float whiteSeconds, float blackSeconds)

    {

        Enabled = enabled;

        ActiveColor = activeColor == -1 ? -1 : 1;

        WhiteSeconds = Math.Max(0f, Math.Min(InitialSeconds, whiteSeconds));

        BlackSeconds = Math.Max(0f, Math.Min(InitialSeconds, blackSeconds));

        Running = Enabled && WhiteSeconds > 0f && BlackSeconds > 0f;

    }

    public void Pause() => Running = false;

    public void Tick(float delta)

    {

        if (!Enabled || !Running || delta <= 0) return;

        if (ActiveColor == 1) WhiteSeconds = Math.Max(0, WhiteSeconds - delta);

        else BlackSeconds = Math.Max(0, BlackSeconds - delta);

        if (WhiteSeconds <= 0 || BlackSeconds <= 0) Running = false;

    }

    public bool WhiteFlagged => Enabled && WhiteSeconds <= 0;

    public bool BlackFlagged => Enabled && BlackSeconds <= 0;

    public string WhiteText => Format(WhiteSeconds);

    public string BlackText => Format(BlackSeconds);

    private static string Format(float s) => $"{(int)s/60:00}:{(int)s%60:00}";

}
