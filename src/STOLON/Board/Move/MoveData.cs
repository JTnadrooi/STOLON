namespace STOLON
{
    [Flags]
    public enum MoveFlags
    {
        None = 0,
        PreMoveAbility,
        PostMoveAbility,
    }

    public readonly struct MoveData
    {
        public readonly Point Origin;
        public readonly int ApplierTypeCode;

        public MoveData(int x, int y, int applierTypeCode)
        {
            Origin = new Point(x, y);
            ApplierTypeCode = applierTypeCode;
        }

        public MoveData(Point origin, int applierTypeCode) : this(origin.X, origin.Y, applierTypeCode) { }

        public override string ToString()
        {
            return $"{{Origin: {Origin}, ApplierType: {ApplierTypeCode.ToString()}}}";
        }
    }

    [Dependency(ServiceLifetime.Singleton)]
    public abstract class MoveApplier
    {
        public readonly int TypeCode;

        private static int s_currentTypeCode = 0;

        public MoveApplier()
        {
            TypeCode = s_currentTypeCode++;
        }

        protected void ThrowIfInvalidMove(in MoveData move)
        {
            if (move.ApplierTypeCode != TypeCode)
            {
                throw new InvalidOperationException("Cannot handle unknown move: " + move.ToString());
            }
        }

        public abstract void Apply(BoardState state, Entity performer, in MoveData move);
        public abstract void Undo(BoardState state, Entity performer, in MoveData move);

        public abstract string GetCommand(in MoveData move);
    }

    public static class MoveApplierExtensions
    {
        public static void ApplyAndOnMove(this MoveApplier applier, BoardState state, Entity performer, MoveData move)
        {
            applier.Apply(state, performer, move);
            performer.OnMove(state, move);
        }
    }
}
