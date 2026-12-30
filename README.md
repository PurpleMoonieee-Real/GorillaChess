# GorillaChess v0.9.1 — BepInEx 5 Mono

This source has been converted from the earlier IL2CPP scaffold to a **Mono BepInEx 5 plugin**.

- Plugin base: `BepInEx.BaseUnityPlugin`
- Entry point: Unity `Awake()`
- Unity components: ordinary Mono `MonoBehaviour` components
- No `BepInEx.Unity.IL2CPP`, `Il2CppInterop`, or `ClassInjector` dependencies
- Target framework: `netstandard2.0`

Build using `dotnet build -p:GameDir="C:\\path\\to\\Gorilla Tag"` after checking the reference paths in `GorillaChess.csproj`. Photon assemblies may be in a different folder in some installations; update those three HintPaths if necessary.

**Important:** This is a source conversion, not a verified compiled DLL. The project still needs to be built against the exact Gorilla Tag/BepInEx 5/Photon assemblies on the target PC. Unity module versions and Photon assembly locations can vary by installation.

# GorillaChess (BepInEx 5 Mono source starter)

GorillaChess is a mod-sided, Photon-room-synchronized 3D chessboard prototype.

## Included in this source drop
- Right-wrist spawn button: a walnut-brown button with a chess-pawn glyph; hold the left-hand trigger while it is near the button for 3 seconds.
- Board spawns in front of the owner and stays where spawned.
- Owner-only hand grabbing, moving, rotating, locking and unlocking.
- Photon room events replicate board spawn, transform, lock state and board removal.
- A generated 3D board with 32 physical chess-piece placeholders.
- Pieces have grab colliders and can be picked up with either VR controller grip.
- Held pieces follow the hand and snap to the nearest square when released.
- Piece movement/hold state is replicated to other mod users through Photon events.
- Piece grabbing is independent of board locking; locking the board only prevents its owner from moving the board itself.
- Per-board owner actor ID; non-owners cannot send accepted board-control events.

## Important integration notes
This is source code, not a ready-to-install DLL. Gorilla Tag modding references and Photon assemblies are not redistributed. Add references matching the installed game/modding environment:
- BepInEx 5 Mono and Il2CppInterop assemblies
- UnityEngine modules used by the game
- Photon.Pun / Photon.Realtime / ExitGames.Client.Photon assemblies

The project targets the common BepInEx 6 Mono API shape. Exact reference paths and Unity/Photon versions vary between Gorilla Tag builds, so the `.csproj` uses reference placeholders. This first source drop implements board spawning/ownership/placement synchronization and visual pieces; it does **not yet implement legal chess-piece selection/moves or full chess rules**.

## Controls
- Spawn: hold the left controller trigger while it is close to the small button attached to the right controller for 3 seconds.
- Move: owner grabs the board by holding grip while a hand is close to its edge; move the hand to reposition it.
- Lock/unlock: owner touches the walnut-brown side button and presses trigger; the icon changes between 🔒 and 🔓.
- Grab a chess piece: hold either controller grip within roughly 12 cm of a piece.
- Move a piece: keep holding grip and move your hand.
- Place a piece: release grip; it snaps to the nearest board square.

## Network model
All clients must have the mod installed and be in the same Photon room. Board state is sent through Photon RaiseEvent with reliable delivery. Board IDs are unique per room session. The owner actor ID is checked before applying transform/lock updates.

## Build
1. Set `GameDir` in the `.csproj` or pass `/p:GameDir="..."`.
2. Replace the placeholder reference paths with the assemblies from your local Gorilla Tag/BepInEx installation.
3. Build with the .NET SDK version supported by your installed BepInEx/Mono toolchain.

Because Gorilla Tag updates can change controller APIs and assembly versions, test in a private room first.

## Chess engine (added in v0.2 development)
`Engine/ChessEngine.cs` adds a five-level opponent:
- **Silly:** random legal moves.
- **Beginner:** usually prefers captures and checks, but sometimes plays randomly.
- **Casual:** shallow evaluation with a configurable chance of a strategic mistake (default 16%).
- **Intermediate:** deeper alpha-beta search with fewer deliberate mistakes.
- **Strong:** deeper search and very few deliberate mistakes.

The engine never generates moves itself. It requests legal moves from `IChessPosition`, clones positions, and applies candidate moves through the rules layer. This is intentional: once the full chess rules layer is connected, the AI cannot bypass legality for castling, en passant, promotion, check, or checkmate. Piece codes and square indexing are documented in `Engine/IChessPosition.cs` and `Engine/ChessMove.cs`.

### Connecting the engine to a match
Create a `ChessEngine` when a player chooses **Play vs CPU**, pass the current game position to `ChooseMove`, and apply the returned move through the same authoritative match/rules path used for human moves. A null result means the position has no legal moves. Do not apply engine moves directly to the visuals or bypass the match's normal move validation/network event flow.

Example setup:
```csharp
var engine = new ChessEngine(new ChessEngineSettings
{
    Difficulty = EngineDifficulty.Casual,
    MistakeChance = 0.16f
});

ChessMove? reply = engine.ChooseMove(currentPosition);
if (reply.HasValue)
    match.TryApplyMove(reply.Value); // same validation path as a human move
```

The rules/match adapter and in-game CPU menu still need to be connected; the engine module is not yet a complete playable AI mode by itself.


## Physical piece interaction (v0.3 development)
Pieces are individually grabbable with either controller grip. The held piece follows the hand with its initial hand-relative offset and snaps to the nearest board square when released. Hold/release and piece transforms are sent through Photon so other clients see the movement. This is a physical manipulation prototype: turn enforcement, legal-destination snapping, capture removal, promotion, and authoritative chess move validation still need to be connected before treating it as a competitive chess match.


## v0.4 chess rules, promotion, captures and optional clock

Added `Chess/ChessPosition.cs`, a standalone legal chess rules core with:
- alternating turns and legal move validation (including check and checkmate detection);
- castling with king/rook movement and castling-right tracking;
- en-passant captures;
- promotion choices to queen, rook, bishop or knight;
- FEN import/export for synchronizing a position.

Added `Gameplay/ChessMatch.cs` and `Gameplay/ChessClock.cs`:
- white/black turns and move acceptance;
- captured-piece tracking (separate captured lists for each side);
- promotion-pending state and promotion selection;
- optional five-minute-per-side clock, initially disabled, with flag fall;
- match status for check, checkmate and stalemate.

The board view includes a walnut-brown clock button marked 🕒 for toggling the optional clock, displays turn/clock text, and creates a small four-choice world-space promotion panel above a promoting pawn. Accepted moves update local piece positions; captured pieces are removed; castling moves the rook; and the owner broadcasts the resulting FEN state.

### Integration status / important limitations
This is still a development source project, not a tested DLL. The rules core and visual hooks are added, but multiplayer chess authority is not finished: the current Photon event validation still treats the board spawner as the sender for match-state events. A proper two-player match needs explicit White/Black actor assignment and server/owner validation of the active player's move before broadcasting FEN. Clock elapsed-time synchronization also needs an authoritative timestamp/clock snapshot rather than only syncing the on/off toggle. The world-space promotion selector and hand-trigger handling are prototype interactions and need in-headset calibration. Piece mesh replacement on promotion is currently represented in game state but the placeholder model does not yet change to a distinct queen/rook/bishop/knight mesh.


## v0.5 multiplayer move authority fix

The previous build incorrectly put the spawner's actor ID into every move-state event. Photon correctly saw the opponent as the actual sender and rejected the event, so the opponent could not move pieces.

The new flow is:
1. The board spawner is assigned White.
2. The first other player to make a valid Black move claims the Black seat.
3. The opponent sends a reliable move request containing from/to/promotion to the room.
4. Only the board spawner processes that request, checks it against its local legal chess position, and accepts/rejects it.
5. The spawner broadcasts the resulting FEN state as the authoritative move result.
6. All clients update their board from that accepted state.
7. Further move requests from a different Black actor are rejected.

This fixes the specific sender/owner mismatch and adds a one-opponent-per-board model. It still needs a real two-client Photon test. The existing clock is not yet authoritative/synchronized per tick, and the first valid Black move auto-claims the Black seat; a future lobby/seat UI should make that assignment explicit.


## Stockfish 19 local engine installer (v0.6)

GorillaChess now includes a lazy Stockfish 19 installer scaffold. It uses the game's `UnityEngine.UnityWebRequestModule` to download the pinned Windows x86-64 Universal ZIP only when `Plugin.Stockfish.EnsureInstalled()` is called. The ZIP is extracted into a temporary directory with path-traversal and symlink checks, the expected Stockfish executable is checked for presence, and the completed folder is moved into `BepInEx/Plugins/GorillaChess/Engine/Stockfish19`. `Plugin.Stockfish.StartEngine()` launches the installed executable with redirected UCI standard input/output; `StopEngine()` shuts it down.

The installer is deliberately **not called during plugin startup**, so players who only use multiplayer chess do not download the engine. The future **Play vs CPU** flow should call `EnsureInstalled()`, wait until `IsInstalled` becomes true (or surface the installation error from the BepInEx log), then call `StartEngine()` and communicate with the returned process using UCI. The current source drop does not yet connect that installer to a CPU menu or the chess-match adapter.

Pinned download: [Stockfish 19 Windows x86-64 Universal ZIP](https://github.com/official-stockfish/Stockfish/releases/download/sf_19/stockfish-windows-x86-64-universal.zip).

Stockfish is included as an unmodified third-party executable and remains under GPL-3.0. Its corresponding source is available at [the Stockfish `sf_19` source tag](https://github.com/official-stockfish/Stockfish/tree/sf_19). See `THIRD-PARTY-NOTICES.md`.


## v0.7 chess-themed physical controls

- Changed the wrist spawn button to walnut brown with a chess-pawn glyph.
- Changed the board lock and clock controls to walnut-brown physical buttons.
- The lock icon switches between 🔒 (locked) and 🔓 (unlocked).
- The clock button displays 🕒.
- Button labels are world-space Unity `TextMesh` objects parented to their physical buttons. Emoji rendering depends on the font glyphs available in the game; if a platform font lacks an emoji glyph, replace that label with a small custom mesh/icon.

Stockfish installation feedback: GorillaChess displays a temporary world-space notification, then fades it out and destroys it after installation completes (success or failure).


## v0.9.1 repair release

- Fixed `GameObject.transform` access in the promotion panel.
- Updated Photon reference hints to `Gorilla Tag_Data/Managed`. Verify these paths against your installed game; some builds/package layouts may differ.
- Added compression assembly references for ZIP handling while retaining `netstandard2.0`.
- Removed `Math.Clamp` calls and replaced the record struct with a compatible readonly struct for older Mono/.NET Standard toolchains.
- Made `ChessPosition` implement `IChessPosition` through explicit adapters, including legal move access, move application, check/checkmate and draw checks.
- Corrected XR tracking-space conversion to use the camera's parent tracking transform.
- Changed shader selection to prefer URP Lit, then Sprites/Default, then Standard, with Unity's internal error shader as a final fallback.
- Replaced unsupported lock/clock emoji labels with readable `LOCK` / `OPEN` / `CLOCK` text labels.
- Fixed notification coroutine tracking so a newer notification can stop the previous fade routine.
- Added a physical `CPU` board button. The board owner can toggle Stockfish as Black; it downloads on demand if absent, starts a UCI search after White moves, validates the returned move through `ChessMatch`, and broadcasts the accepted FEN through the existing owner-authoritative Photon path.
- Added five configurable CPU difficulty levels in the BepInEx config (`CPU/Difficulty`, 1–5), mapped to Stockfish skill and move-time budgets.

**Validation status:** source-level fixes and ZIP integrity are checked. This environment does not have the user's Gorilla Tag/BepInEx/Photon assemblies or .NET SDK, so a real `dotnet build` and headset/Photon test have not been performed. Stockfish 19 is pinned to the Windows x86-64 Universal build; other OS/CPU platforms need a matching official asset before the CPU feature can run there.
