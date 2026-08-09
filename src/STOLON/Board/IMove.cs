namespace STOLON
{
    public interface IMove : IEquatable<IMove>
    {
        void Apply(BoardState state, Entity performer);
        void Undo(BoardState state, Entity performer);

        string GetCommand();
    }

    public static class MoveExtensions
    {
        public static void ApplyAndOnMove(this IMove move, BoardState state, Entity performer)
        {
            move.Apply(state, performer);
            performer.OnMove(state, move);
        }
    }
}
