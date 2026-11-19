using Autofac;
using MonoGame.Extended.BitmapFonts;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    public sealed class Board : IComponent
    {
        public Camera2D Camera { get; }

        public BoardState InitialState { get; }
        public BoardState State => _state;

        public Matrix Transform { get; set; }
        public Vector2 Offset { get; set; } = Vector2.Zero;

        public Point? HoveredTile;

        private readonly ITexture2DCollection _textures;
        private readonly IFont2DCollection _fonts;
        private readonly BoardState _state;

        private readonly float[,] _hoverProgress;
        private readonly float[,] _attributeDitherProgress;
        private readonly TileAttributes[,] _previousVisualAttributes;

        public const int TileSize = 96;
        private const float HoverLerpSpeed = 0.15f;
        private const float AttributeLerpSpeed = 0.1f;
        private const float DitherThreshold = 0.1f;

        public Board(ITexture2DCollection textures, IFont2DCollection fonts, BoardState initialState)
        {
            _textures = textures;
            _fonts = fonts;
            InitialState = initialState.DeepCopy();

            _state = initialState;

            _hoverProgress = new float[initialState.Dimensions.X, initialState.Dimensions.Y];
            _attributeDitherProgress = new float[initialState.Dimensions.X, initialState.Dimensions.Y];
            _previousVisualAttributes = new TileAttributes[initialState.Dimensions.X, initialState.Dimensions.Y];

            for (int x = 0; x < initialState.Dimensions.X; x++)
                for (int y = 0; y < initialState.Dimensions.Y; y++)
                    _previousVisualAttributes[x, y] = GetVisualAttributes(initialState.Tiles[x, y].Attributes);

            Camera = new Camera2D()
            {
                Zoom = 1f
            };
        }

        public void Update(int elapsedMilliseconds)
        {
            for (int x = 0; x < _state.Dimensions.X; x++)
                for (int y = 0; y < _state.Dimensions.Y; y++)
                {
                    float target = (HoveredTile is not null && HoveredTile.Value.X == x && HoveredTile.Value.Y == y) ? 1f : 0f;
                    _hoverProgress[x, y] = MathHelper.Lerp(_hoverProgress[x, y], target, HoverLerpSpeed);
                }

            // attribute-change flash tracking
            for (int x = 0; x < _state.Dimensions.X; x++)
                for (int y = 0; y < _state.Dimensions.Y; y++)
                {
                    TileAttributes currentVisualAttributes = GetVisualAttributes(_state.Tiles[x, y].Attributes);

                    if (currentVisualAttributes != _previousVisualAttributes[x, y])
                    {
                        _attributeDitherProgress[x, y] = 1f;
                        _previousVisualAttributes[x, y] = currentVisualAttributes;
                    }
                    else if (_attributeDitherProgress[x, y] > DitherThreshold)
                    {
                        _attributeDitherProgress[x, y] = MathHelper.Lerp(_attributeDitherProgress[x, y], 0f, AttributeLerpSpeed);
                    }
                }
        }

        public void Draw(DrawingContext drawingContext)
        {
            Matrix original = drawingContext.TransformMatrix!.Value; // this is the window drawtransform

            drawingContext.TransformMatrix = Camera.DrawTransform * original;

            float totalWidth = _state.Dimensions.X * TileSize;
            float totalHeight = _state.Dimensions.Y * TileSize;

            for (int row = 0; row <= _state.Dimensions.Y; row++)
            {
                float y = row * TileSize;
                Vector2 start = new Vector2(0, y);
                Vector2 end = new Vector2(totalWidth, y);
                Camera.OnPixel(ref start);
                Camera.OnPixel(ref end);
                drawingContext.DrawLine(start, end, Color.White, thickness: Camera.AntiScale.X);
            }

            for (int col = 0; col <= _state.Dimensions.X; col++)
            {
                float x = col * TileSize;
                Vector2 start = new Vector2(x, 0);
                Vector2 end = new Vector2(x, totalHeight);
                Camera.OnPixel(ref start);
                Camera.OnPixel(ref end);
                drawingContext.DrawLine(start, end, Color.White, thickness: Camera.AntiScale.X);
            }

            for (int x = 0; x < _state.Dimensions.X; x++)
            {
                for (int y = 0; y < _state.Dimensions.Y; y++)
                {
                    ref Tile tile = ref _state.Tiles[x, y];
                    Vector2 tileWorldPos = tile.Position.ToVector2() * new Vector2(TileSize);
                    Camera.OnPixel(ref tileWorldPos);

                    int playerId = tile.GetOccupiedByPlayerIndex();
                    if (playerId != -1)
                    {
                        drawingContext.Draw(_textures.GetReference("player" + playerId + "_item-96"), tileWorldPos);
                    }

                    if (!tile.IsOccupiedByPlayer())
                    {
                        if (tile.HasAttribute(TileAttributes.GravUp))
                        {
                            drawingContext.Draw(_textures.GetReference("att-GravUp"), tileWorldPos + new Vector2(10, TileSize - 10 - 8), scale: Camera.AntiScale);
                        }
                        if (tile.HasAttribute(TileAttributes.Disabled))
                        {
                            drawingContext.Draw(_textures.GetReference("att-Disabled"), tileWorldPos + new Vector2(10, TileSize - 10 - 8), scale: Camera.AntiScale);
                        }

                        drawingContext.DrawString(_fonts.Medium, Board.GetCoordsFromPoint(new Point(x, y)), tileWorldPos + new Vector2(10, 10), scale: Camera.AntiScale * (1f + _hoverProgress[x, y]));
                    }

                    if (_attributeDitherProgress[x, y] > DitherThreshold)
                    {
                        drawingContext.DrawDither(tileWorldPos, new Point(TileSize, TileSize), _attributeDitherProgress[x, y], Color.White, scale: Camera.AntiScale);
                    }
                }
            }

            drawingContext.TransformMatrix = original;
        }

        public Stat[] GetStats()
        {
            Stat currentPlayerStat = new Stat("Current", _state.IsMirror ? $"{_state.CurrentEntity.Definition.Name} ({_state.CurrentPlayerIndex})" : _state.CurrentEntity.Definition.Name);
            Stat cycleIndexStat = new Stat("Cycle", _state.CurrentCycleIndex);
            Stat turnIndexStat = new Stat("Turn", _state.CurrentTurnIndex);

            return [
                currentPlayerStat,
                cycleIndexStat,
                turnIndexStat,
                Stat.CreateDivider(5),
            ];
        }

        /// <summary>
        /// Gets the screen board bouns, uses <see cref="Transform"/>.
        /// </summary>
        public Rectangle GetScreenBoardBounds()
        {
            return Camera.Project(new Rectangle(0, 0, State.Dimensions.X * TileSize, State.Dimensions.Y * TileSize));
        }

        public Point? GetTileAtWorldPosition(Vector2 worldPosition)
        {
            int tileX = (int)MathF.Floor(worldPosition.X / TileSize);
            int tileY = (int)MathF.Floor(worldPosition.Y / TileSize);

            return tileX >= 0 && tileY >= 0 && tileX < _state.Dimensions.X && tileY < _state.Dimensions.Y
                ? new Point(tileX, tileY)
                : null;
        }

        /// <summary>
        /// Collapses some attributes into the same visual value to avoid certain flashes.
        /// </summary>
        private static TileAttributes GetVisualAttributes(TileAttributes attributes)
            => (attributes & TileAttributes.Disabled) != 0 ? attributes | TileAttributes.Disabled : attributes;

        public Point? GetTileAtScreenPosition(Vector2 screenPosition)
            => GetTileAtWorldPosition(Camera.Project(screenPosition));

        public static string GetPlayerSymbol(int playerIndex) => playerIndex switch
        {
            0 => "o",
            1 => "x",
            2 => ".",
            3 => "-",
            4 => "v",
            5 => "~",
            _ => throw new Exception()
        };

        public static int GetColumnIndexFromChar(char column)
        {
            if (!char.IsLetter(column) || char.ToLowerInvariant(column) < 'a' || char.ToLowerInvariant(column) > 'z')
                throw new ArgumentOutOfRangeException(nameof(column), "Column must be a letter.");

            return char.ToLowerInvariant(column) - 'a';
        }

        public static char GetCharFromColumnIndex(int columnIndex)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(columnIndex, 0);

            return (char)('a' + columnIndex);
        }

        public static Point GetPointFromCoords(string coords) // example: a1
        {
            if (string.IsNullOrWhiteSpace(coords) || coords.Length != 2)
                throw new ArgumentException("Invalid coordinates");

            char file = char.ToLower(coords[0]);
            char rank = coords[1];

            if (file < 'a' || rank < '1')
                throw new ArgumentException("Invalid coordinates");

            int x = file - 'a';
            int y = rank - '1';

            return new Point(x, y);
        }

        public static string GetCoordsFromPoint(Point point)
        {
            if (point.X < 0 || point.Y < 0)
                throw new ArgumentException("Invalid point");

            char file = (char)('a' + point.X);
            char rank = (char)('1' + point.Y);

            return $"{file}{rank}";
        }
    }
}