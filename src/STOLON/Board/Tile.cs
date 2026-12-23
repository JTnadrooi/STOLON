using System.Runtime.CompilerServices;

namespace STOLON
{
    public readonly struct Tile
    {
        public Point Position { get; } // never changes, the rest is free to change though. It's cheaper to not allocate a new Tile every time a Tile changes.
        public TileAttributes Attributes { get; }

        public const int MaxAttributeCount = 32;

        public Tile(Point position, TileAttributes attributes)
        {
            Position = position;
            Attributes = attributes;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HasAttribute(TileAttributes attribute)
            => (Attributes & attribute) != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HasGravity() => HasAttribute(TileAttributes.GravDown) || HasAttribute(TileAttributes.GravUp);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsSolid() => HasAttribute(TileAttributes.Solid);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsOccupiedByPlayer() => GetOccupiedByPlayerIndex() != -1;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetOccupiedByPlayerIndex()
        {
            if (HasAttribute(TileAttributes.Player0Occupied)) return 0;
            if (HasAttribute(TileAttributes.Player1Occupied)) return 1;
            return -1;
        }

        public Texture2D GetTexture(ITexture2DCollection textures)
        {
            return textures.GetReference("box-96");
        }

        public Rectangle GetHitbox()
        {
            return new Rectangle(Position * new Point(Board.TileSize), new Point(Board.TileSize));
        }

        public Point GetGravityVector()
        {
            if (HasAttribute(TileAttributes.GravDown)) return new Point(0, -1);
            if (HasAttribute(TileAttributes.GravUp)) return new Point(0, 1);
            return new Point(0, 0);
        }

        public Tile DeepCopy()
        {
            return new Tile(Position, Attributes);
        }

        public override string ToString()
        {
            if (Attributes == TileAttributes.None)
                return $"{{Position: {Position}, Attributes: None}}";

            List<string> parts = new List<string>();

            foreach (TileAttributes value in Enum.GetValues(typeof(TileAttributes)))
            {
                if (value == TileAttributes.None)
                    continue;

                if ((Attributes & value) != 0)
                    parts.Add(value.ToString());
            }

            return $"{{Position: {Position}, Attributes: {string.Join(", ", parts)}}}";
        }

        public override int GetHashCode() => Position.GetHashCode();
    }
}
