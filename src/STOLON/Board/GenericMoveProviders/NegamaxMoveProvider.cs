using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public sealed class NegamaxMoveProvider : IMoveProvider
    {
        private const int WinScore = 1_000_000;
        private readonly MoveApplierRegistry _moveApplierRegistry;
        private readonly int _depth;

        public NegamaxMoveProvider(MoveApplierRegistry registry, int depth = 7) // seven is the minimum to prevent early game [oo, xx] fastwin
        {
            _moveApplierRegistry = registry;
            _depth = depth;
        }

        public bool TryGetMove(BoardState state, ReadOnlySpan<MoveData> availableMoves, [NotNullWhen(true)] out MoveData? pickedMove)
        {
            pickedMove = default;
            if (availableMoves.IsEmpty) throw new Exception();

            // remove moves that have the same result as others
            MoveData[] uniqueMoves = availableMoves.ToArray()
                .Select(m =>
                {
                    GravityAffectedMoveApplier gravityAffectedMoveApplier = _moveApplierRegistry.Get<GravityAffectedMoveApplier>();
                    if (m.ApplierTypeCode == gravityAffectedMoveApplier.TypeCode)
                    {
                        return GravityAffectedMove.GetNormalized(m, state, gravityAffectedMoveApplier);
                    }
                    else
                    {
                        return m;
                    }
                })
                .Distinct()
                .ToArray();

            (MoveData move, int score)[] moveScores = new (MoveData move, int score)[uniqueMoves.Length];

            Parallel.For(0, uniqueMoves.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount / 2) }, i =>
            {
                MoveData move = uniqueMoves[i];

                BoardState child = state.NodeCopy();
                Entity performer = child.CurrentEntity;
                child.Apply(_moveApplierRegistry, move, performer);

                int score = Negamax(child, _depth - 1, int.MinValue / 2, int.MaxValue / 2);
                if (child.CurrentPlayerIndex != state.CurrentPlayerIndex)
                    score = -score;

                moveScores[i] = (move, score);
            });

            // first move with the best score wins for now
            int bestScore = int.MinValue;
            MoveData? bestMove = null;
            foreach ((MoveData move, int score) in moveScores)
            {
                if (bestMove is null || score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                }
            }

            if (bestMove is null) throw new Exception();
            pickedMove = bestMove;

            Console.WriteLine("---");
            foreach ((MoveData move, int score) in moveScores)
            {
                //if (score != 0)
                Console.WriteLine((move.ToString(_moveApplierRegistry), score));
            }
            Console.WriteLine("---");

            return true;
        }

        private int Negamax(BoardState state, int depth, int alpha, int beta)
        {
            if (state.IsTerminal(out int winner))
            {
                if (winner == state.CurrentPlayerIndex)
                {
                    return WinScore - _depth + depth; // prefer faster wins
                }
                else if (winner < 0) // terminal but no winner (tie)
                {
                    return 0;
                }
                else
                {
                    return -WinScore + _depth - depth; // prefer slower losses
                }
            }

            if (depth == 0) return 0; // no eval for now; all non-terminal leaves are ties

            int best = int.MinValue;

            // generate moves for this state (includes the move that ends the turn (MoveData.EndTurn), its returned from GetAvailableMoves())
            Span<MoveData> buffer = stackalloc MoveData[state.GetMaxMoves() + 1];
            int n = state.CurrentEntity.GetAvailableMoves(state, buffer);

            for (int i = 0; i < n; i++)
            {
                BoardState child = state.NodeCopy();
                Entity performer = child.CurrentEntity;
                child.Apply(_moveApplierRegistry, buffer[i], performer);

                bool flipped = child.CurrentPlayerIndex != state.CurrentPlayerIndex; // not every moves flips the current player. one turn can contain multiple moves
                int value = flipped ? -Negamax(child, depth - 1, -beta, -alpha) : Negamax(child, depth - 1, alpha, beta);

                if (value > best) best = value;
                if (best > alpha) alpha = best;
                if (alpha >= beta) break;
            }

            return best;
        }

    }
}