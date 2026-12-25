namespace STOLON
{
    public sealed class ColumnDisableMoveHandler : MoveHandler
    {
        public const int MEMBytesRequired = 92_200; // 92.2kB, cap=128 so 

        public ColumnDisableMoveHandler() : base()
        {

        }

        public override Point? Apply(BoardState state, Entity performer, in MoveData move)
        {
            ThrowIfInvalidMove(move);

            for (int i = 0; i < state.Dimensions.Y; i++)
            {
                state.AddAttributes(new Point(move.Origin.X, i), TileAttributes.Disabled1);
            }

            if (performer is SiloEntity silo)
            {
                silo.LastAbilityUse = state.CurrentTurnIndex;
            }

            state.CurrentMoveIndex++;
            performer.MEMBytesUsed += MEMBytesRequired;
            state.UpdateTiles(UpdateTilesFlags.Move);

            return null;
        }

        public override void Undo(BoardState state, Entity performer, in MoveData move)
        {
            ThrowIfInvalidMove(move);

            throw new NotImplementedException();
        }

        public override string GetCommand(in MoveData move)
        {
            ThrowIfInvalidMove(move);

            return "a@ " + Board.GetCharFromColumnIndex(move.Origin.X);
        }

        public MoveData CreateForRow(int r)
        {
            return new MoveData(r, 0, TypeCode);
        }
    }
}
