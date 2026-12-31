using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public enum MoveSituation
    {
        Neutral,
        MultipleWins,
        SingleWin,
        AllLosing,
        MostlyLosing,
    }

    public class EvaluatedMoveData
    {
        public MoveData Move { get; }
        public int Score { get; }
        public BoardState ParentState { get; }
        public BoardState ChildState { get; }
        public Point? PossibleWinOrigin { get; }
        public Entity Performer => ParentState.CurrentEntity;

        public EvaluatedMoveData(MoveData moveData, BoardState parentState, BoardState childState, Point? possibleWinOrigin, int score)
        {
            Move = moveData;
            ParentState = parentState;
            ChildState = childState;
            PossibleWinOrigin = possibleWinOrigin;
            Score = score;
        }

        public override string ToString()
        {
            return $"{{Move: {Move}, Score: {Score}}}";
        }

        public string ToString(MoveHandlerRegistry moveHandlerRegistry)
        {
            return $"{{Move: {Move.ToString(moveHandlerRegistry)}, Score: {Score}}}";
        }

        public static EvaluatedMoveData PickHighestMoveWithScore(IEnumerable<EvaluatedMoveData> moves) => moves.MaxBy(m => m.Score)!;
        public static (MoveData Move, int Score) PickHighestMoveWithScore(IEnumerable<(MoveData Move, int Score)> moves) => moves.MaxBy(m => m.Score);

        public static MoveSituation GetSituation(ReadOnlySpan<EvaluatedMoveData> moves)
        {
            const int WinScoreThreshold = 1_000_000;

            if (moves.IsEmpty)
                return MoveSituation.Neutral;

            int total = moves.Length;
            int winCount = 0;
            int lossCount = 0;

            for (int i = 0; i < total; i++)
            {
                int score = moves[i].Score;
                if (score >= WinScoreThreshold)
                    winCount++;
                else if (score <= -WinScoreThreshold)
                    lossCount++;
            }

            if (winCount > 1) return MoveSituation.MultipleWins;
            if (winCount == 1) return MoveSituation.SingleWin;
            if (lossCount == total) return MoveSituation.AllLosing;
            if (lossCount * 100 > total * 66) return MoveSituation.MostlyLosing;
            return MoveSituation.Neutral;
        }
    }

    public class NegamaxMoveProvider : MoveProvider
    {
        public override string Id => "negamax";

        public virtual int WinScore => 1_000_000;

        private readonly MoveHandlerRegistry _moveHandlerRegistry;
        private readonly int _depth;

        private Task<EvaluatedMoveData[]>? _pendingComputeTask;
        private Stopwatch? _pendingComputeTaskStopwatch;

        public NegamaxMoveProvider(MoveHandlerRegistry moveHandlerRegistry, int depth = 7) // 7 is the minimum to prevent early game [oo, xx] fastwin
        {
            _moveHandlerRegistry = moveHandlerRegistry;
            _depth = depth;
        }

        public override bool TryGetMove(BoardState state, ReadOnlySpan<MoveData> availableMoves, [NotNullWhen(true)] out MoveProviderGetMoveResult? result)
        {

            if (availableMoves.IsEmpty) throw new InvalidOperationException("Cannot pick move from none.");
            if (availableMoves.Length == 1)
            {
                Logging.Log($"com move provider returning only available move '{availableMoves[0]}'.");
                result = new MoveProviderGetMoveResult(availableMoves[0]);
                return true;
            }

            if (_pendingComputeTask == null)
            {
                BoardState stateSnapshot = state.NodeCopy();
                MoveData[] movesSnapshot = availableMoves.ToArray();

                _pendingComputeTaskStopwatch = Stopwatch.StartNew();
                Logging.Log($">starting negamax tree search.");
                Logging.Log($"{availableMoves.Length} moves available (pre-normalization and deduplication).");
                Logging.Log($"searching with depth {_depth}.");
                _pendingComputeTask = Task.Run(() =>
                {
                    MoveData[] uniqueMoves = movesSnapshot
                        .Select(m =>
                        {
                            GravityAffectedMoveHandler gravityAffectedMoveHandler = _moveHandlerRegistry.Get<GravityAffectedMoveHandler>();
                            if (m.HandlerTypeCode == gravityAffectedMoveHandler.TypeCode)
                            {
                                return gravityAffectedMoveHandler.GetNormalized(m, stateSnapshot);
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
                        Point? possibleWinOrigin = child.Apply(_moveHandlerRegistry, move, performer);

                        int score = Negamax(child, possibleWinOrigin, _depth - 1, int.MinValue / 2, int.MaxValue / 2);
                        if (child.CurrentPlayerIndex != stateSnapshot.CurrentPlayerIndex)
                            score = -score;

                        moveScores[i] = new EvaluatedMoveData(move, stateSnapshot, child, possibleWinOrigin, score);

                        //Console.WriteLine(moveScores[i].ToString(_moveHandlerRegistry));
                    });

                    return moveScores;
                });
            }

            if (_pendingComputeTask.IsCompleted)
            {
                EvaluatedMoveData[] moveScores = _pendingComputeTask.GetAwaiter().GetResult();
                Logging.Log($"<tree search complete, took {_pendingComputeTaskStopwatch.ElapsedMilliseconds}ms.");
                Logging.Log($">deep-evaluating moves.");
                EvaluatedMoveData[] evaluatedMoveScores = moveScores.Select(evaluatedMove =>
                    new EvaluatedMoveData(
                        evaluatedMove.Move,
                        evaluatedMove.ParentState,
                        evaluatedMove.ChildState,
                        evaluatedMove.PossibleWinOrigin,
                        DeepEvaluate(evaluatedMove)
                    )
                ).ToArray();
                Logging.Success();
                Logging.Log($">listing deep-evaluated moves.");

                for (int i = 0; i < evaluatedMoveScores.Length; i++)
                {
                    EvaluatedMoveData evaluatedMoveData = evaluatedMoveScores[i];
                    Logging.Log($"{i}. {evaluatedMoveData}");
                }

                Logging.Log($"<finished.");

                result = new MoveProviderGetMoveResult(EvaluatedMoveData.PickHighestMoveWithScore(evaluatedMoveScores).Move, evaluatedMoveScores);

                _pendingComputeTaskStopwatch = null;
                _pendingComputeTask = null;
                return true;
            }
            else // still searching
            {
                result = null;
                return false;
            }
        }

        protected int Negamax(BoardState state, Point? possibleWinOrigin, int depth, int alpha, int beta)
        {
            if (state.IsTerminal(out int winner, possibleWinOrigin))
            {
                // "prefer" logic commented out bc that will be for the outer evaluator to decide. (+ uncommenting also makes it a bit slower, ~15%)
                if (winner == state.CurrentPlayerIndex)
                {
                    //return WinScore - _depth + depth; // prefer faster wins
                    return WinScore;
                }
                else if (winner == -1) // terminal but no winner (tie)
                {
                    return 0;
                }
                else
                {
                    //return -WinScore + _depth - depth; // prefer slower losses
                    return -WinScore;
                }
            }

            // commented bc (findings); 
            // whatever value this returns will need to be scored from the perspective of the AI, not the current player (reason unknown as the win check doesnt need to be inverted and is from current perspective)
            // also, this returning to many different values makes the algorithm super slow
            // for now the eval will only apply to the outerloop
            //if (depth == 0) return Evaluate(state);
            if (depth == 0)
            {
                return 0;
            }

            int best = int.MinValue;

            // generate moves for this state (includes the move that ends the turn (MoveData.EndTurn), its returned from GetAvailableMoves())
            Span<MoveData> buffer = stackalloc MoveData[state.GetMaxMoves()];
            int n = state.CurrentEntity.GetAvailableMoves(state, buffer);

            for (int i = 0; i < n; i++)
            {
                BoardState child = state.NodeCopy();
                Entity performer = child.CurrentEntity;
                Point? possibleChildWinOrigin = child.Apply(_moveHandlerRegistry, buffer[i], performer);

                bool flipped = child.CurrentPlayerIndex != state.CurrentPlayerIndex; // not every moves flips the current player. one turn can contain multiple moves
                int value = flipped ? -Negamax(child, possibleChildWinOrigin, depth - 1, -beta, -alpha) : Negamax(child, possibleChildWinOrigin, depth - 1, alpha, beta);

                if (value > best) best = value;
                if (best > alpha) alpha = best;
                if (alpha >= beta) break;
            }

            return best;
        }

        protected virtual int DeepEvaluate(EvaluatedMoveData evaluatedMoveData)
        {
            return evaluatedMoveData.Score;
        }
    }
}