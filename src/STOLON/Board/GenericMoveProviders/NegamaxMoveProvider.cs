using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public readonly struct EvaluatedMoveData
    {
        public readonly MoveData Move;
        public readonly int Score;

        public EvaluatedMoveData(MoveData moveData, int score)
        {
            Move = moveData;
            Score = score;
        }
    }

    public class NegamaxMoveProvider : IMoveProvider
    {
        public virtual int WinScore => 1_000_000;

        private readonly MoveApplierRegistry _moveApplierRegistry;
        private readonly int _depth;

        private Task<MoveData>? _pendingComputeTask;

        public NegamaxMoveProvider(MoveApplierRegistry registry, int depth = 7) // seven is the minimum to prevent early game [oo, xx] fastwin
        {
            _moveApplierRegistry = registry;
            _depth = depth;
        }

        public virtual bool TryGetMove(BoardState state, ReadOnlySpan<MoveData> availableMoves, [NotNullWhen(true)] out MoveData? pickedMove)
        {
            if (availableMoves.IsEmpty) throw new Exception();
            if (availableMoves.Length == 1)
            {
                pickedMove = availableMoves[0];
                return true;
            }

            if (_pendingComputeTask == null)
            {
                BoardState stateSnapshot = state.NodeCopy();
                MoveData[] movesSnapshot = availableMoves.ToArray();

                _pendingComputeTask = Task.Run(() =>
                {
                    MoveData[] uniqueMoves = movesSnapshot
                        .Select(m =>
                        {
                            GravityAffectedMoveApplier gravityAffectedMoveApplier = _moveApplierRegistry.Get<GravityAffectedMoveApplier>();
                            if (m.ApplierTypeCode == gravityAffectedMoveApplier.TypeCode)
                            {
                                return GravityAffectedMove.GetNormalized(m, stateSnapshot, gravityAffectedMoveApplier);
                            }
                            else
                            {
                                return m;
                            }
                        })
                        .Distinct()
                        .ToArray();

                    EvaluatedMoveData[] moveScores = new EvaluatedMoveData[uniqueMoves.Length];

                    Parallel.For(0, uniqueMoves.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount / 2) }, i =>
                    {
                        MoveData move = uniqueMoves[i];

                        BoardState child = stateSnapshot.NodeCopy();
                        Entity performer = child.CurrentEntity;
                        child.Apply(_moveApplierRegistry, move, performer);

                        int score = Negamax(child, _depth - 1, int.MinValue / 2, int.MaxValue / 2);
                        if (child.CurrentPlayerIndex != stateSnapshot.CurrentPlayerIndex)
                            score = -score;

                        moveScores[i] = new EvaluatedMoveData(move, score);
                    });

                    return Pick(moveScores);
                });
            }

            if (_pendingComputeTask.IsCompleted)
            {
                pickedMove = _pendingComputeTask.GetAwaiter().GetResult();
                _pendingComputeTask = null;
                return true;
            }
            else // still searching
            {
                pickedMove = null;
                return false;
            }
        }

        protected int Negamax(BoardState state, int depth, int alpha, int beta)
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

            if (depth == 0) return Evaluate(state);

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

        protected virtual int Evaluate(BoardState state) // does NOT eval terminal states
        {
            return 0;
        }

        protected virtual MoveData Pick(EvaluatedMoveData[] evaluatedMoves)
        {
            // first move with the best score wins
            int bestScore = int.MinValue;
            MoveData? bestMove = null;
            foreach (EvaluatedMoveData evaluatedMoveData in evaluatedMoves)
            {
                if (bestMove is null || evaluatedMoveData.Score > bestScore)
                {
                    bestScore = evaluatedMoveData.Score;
                    bestMove = evaluatedMoveData.Move;
                }
            }

            if (bestMove is null) throw new Exception();

            return bestMove.Value;
        }
    }
}