namespace STOLON
{
    public interface IMove : IEquatable<IMove>
    {
        void Apply(BoardState state, Entity performer);
        void Undo(BoardState state, Entity performer);

        string GetCommand();
    }
}
