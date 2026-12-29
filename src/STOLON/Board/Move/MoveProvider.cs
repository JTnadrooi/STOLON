using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public class MoveProviderGetMoveResult
    {
        public MoveData PickedMove;
        public ImmutableArray<EvaluatedMoveData>? EvaluatedMoveDatas;

        public MoveProviderGetMoveResult(MoveData pickedMove, IEnumerable<EvaluatedMoveData>? evaluatedMoveDatas = null)
        {
            PickedMove = pickedMove;
            EvaluatedMoveDatas = evaluatedMoveDatas?.ToImmutableArray();
        }
    }

    [Dependency(ServiceLifetime.Singleton)]
    public abstract class MoveProvider
    {
        public abstract string Id { get; }

        // called every frame, not relevant if returns true on first call, but relevant if this will be async'ed in the future
        // (would return false untill task is done)
        public abstract bool TryGetMove(BoardState state, ReadOnlySpan<MoveData> availableMoves, [NotNullWhen(true)] out MoveProviderGetMoveResult? result);
    }
}
