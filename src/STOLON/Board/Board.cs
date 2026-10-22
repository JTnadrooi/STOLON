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

        public float BaseZoom => _desiredZoom;

        private readonly ITexture2DCollection _textures;
        private readonly IFont2DCollection _fonts;
        private readonly IInputManager _input;
        private readonly ILogger _logger;
        private readonly Shell _shell;
        private readonly BoardState _state;

        private float _desiredZoom;
        private Vector2 _desiredCameraPos;

        public const int TileSize = 96;

        public Board(ITexture2DCollection textures, IFont2DCollection fonts, IInputManager input, ILogger logger, Shell shell, BoardState initialState)
        {
            _textures = textures;
            _fonts = fonts;
            _input = input;
            _logger = logger;
            _shell = shell;
            InitialState = initialState.DeepCopy();

            _state = initialState;
            _desiredZoom = MathF.Max(0.45f, 4f / initialState.Dimensions.X) * 0.6f;
            _desiredCameraPos = new Vector2(initialState.Dimensions.X / 2f, initialState.Dimensions.Y / 2f) * TileSize;

            Camera = new Camera2D()
            {
                Position = _desiredCameraPos,
                Zoom = 1f
            };
        }

        public void Update(int elapsedMilliseconds)
        {
            Vector2 worldMousePos = _input.Mouse.GetTransformedMousePosition(Transform * Camera.Transform);

            int mouseStateCoefficient = _input.Mouse.GetCoefficient();

            if (_input.IsPressed(Keys.LeftShift))
            {
                if (mouseStateCoefficient == 0) mouseStateCoefficient = 1;

                if (_input.IsPressed(Keys.D))
                    _desiredCameraPos.X += 1;
                if (_input.IsPressed(Keys.A))
                    _desiredCameraPos.X += -1;

                if (_input.IsPressed(Keys.W))
                    _desiredCameraPos.Y += 1;
                if (_input.IsPressed(Keys.S))
                    _desiredCameraPos.Y += -1;

                if (_input.IsPressed(Keys.Space))
                {
                    if (State.CurrentEntity.TurnBytesUsed > 0)
                    {
                        _shell.Command("tend");
                    }
                }
            }

            _desiredZoom = 0.3f * Math.Min((float)Camera.Dimensions.X / BoardWindow.InitialSizeX, (float)Camera.Dimensions.Y / BoardWindow.InitialSizeY);
            //if (_input.IsPressed(MouseButton.Right)) _desiredCameraPos += (_input.PreviousMouse.Position - _input.CurrentMouse.Position).ToVector2(); // do this smarterly.

            float smoothness = 0.003f;
            Camera.Zoom += (_desiredZoom - Camera.Zoom) * 0.1f + mouseStateCoefficient * smoothness;
            Camera.Position += (_desiredCameraPos - Camera.Position) * 0.1f + (worldMousePos - Camera.Position) * smoothness * Math.Abs(mouseStateCoefficient);

            Entity currentEntity = _state.CurrentEntity; // done to prevent Move.Apply changing it
            ReadOnlySpan<IMove> availableMoves = currentEntity.GetAvailableMoves(_state);
            if (currentEntity.MoveProvider.TryGetMove(_state, availableMoves, out IMove? move))
            {
                if (currentEntity.MoveProvider is UserMoveProvider)
                {
                    string? moveCommand = move.GetCommand();
                    _shell.Command(moveCommand);
                }
                else
                {
                    move.ApplyAndOnMove(_state, currentEntity);
                }

                if (currentEntity.HasWon(_state))
                {
                    _shell.WriteLine("Winner!");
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
                        drawingContext.DrawString(_fonts.Medium, Board.GetCoordsFromPoint(new Point(x, y)), tileWorldPos + new Vector2(10, 10), scale: Camera.AntiScale);
                    }

                    //drawingContext.Draw(_textures.GetReference("att-Disabled"), tileWorldPos + new Vector2(10, 10), scale: Camera.AntiScale);
                }
            }

            drawingContext.TransformMatrix = original;

            //drawingContext.RegisterDraw(this, new Rectangle());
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
                Stat.GetDivStat(5),
                Stat.GetTitleStat("Cycle Info"),
                new Stat("Moves left", 0),
                new Stat("Abilities left", 0),
            ];
        }

        /// <summary>
        /// Gets the screen board bouns, uses <see cref="Transform"/>.
        /// </summary>
        public Rectangle GetScreenBoardBounds()
        {
            return Camera.Project(new Rectangle(0, 0, State.Dimensions.X * TileSize, State.Dimensions.Y * TileSize));
        }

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

        public static Point GetPointFromCoords(string coords) // ex: a1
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
