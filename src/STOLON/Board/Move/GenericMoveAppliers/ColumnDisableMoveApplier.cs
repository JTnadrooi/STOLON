namespace STOLON
{
    public sealed class ColumnDisableMoveApplier : MoveApplier
    {
        public ColumnDisableMoveApplier() : base()
        {

        }

        public override void Apply(BoardState state, Entity performer, in MoveData move)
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
            performer.MEMBytesUsed += ColumnDisableMove.MEMBytesRequired;
            state.UpdateTiles(UpdateTilesFlags.Move);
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
    }

    public static class ColumnDisableMove
    {
        public const int MEMBytesRequired = 92200; // 92.2kB, cap=128 so 

        public static MoveData CreateMoveForRow(int r, ColumnDisableMoveApplier columnDisableMoveApplier)
        {
            return new MoveData(r, 0, columnDisableMoveApplier.TypeCode);
        }
    }
}
