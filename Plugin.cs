using BepInEx;

using BepInEx.Configuration;

using GorillaChess.Interaction;

using GorillaChess.Engine;

using GorillaChess.Networking;

using GorillaChess.Visuals;

using Photon.Pun;

using UnityEngine;



namespace GorillaChess;



[BepInPlugin("com.purplemoonieee.gorillachess", "GorillaChess", "1.0.0")]

public sealed class Plugin : BaseUnityPlugin

{

    internal static Plugin Instance = null!;

    internal static GameObject Root = null!;

    internal static BoardRegistry Boards = null!;

    internal static WristSpawner Spawner = null!;

    internal static BepInEx.Logging.ManualLogSource Log =>

    Instance.Logger;

    internal static StockfishInstaller Stockfish = null!;

    internal static ConfigEntry<int> CpuDifficulty = null!;



    private void Awake()

    {

        Instance = this;

        CpuDifficulty = Config.Bind("CPU", "Difficulty", 3,

            new BepInEx.Configuration.ConfigDescription("Stockfish difficulty: 1 Beginner, 2 Casual, 3 Intermediate, 4 Advanced, 5 Master.",

                new BepInEx.Configuration.AcceptableValueRange<int>(1, 5)));



        Root = new GameObject("GorillaChess_Root");

        UnityEngine.Object.DontDestroyOnLoad(Root);



        Boards = Root.AddComponent<BoardRegistry>();

        Spawner = Root.AddComponent<WristSpawner>();

        Root.AddComponent<PhotonBridge>();

        Stockfish = Root.AddComponent<StockfishInstaller>();



        Logger.LogInfo("GorillaChess 1.0.0 loaded. Join a room to use multiplayer boards.");

    }

}
