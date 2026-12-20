using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public interface IMoveProvider
    {
        // called every frame, not relevant if returns true on first call, but relevant if this will be async'ed in the future
        // (would return false untill task is done)
        bool TryGetMove(BoardState state, ReadOnlySpan<MoveData> availableMoves, [NotNullWhen(true)] out MoveData? pickedMove);
    }
}
