namespace STOLON
{
    public sealed class ColumnDisableMove : IMove
    {
        public readonly int ColumnIndex;

        public ColumnDisableMove(int columnIndex)
        {
            ColumnIndex = columnIndex;
        }

        public void Apply(BoardState state, Entity performer)
        {
            for (int i = 0; i < state.Dimensions.Y; i++)
            {
                state.AddAttributes(new Point(ColumnIndex, i), TileAttributes.Disabled1);
            }

            if (performer is SiloEntity silo)
            {
                silo.LastAbilityUse = state.CurrentCycleIndex;
            }

            state.RegisterMove(this, performer);

            Console.WriteLine(this);
        }

        public void Undo(BoardState state, Entity performer)
        {
            throw new NotImplementedException();
        }

        public string GetCommand()
        {
            return "a@ " + Board.GetCharFromColumnIndex(ColumnIndex);
        }

        public bool Equals(IMove? other)
        {
            return other is ColumnDisableMove otherMove && otherMove.ColumnIndex == ColumnIndex;
        }

        public override string ToString()
        {
            return ColumnIndex.ToString();
        }
    }
}
