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
        public readonly int HandlerTypeCode;

        public MoveData(int x, int y, int handlerTypeCode)
        {
            Origin = new Point(x, y);
            HandlerTypeCode = handlerTypeCode;
        }

        public MoveData(Point origin, int handlerTypeCode) : this(origin.X, origin.Y, handlerTypeCode) { }

        public override string ToString()
            => $"{{Origin: {Origin}, HandlerType: {HandlerTypeCode}}}";
        public string ToString(MoveHandlerRegistry moveHandlerRegistry)
            => $"{{Origin: {Origin}, HandlerType: {moveHandlerRegistry.GetByCode(HandlerTypeCode)}}}";

        public bool Equals(MoveData other)
            => Origin == other.Origin && HandlerTypeCode == other.HandlerTypeCode;

        public override bool Equals(object? obj)
            => obj is MoveData other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine(Origin, HandlerTypeCode);

        public static bool operator ==(MoveData left, MoveData right) => left.Equals(right);
        public static bool operator !=(MoveData left, MoveData right) => !left.Equals(right);

        public void Deconstruct(out Point origin, out int handlerTypeCode)
        {
            origin = Origin;
            handlerTypeCode = HandlerTypeCode;
        }

        public static readonly MoveData EndTurn = new MoveData(-15, -15, -1);
        public static readonly MoveData DeclareWin = new MoveData(-16, -16, -1); // unused as ai winchecks get done always. optimalisation possible.
    }

    [Dependency(ServiceLifetime.Singleton)]
    public abstract class MoveHandler
    {
        public readonly int TypeCode;

        private static int s_currentTypeCode = 0;

        public MoveHandler()
        {
            if (GetType() == typeof(UnmanagedMoveHandler))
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
            if (move.HandlerTypeCode != TypeCode)
            {
                throw new InvalidOperationException("Cannot handle unknown move: " + move.ToString());
            }
        }

        public abstract Point? Apply(BoardState state, Entity performer, in MoveData move);
        public abstract void Undo(BoardState state, Entity performer, in MoveData move);

        public abstract string GetCommand(in MoveData move);
    }
}
