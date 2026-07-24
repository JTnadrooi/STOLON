using System.Runtime.CompilerServices;

namespace STOLON
{
    public readonly struct Tile : ICloneable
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

        // for multithread magic.
        public Tile Clone() => new Tile(Position, Attributes);

        object ICloneable.Clone() => Clone();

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

        public static Tile[,] GetTiles(Point dimensions, bool random = false)
        {
            Tile[,] tiles = new Tile[dimensions.X, dimensions.Y];
            Random rnd = new Random();

            for (int x = 0; x < dimensions.X; x++)
            {
                for (int y = 0; y < dimensions.Y; y++)
                {
                    TileAttributes attributes = TileAttributes.Default;

                    if (y >= (int)(dimensions.Y / 2))
                    {
                        if (y >= dimensions.Y / 2)
                        {
                            attributes &= ~TileAttributes.GravDown;
                            attributes |= TileAttributes.GravUp;
                        }
                    }

                    tiles[x, y] = new Tile(new Point(x, y), attributes);
                }
            }

            return tiles;
        }
    }
}
