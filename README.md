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
| Grab a chess piece | Hold either controller grip near a piece |
| Move a piece | Move your controller while holding grip |
| Place a piece | Release grip |
| Toggle chess clock | Interact with the clock button |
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

```bash
git clone https://github.com/PurpleMoonieee-Real/GorillaChess.git
cd GorillaChess/GorillaChess
