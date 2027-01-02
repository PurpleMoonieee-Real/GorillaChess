# GorillaChess

**Physical multiplayer chess in Gorilla Tag VR.**

GorillaChess brings a fully 3D chessboard into Gorilla Tag, allowing players to spawn boards, grab pieces, play against other players, and challenge a Stockfish-powered CPU opponent.

## Features

- **3D Chessboards:** Spawn physical chessboards directly into your Gorilla Tag session.
- **VR Interaction:** Grab, move, and place chess pieces using your controllers.
- **Multiplayer:** Synchronize boards and piece interactions between players.
- **Board Ownership:** Board owners control their board's position and locking.
- **Chess Rules:** Legal moves, alternating turns, captures, castling, en passant, promotion, checkmate, and stalemate.
- **Optional Chess Clock:** Toggle a five-minute-per-player clock.
- **CPU Opponent:** Play against Stockfish 19 with five configurable difficulty levels.
- **Automatic Stockfish Installation:** The engine downloads when CPU mode is first used.

## Controls

| Action | Control |
|---|---|
| Spawn board | Hold the wrist button for 3 seconds |
| Move board | Grab the board |
| Lock or unlock board | Interact with the lock button |
| Set up a position | Touch Setup, drag pieces from the White or Black side tray, then touch Start |
| Remove a setup piece | Drag it off the board |
| Choose the setup side to move | Touch Turn while setting up |
| Grab a chess piece | Hold either controller grip or trigger near a piece while the board is locked |
| Move a piece | Lift and move your controller; legal destinations are marked on the board |
| Place a piece | Release grip or trigger; illegal moves snap back |
| Toggle chess clock | Interact with the clock button |
| Set clock time | Choose 1 minute bullet, 5, 10, or 20 minutes on the clock |
| Toggle CPU opponent | Interact with the CPU button |

## Stockfish

GorillaChess uses [Stockfish 19](https://github.com/official-stockfish/Stockfish), an open-source chess engine.

The engine is installed locally when CPU mode is enabled. It does not require an external chess server.

Five difficulty levels are available through the BepInEx configuration.

| Value | Difficulty |
|---|---|
| 1 | Beginner |
| 2 | Casual |
| 3 | Intermediate |
| 4 | Advanced |
| 5 | Master |

## Installation

1. Install BepInEx 5 Mono for Gorilla Tag.
2. Download the GorillaChess release.
3. Place `GorillaChess.dll` inside your `BepInEx/plugins` folder.
4. Launch Gorilla Tag.
5. Spawn your chessboard and start playing.

All players who want to participate in GorillaChess multiplayer should have the mod installed.

## Building from Source

### Requirements

- .NET SDK
- Gorilla Tag installation
- BepInEx 5 Mono
- Required Unity and Photon assemblies

### Build Instructions

Clone the repository:

    git clone https://github.com/PurpleMoonieee-Real/GorillaChess.git
    cd GorillaChess

Build the project:

    dotnet build -p:GameDir="PATH_TO_GORILLA_TAG"


or run `build-mono.bat "C:\Path\To\Gorilla Tag"`

Replace `PATH_TO_GORILLA_TAG` with the path to your Gorilla Tag installation.

Check the reference paths in `GorillaChess.csproj` if your installation uses a different assembly layout.

## License

GorillaChess is licensed under the **GNU General Public License v3.0**.

You are free to study, modify, and redistribute the project under the terms of the license.

See [LICENSE](LICENSE) for the complete license.

### Third-Party Software

GorillaChess uses Stockfish 19, which is distributed under GPL-3.0.

- [Stockfish source code](https://github.com/official-stockfish/Stockfish/tree/sf_19)
- [Stockfish releases](https://github.com/official-stockfish/Stockfish/releases)

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for additional information.

## Development Status

Gorilla Chess v1.0.0 has been released and all features advertised are fully functional.

## Credits

Created by **PurpleMoonieee**.

Made for the Gorilla Tag community.

**Play chess. In the trees.**
