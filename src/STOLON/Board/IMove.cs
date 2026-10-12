namespace STOLON
{
    [Flags]
    public enum MoveFlags
    {
        None = 0,
        PreMoveAbility,
        PostMoveAbility,
    }

    public interface IMove : IEquatable<IMove>
    {
        void Apply(BoardState state, Entity performer);
        void Undo(BoardState state, Entity performer);

        string GetCommand();
        static MoveFlags GetFlags() => MoveFlags.None;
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
