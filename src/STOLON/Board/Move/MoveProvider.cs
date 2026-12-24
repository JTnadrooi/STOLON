using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    [Dependency(ServiceLifetime.Singleton)]
    public abstract class MoveProvider
    {
        public abstract string Id { get; }

        // called every frame, not relevant if returns true on first call, but relevant if this will be async'ed in the future
        // (would return false untill task is done)
        public abstract bool TryGetMove(BoardState state, ReadOnlySpan<MoveData> availableMoves, [NotNullWhen(true)] out MoveData? pickedMove);
    }
}
