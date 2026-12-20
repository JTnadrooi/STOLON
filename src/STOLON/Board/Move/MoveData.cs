namespace STOLON
{
    [Flags]
    public enum MoveFlags
    {
        None = 0,
        PreMoveAbility,
        PostMoveAbility,
    }

    public readonly struct MoveData : IEquatable<MoveData>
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
            => $"{{Origin: {Origin}, ApplierType: {ApplierTypeCode}}}";
        public string ToString(MoveApplierRegistry moveApplierRegistry)
            => $"{{Origin: {Origin}, ApplierType: {moveApplierRegistry.GetByCode(ApplierTypeCode)}}}";

        public bool Equals(MoveData other)
            => Origin == other.Origin && ApplierTypeCode == other.ApplierTypeCode;

        public override bool Equals(object? obj)
            => obj is MoveData other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine(Origin, ApplierTypeCode);

        public static bool operator ==(MoveData left, MoveData right) => left.Equals(right);
        public static bool operator !=(MoveData left, MoveData right) => !left.Equals(right);

        public void Deconstruct(out Point origin, out int applierTypeCode)
        {
            origin = Origin;
            applierTypeCode = ApplierTypeCode;
        }

        public static readonly MoveData EndTurn = new MoveData(-15, -15, -1);
        public static readonly MoveData DeclareWin = new MoveData(-16, -16, -1); // unused as ai winchecks get done always. optimalisation possible.
    }

    [Dependency(ServiceLifetime.Singleton)]
    public abstract class MoveApplier
    {
        public readonly int TypeCode;

        private static int s_currentTypeCode = 0;

        public MoveApplier()
        {
            if (GetType() == typeof(UnmanagedMoveApplier))
            {
                TypeCode = -1;
            }
            else
            {
                TypeCode = s_currentTypeCode++;
            }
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
}
