using MonoGame.Extended;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static STOLON.BoardWindow;
using static System.Net.Mime.MediaTypeNames;

namespace STOLON
{
    public class BoardWindow : Window
    {
        public class ShortcutView : IComponent
        {
            public Rectangle _bounds;
            public const int BoundsMargin = 16;
            public const int MaxWidth = 96;

            private const int ButtonWidth = 80;
            private const int ButtonHeight = 16;
            private const int ElementMargin = 8;

            private const int VersusButtonSize = 16;
            private const int VersusRowWidth = 80;
            private const string VersusText = "VS";

            private readonly BoardWindow _window;
            private StatsView _stats;
            private readonly TextButton _endTurnButton;
            private readonly TextButton _checkWinButton;
            private readonly TextButton _versusLeftButton;
            private readonly TextButton _versusRightButton;
            private TextButton? _currentPlayerButton;

            private Vector2 _versusTextPos;

            public ShortcutView(BoardWindow window)
            {
                _window = window;
                _stats = new StatsView(window._fonts.Medium);

                _checkWinButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = "Check win",
                    HoverText = "> Check win <",
                    OnClick = () => window._shell.Command("chwin"),
                };

                _endTurnButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = "End turn",
                    HoverText = "> End turn <",
                    OnClick = () => window._shell.Command("tend" + (window._input.IsPressed(Keys.LeftShift) ? " --force" : string.Empty)),
                };

                _versusLeftButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = _window._board.State.Player1.Definition.SymbolNotation,
                    OnClick = () =>
                    {
                        PlayerWindow playerWindow = _window.GetPlayerWindow(_window._board.State.Player1);
                        playerWindow.Focus();
                        playerWindow.Wiggle();
                    }
                };
                _versusRightButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = _window._board.State.Player2.Definition.SymbolNotation,
                    OnClick = () =>
                    {
                        PlayerWindow playerWindow = _window.GetPlayerWindow(_window._board.State.Player2);
                        playerWindow.Focus();
                        playerWindow.Wiggle();
                    }
                };
            }

            public void TriggerEndTurnWiggle()
            {
                _endTurnButton.TriggerWiggle();
            }

            public void Update(int elapsedMilliseconds)
            {
                Rectangle boardBounds = _window._board.GetScreenBoardBounds();
                _bounds = new Rectangle(Math.Min(boardBounds.X - BoundsMargin - MaxWidth, -2), BoundsMargin, MaxWidth, _window.InnerBounds.Height - BoundsMargin * 2);

                // LAYOUT: end turn button -> vs row -> check win button -> stats
                int endTurnY = _bounds.Y + ElementMargin;
                int versusY = endTurnY + ButtonHeight + ElementMargin;
                int checkWinY = versusY + VersusButtonSize + ElementMargin;
                int statsY = checkWinY + ButtonHeight + 2;

                // end turn
                _endTurnButton.Bounds = new Rectangle(
                    (int)(_bounds.X + (_bounds.Width - ButtonWidth) / 2),
                    endTurnY,
                    ButtonWidth,
                    ButtonHeight);
                _endTurnButton.Transform = _window.Transform;
                _endTurnButton.Update(elapsedMilliseconds);

                // vs
                int versusX = _bounds.X + (_bounds.Width - VersusRowWidth) / 2;

                _versusLeftButton.Bounds = new Rectangle(versusX, versusY, VersusButtonSize, VersusButtonSize);
                _versusLeftButton.Transform = _window.Transform;
                _versusLeftButton.Update(elapsedMilliseconds);

                _versusRightButton.Bounds = new Rectangle(
                    versusX + VersusRowWidth - VersusButtonSize,
                    versusY,
                    VersusButtonSize,
                    VersusButtonSize);
                _versusRightButton.Transform = _window.Transform;
                _versusRightButton.Update(elapsedMilliseconds);

                Vector2 versusTextSize = _window._fonts.Medium.FastMeasure(VersusText);
                _versusTextPos = Centering.Center(versusTextSize.ToPoint(), new Rectangle(versusX, versusY, VersusRowWidth, VersusButtonSize));
                NumberHelper.OnPixel(ref _versusTextPos);

                // check win
                _checkWinButton.Bounds = new Rectangle(
                    (int)(_bounds.X + (_bounds.Width - ButtonWidth) / 2),
                    checkWinY,
                    ButtonWidth,
                    ButtonHeight);
                _checkWinButton.Transform = _window.Transform;
                _checkWinButton.Update(elapsedMilliseconds);

                // stats
                _stats.SetStats(_window._board.GetStats());
                _stats.Position = _bounds.Location.ToVector2() + new Vector2(2, statsY - _bounds.Y);
                _stats.Size = new Point(_bounds.Width - 2, _bounds.Height - (statsY - _bounds.Y) - 2);
                _stats.Update(elapsedMilliseconds);

                // misc
                _currentPlayerButton =
                    _window._board.State.CurrentEntity == _window._board.State.Player1 ? _versusLeftButton :
                    _window._board.State.CurrentEntity == _window._board.State.Player2 ? _versusRightButton :
                    null;
            }

            public void Draw(DrawingContext drawingContext)
            {
                drawingContext.DrawFilledRoundedRectangle(_bounds, insideColor: Color.Black);
                _stats.Draw(drawingContext);

                _endTurnButton.Draw(drawingContext);

                _versusLeftButton.Draw(drawingContext);
                drawingContext.DrawString(_window._fonts.Medium, VersusText, _versusTextPos, color: Color.White);
                _versusRightButton.Draw(drawingContext);

                _checkWinButton.Draw(drawingContext);

                Rectangle screenDrawBounds = _bounds;
                screenDrawBounds.X += _window.InnerBounds.X;
                screenDrawBounds.Y += _window.InnerBounds.Y;

                if (_currentPlayerButton != null)
                {
                    Rectangle highlightBounds = _currentPlayerButton.Bounds;
                    highlightBounds.Inflate(3, 3);
                    drawingContext.DrawRoundedRectangle(highlightBounds);
                }

                _checkWinButton.Draw(drawingContext);

                drawingContext.RegisterDraw(this, screenDrawBounds, _window);
            }
        }

        private readonly IFont2DCollection _fonts;
        private readonly IInputManager _input;
        private readonly ILogger _logger;
        private readonly Address _address;
        private readonly Shell _shell;
        private readonly CommandManager _commandManager;

        public const int InitialSizeX = 352;
        public const int InitialSizeY = 256;

        private ShortcutView _shortcuts;

        private readonly Board _board;
        public Board Board => _board;
        public ShortcutView Shortcuts => _shortcuts;

        public float _targetZoom;
        public Vector2 _targetCameraPos;

        public BoardWindow(
            WindowDependencies deps,
            ILogger logger,
            Shell shell,
            CommandManager commandManager,
            Address address, Entity player1, Entity player2) : base(deps, InitialSizeX, InitialSizeY)
        {
            _fonts = deps.Fonts;
            _input = deps.Input;
            _logger = logger;
            _commandManager = commandManager;
            _address = address;

            BoardState initialState = address.GetInitialState(player1, player2);

            _board = new Board(deps.Textures, deps.Fonts, initialState);
            _board.Camera.ScreenOffset = new Vector2(ComputeDesiredOffset(), 0); // 50
            _shortcuts = new ShortcutView(this);
            _shell = shell;

            _targetZoom = MathF.Max(0.45f, 4f / initialState.Dimensions.X) * 0.6f;
            _targetCameraPos = new Vector2(initialState.Dimensions.X / 2f, initialState.Dimensions.Y / 2f) * Board.TileSize;

            Board.Camera.Position = _targetCameraPos;

            IsSingleInstance = true;
            MinSize = new Point((int)(InitialSizeX * 1), (int)(InitialSizeY * .8));
            Name = "Board";

            //((BoardCommandProvider)_commandManager.Engine.Providers["board"]))
            _commandManager.SetFlag(new BoardCommandFlag(this, player1));

            AddButton(new CloseWindowButton(deps.Textures));
            AddButton(new ToggleLockWindowButton(deps.Textures));

            BindChildWindow(new PlayerWindow(deps, _board, _board.State.Player1));
            BindChildWindow(new PlayerWindow(deps, _board, _board.State.Player2));
        }

        private float ComputeDesiredOffset()
        {
            if (InnerBounds.Width > 600)
                return 0;

            float boardLeftNoOffset = _board.Camera.ScreenSize.X / 2 - _board.Camera.Position.X * _targetZoom;

            float minBoardLeft = ShortcutView.MaxWidth + ShortcutView.BoundsMargin;

            return Math.Max(0, minBoardLeft - boardLeftNoOffset);
        }

        protected override void UpdateContents(int elapsedMilliseconds)
        {
            _board.Transform = Transform;
            _board.Camera.Dimensions = InnerBounds.Size;

            Vector2 worldMousePos = _input.Mouse.GetTransformedMousePosition(Transform * _board.Camera.Transform);

            if (IsFocus && !_shell.IsTyping)
            {
                if (_input.IsPressed(Keys.LeftShift))
                {
                    if (_input.IsPressed(Keys.D))
                        _targetCameraPos.X += 1;
                    if (_input.IsPressed(Keys.A))
                        _targetCameraPos.X += -1;

                    if (_input.IsPressed(Keys.W))
                        _targetCameraPos.Y += 1;
                    if (_input.IsPressed(Keys.S))
                        _targetCameraPos.Y += -1;
                }

                if (_input.IsClicked(Keys.Space))
                {
                    _shell.Command("tend" + (_input.IsPressed(Keys.LeftShift) ? " --force" : string.Empty));
                }
            }

            _targetZoom = 0.3f * Math.Min((float)_board.Camera.Dimensions.X / BoardWindow.InitialSizeX, (float)_board.Camera.Dimensions.Y / BoardWindow.InitialSizeY);
            //if (_input.IsPressed(MouseButton.Right)) _desiredCameraPos += (_input.PreviousMouse.Position - _input.CurrentMouse.Position).ToVector2(); // do this smarterly.

            float smoothness = 0.002f;
            bool followMouse = _input.IsMouseOn(Board);

            _board.Camera.Zoom += (_targetZoom - _board.Camera.Zoom) * 0.1f + (followMouse ? 1 : 0) * smoothness;
            _board.Camera.Position += (_targetCameraPos - _board.Camera.Position) * 0.1f + (worldMousePos - _board.Camera.Position) * smoothness * 2.5f * (followMouse ? 1 : 0);

            Entity currentEntity = Board.State.CurrentEntity; // done to prevent Move.Apply changing it
            ReadOnlySpan<IMove> availableMoves = currentEntity.GetAvailableMoves(Board.State);
            if (currentEntity.MoveProvider.TryGetMove(Board.State, availableMoves, out IMove? move))
            {
                if (currentEntity.MoveProvider is UserMoveProvider)
                {
                    string? moveCommand = move.GetCommand();
                    _shell.Command(moveCommand);
                }
                else
                {
                    move.ApplyAndOnMove(Board.State, currentEntity);
                }

                if (currentEntity.HasWon(Board.State))
                {
                    _shell.WriteLine("Winner!");
                }
            }
            else if (currentEntity.MoveProvider is UserMoveProvider)
            {
                if (_input.Mouse.IsClicked(MouseButton.Left))
                {
                    if (_input.IsMouseOn<Board>())
                        _shortcuts.TriggerEndTurnWiggle();
                }
                if (_input.Mouse.IsClicked(MouseButton.Right))
                {
                    if (_input.IsMouseOn<Board>())
                        _shortcuts.TriggerEndTurnWiggle();

                    TriggerFocusToPlayerWindow();
                }
            }

            if (_input.IsMouseOn<Board>())
            {
                Vector2 world = _input.Mouse.GetTransformedMousePosition(Transform * _board.Camera.Transform);
                _board.HoveredTile = _board.GetTileAtWorldPosition(world);
            }
            else
            {
                _board.HoveredTile = null;
            }

            _shortcuts.Update(elapsedMilliseconds);
            float desiredOffsetX = ComputeDesiredOffset();
            float lerpFactor = 1 - MathF.Pow(0.05f, elapsedMilliseconds / 1000.0f);
            float currentOffsetX = _board.Camera.ScreenOffset.X;
            float newOffsetX = currentOffsetX + (desiredOffsetX - currentOffsetX) * lerpFactor;
            _board.Camera.ScreenOffset = new Vector2(newOffsetX, 0);

            _board.Update(elapsedMilliseconds);
        }

        public void TriggerFocusToPlayerWindow()
        {
            PlayerWindow currentPlayerWindow = GetPlayerWindow(Board.State.CurrentEntity);
            currentPlayerWindow.CurrentTab = PlayerWindow.WindowTab.Stats;
            currentPlayerWindow.Focus();
            currentPlayerWindow.Wiggle();
        }

        public PlayerWindow GetPlayerWindow(Entity player)
        {
            return ((PlayerWindow)ChildWindows.First(w => w is PlayerWindow playerWindow && playerWindow.Entity == player));
        }

        protected override void DrawContents(DrawingContext drawingContext)
        {
            _board.Draw(drawingContext);

            drawingContext.RegisterDraw(_board, this.InnerBounds, this);

            _shortcuts.Draw(drawingContext);
        }
    }
}
