using System;
using System.Collections.Generic;

namespace GorillaChess.Engine;

public enum EngineDifficulty
{
    Silly = 1,
    Beginner = 2,
    Casual = 3,
    Intermediate = 4,
    Strong = 5
}

public sealed class ChessEngineSettings
{
    public EngineDifficulty Difficulty { get; set; } = EngineDifficulty.Casual;

    /// <summary>Extra chance to deliberately choose a weaker legal move (0..1).</summary>
    public float MistakeChance { get; set; } = 0.16f;

    /// <summary>Optional seed for repeatable testing. Null uses a time-based seed.</summary>
    public int? RandomSeed { get; set; }
}

/// <summary>
/// A deliberately imperfect chess opponent. It only chooses from the legal moves
/// supplied by the game rules, so its mistakes are strategic, never illegal.
/// </summary>
public sealed class ChessEngine
{
    private const int MateScore = 100_000;
    private static readonly int[] PieceValues = { 0, 100, 315, 330, 500, 900, 20_000 };
    private readonly Random _random;
    private readonly ChessEngineSettings _settings;

    public ChessEngine(ChessEngineSettings? settings = null)
    {
        _settings = settings ?? new ChessEngineSettings();
        _settings.MistakeChance = Clamp(_settings.MistakeChance, 0f, 1f);
        _random = _settings.RandomSeed.HasValue
            ? new Random(_settings.RandomSeed.Value)
            : new Random();
    }

    public ChessMove? ChooseMove(IChessPosition position)
    {
        if (position == null) throw new ArgumentNullException(nameof(position));
        var legal = position.GetLegalMoves();
        if (legal.Count == 0) return null;

        if (_settings.Difficulty == EngineDifficulty.Silly)
            return legal[_random.Next(legal.Count)];

        // Beginner mostly grabs free material or gives check, with occasional random play.
        if (_settings.Difficulty == EngineDifficulty.Beginner)
            return ChooseBeginnerMove(position, legal);

        int depth = _settings.Difficulty switch
        {
            EngineDifficulty.Casual => 1,
            EngineDifficulty.Intermediate => 2,
            _ => 3
        };

        float mistakeChance = _settings.Difficulty switch
        {
            EngineDifficulty.Casual => _settings.MistakeChance,
            EngineDifficulty.Intermediate => _settings.MistakeChance * 0.55f,
            _ => _settings.MistakeChance * 0.20f
        };

        // Pick a legal but intentionally imperfect move sometimes. This keeps the
        // default engine approachable instead of behaving like a tournament engine.
        if (legal.Count > 1 && _random.NextDouble() < mistakeChance)
            return legal[_random.Next(legal.Count)];

        int bestScore = int.MinValue;
        var best = new List<ChessMove>();
        foreach (var move in legal)
        {
            var child = position.Clone();
            child.MakeMove(move);
            int score = -Search(child, depth - 1, -MateScore, MateScore, 1);
            if (score > bestScore)
            {
                bestScore = score;
                best.Clear();
                best.Add(move);
            }
            else if (score == bestScore)
            {
                best.Add(move);
            }
        }
        return best[_random.Next(best.Count)];
    }

    private ChessMove ChooseBeginnerMove(IChessPosition position, IReadOnlyList<ChessMove> legal)
    {
        if (legal.Count > 1 && _random.NextDouble() < 0.28)
            return legal[_random.Next(legal.Count)];

        ChessMove chosen = legal[0];
        int best = int.MinValue;
        foreach (var move in legal)
        {
            var child = position.Clone();
            int captured = Math.Abs(child.GetPieceAt(move.To));
            child.MakeMove(move);
            int score = captured == 0 ? 0 : PieceValues[Math.Min(captured, 6)];
            if (child.IsInCheck()) score += 45;
            if (move.Promotion != 0) score += PieceValues[Clamp(move.Promotion, 1, 6)] - PieceValues[ChessPieceCode.Pawn];
            score += _random.Next(0, 35);
            if (score > best) { best = score; chosen = move; }
        }
        return chosen;
    }

    private int Search(IChessPosition position, int depth, int alpha, int beta, int ply)
    {
        if (position.IsCheckmate()) return -MateScore + ply;
        if (position.IsDraw()) return 0;
        if (depth <= 0) return Evaluate(position);

        var legal = position.GetLegalMoves();
        if (legal.Count == 0) return position.IsInCheck() ? -MateScore + ply : 0;

        // Captures and promotions first improve alpha-beta pruning.
        var ordered = new List<ChessMove>(legal);
        ordered.Sort((a, b) => MoveOrder(position, b).CompareTo(MoveOrder(position, a)));
        foreach (var move in ordered)
        {
            var child = position.Clone();
            child.MakeMove(move);
            int score = -Search(child, depth - 1, -beta, -alpha, ply + 1);
            if (score >= beta) return beta;
            if (score > alpha) alpha = score;
        }
        return alpha;
    }

    private static int MoveOrder(IChessPosition position, ChessMove move)
    {
        int target = Math.Abs(position.GetPieceAt(move.To));
        int score = target == 0 ? 0 : 10 * PieceValues[Math.Min(target, 6)] - PieceValues[ChessPieceCode.Pawn];
        if (move.Promotion != 0) score += PieceValues[Clamp(move.Promotion, 1, 6)];
        return score;
    }

    // Score is always from the side-to-move perspective for negamax.
    private static int Evaluate(IChessPosition position)
    {
        int score = 0;
        for (int square = 0; square < 64; square++)
        {
            int piece = position.GetPieceAt(square);
            if (piece == 0) continue;
            int kind = Math.Abs(piece);
            if (kind > ChessPieceCode.King) continue;
            int color = Math.Sign(piece);
            int file = square % 8;
            int rank = square / 8;
            int relativeRank = color == 1 ? rank : 7 - rank;
            int centerDistance = Math.Abs(3 - file) + Math.Abs(3 - rank);
            int positional = kind switch
            {
                ChessPieceCode.Pawn => relativeRank * 7 + (3 - Math.Abs(3 - file)) * 3,
                ChessPieceCode.Knight => (6 - centerDistance) * 8,
                ChessPieceCode.Bishop => (6 - centerDistance) * 4,
                ChessPieceCode.Queen => (6 - centerDistance) * 2,
                ChessPieceCode.King => -Math.Max(0, 4 - relativeRank) * 3,
                _ => 0
            };
            score += color * (PieceValues[kind] + positional);
        }
        return score * position.SideToMove;
    }

    private static int Clamp(int value, int min, int max) => value < min ? min : (value > max ? max : value);
    private static float Clamp(float value, float min, float max) => value < min ? min : (value > max ? max : value);
}
