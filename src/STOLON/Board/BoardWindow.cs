using AsitLib.CommandLine;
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

            private const int ButtonHeight = 16;
            private const int ElementMargin = 8;

            private const int VersusButtonSize = 16;
            private const string VersusText = "VS";

            private readonly BoardWindow _window;
            private StatsView _stats;
            private readonly TextButton _endTurnButton;
            private readonly TextButton _checkWinButton;
            private readonly TextButton _versusLeftButton;
            private readonly TextButton _versusRightButton;
            private TextButton? _currentPlayerButton;

            private Vector2 _versusTextPos;
            private SmoothBar _player1Bar;
            private SmoothBar _player2Bar;

            public ShortcutView(BoardWindow window)
            {
                _window = window;
                _stats = new StatsView(window._fonts.Medium);

                _checkWinButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = "Check win",
                    HoverText = "> Check win <",
                    OnClick = () =>
                    {
                        if (!window._shell.TryCommand("chwin", out _, out _))
                        {
                            _checkWinButton.TriggerWiggle();
                        }
                    }
                };

                _endTurnButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = "End turn",
                    HoverText = "> End turn <",
                    OnClick = () =>
                    {
                        if (!window._shell.TryCommand("tend" + (window._input.Keyboard.IsPressed(Keys.LeftShift) ? " --force" : string.Empty), out _, out _))
                        {
                            TriggerEndTurnWiggle();
                        }
                    }
                };

                _versusLeftButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = _window._board.State.Player1.Definition.SymbolNotation,
                    OnClick = () =>
                    {
                        PlayerWindow playerWindow = _window.GetPlayerWindow(_window._board.State.Player1);
                        playerWindow.Focus();
                        playerWindow.TriggerFlash();
                    }
                };
                _versusRightButton = new TextButton(window._input, window._fonts.Medium)
                {
                    Text = _window._board.State.Player2.Definition.SymbolNotation,
                    OnClick = () =>
                    {
                        PlayerWindow playerWindow = _window.GetPlayerWindow(_window._board.State.Player2);
                        playerWindow.Focus();
                        playerWindow.TriggerFlash();
                    }
                };

                _player1Bar = new SmoothBar((float)_window._board.State.Player1.TurnBytesRemaining / (float)_window._board.State.Player1.TurnBytesMax);
                _player2Bar = new SmoothBar((float)_window._board.State.Player2.TurnBytesRemaining / (float)_window._board.State.Player2.TurnBytesMax);
            }

            public void TriggerEndTurnWiggle()
            {
                _endTurnButton.TriggerWiggle();
            }

            public void Update(int elapsedMilliseconds)
            {
                Rectangle boardBounds = _window._board.GetScreenBoardBounds();
                _bounds = new Rectangle(Math.Min(boardBounds.X - BoundsMargin - MaxWidth, -2), BoundsMargin, MaxWidth, _window.InnerBounds.Height - BoundsMargin * 2);

                // LAYOUT (from below): end turn button -> check win button -> vs row -> bars -> stats
                int endTurnY = _bounds.Y + ElementMargin;
                int checkWinY = endTurnY + ButtonHeight + ElementMargin;
                int versusY = checkWinY + ButtonHeight + ElementMargin;
                int barsY = versusY + VersusButtonSize + ElementMargin;
                int statsY = _bounds.Y + _bounds.Height - ElementMargin - _stats.Height;

                int barsHeight = _bounds.Height - (barsY - _bounds.Y) - _stats.Height - ElementMargin * 2;
                int bigButtonWidth = MaxWidth - ElementMargin * 2;

                // end turn
                _endTurnButton.Bounds = new Rectangle(
                    (int)(_bounds.X + (_bounds.Width - bigButtonWidth) / 2),
                    endTurnY,
                    bigButtonWidth,
                    ButtonHeight);
                _endTurnButton.Transform = _window.Transform;
                _endTurnButton.Update(elapsedMilliseconds);

                // vs
                _versusLeftButton.Bounds = new Rectangle(_bounds.X + ElementMargin, versusY, VersusButtonSize, VersusButtonSize);
                _versusLeftButton.Transform = _window.Transform;
                _versusLeftButton.Update(elapsedMilliseconds);

                _versusRightButton.Bounds = new Rectangle(
                    _bounds.X + _bounds.Width - VersusButtonSize - ElementMargin,
                    versusY,
                    VersusButtonSize,
                    VersusButtonSize);
                _versusRightButton.Transform = _window.Transform;
                _versusRightButton.Update(elapsedMilliseconds);

                Vector2 versusTextSize = _window._fonts.Medium.FastMeasure(VersusText);
                _versusTextPos = Centering.Center(versusTextSize.ToPoint(), new Rectangle(_bounds.X, versusY, _bounds.Width, VersusButtonSize));
                NumberHelper.OnPixel(ref _versusTextPos);

                // check win
                _checkWinButton.Bounds = new Rectangle(
                    (int)(_bounds.X + (_bounds.Width - bigButtonWidth) / 2),
                    checkWinY,
                    bigButtonWidth,
                    ButtonHeight);
                _checkWinButton.Transform = _window.Transform;
                _checkWinButton.Update(elapsedMilliseconds);

                // stats
                _stats.SetStats(_window._board.GetStats());
                _stats.Position = new Vector2(_bounds.X + ElementMargin - 2, statsY);
                _stats.Size = new Point(_bounds.Width - 2, _bounds.Height - (statsY - _bounds.Y) - 2);
                _stats.Update(elapsedMilliseconds);

                // bars
                _player1Bar.Position = new Vector2(_bounds.X + ElementMargin, barsY);
                _player2Bar.Position = new Vector2(_bounds.X + _bounds.Width - ElementMargin - _player2Bar.Width, barsY);

                _player1Bar.TargetFillModifier = (float)_window._board.State.Player1.TurnBytesRemaining / (float)_window._board.State.Player1.TurnBytesMax;
                _player2Bar.TargetFillModifier = (float)_window._board.State.Player2.TurnBytesRemaining / (float)_window._board.State.Player2.TurnBytesMax;

                _player1Bar.Height = barsHeight;
                _player2Bar.Height = barsHeight;

                _player1Bar.Update(elapsedMilliseconds);
                _player2Bar.Update(elapsedMilliseconds);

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

                _player1Bar.Draw(drawingContext);
                _player2Bar.Draw(drawingContext);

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
            _board.Camera.ScreenOffset = new Vector2(ComputeTargetCameraOffset(), 0); // 50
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

        private float ComputeTargetCameraOffset()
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
                if (_input.Keyboard.IsPressed(Keys.LeftShift))
                {
                    if (_input.Keyboard.IsPressed(Keys.D))
                        _targetCameraPos.X += 1;
                    if (_input.Keyboard.IsPressed(Keys.A))
                        _targetCameraPos.X += -1;

                    if (_input.Keyboard.IsPressed(Keys.W))
                        _targetCameraPos.Y += 1;
                    if (_input.Keyboard.IsPressed(Keys.S))
                        _targetCameraPos.Y += -1;
                }

                if (_input.Keyboard.IsClicked(Keys.Space))
                {
                    _shell.Command("tend" + (_input.Keyboard.IsPressed(Keys.LeftShift) ? " --force" : string.Empty));
                }
            }

            _targetZoom = 0.3f * Math.Min((float)_board.Camera.Dimensions.X / BoardWindow.InitialSizeX, (float)_board.Camera.Dimensions.Y / BoardWindow.InitialSizeY);

            float smoothness = 0.002f;
            bool followMouse = _input.Mouse.IsOn(Board);

            _board.Camera.Zoom += (_targetZoom - _board.Camera.Zoom) * 0.1f + (followMouse ? 1 : 0) * smoothness;
            _board.Camera.Position += (_targetCameraPos - _board.Camera.Position) * 0.1f + (worldMousePos - _board.Camera.Position) * smoothness * 2.5f * (followMouse ? 1 : 0);

            Entity currentEntity = Board.State.CurrentEntity;
            if (currentEntity.MoveProvider is UserMoveProvider userProvider)
            {
                if (userProvider.TryGetMoveCommand(Board.State, out string? command))
                {
                    _shell.Command(command);
                }
            }
            else
            {
                ReadOnlySpan<IMove> availableMoves = currentEntity.GetAvailableMoves(Board.State);
                if (currentEntity.MoveProvider.TryGetMove(Board.State, availableMoves, out IMove? move))
                {
                    move.ApplyAndOnMove(Board.State, currentEntity);
                }
            }

            if (_input.Mouse.IsOn<Board>())
            {
                Vector2 world = _input.Mouse.GetTransformedMousePosition(Transform * _board.Camera.Transform);
                _board.HoveredTile = _board.GetTileAtWorldPosition(world);
            }
            else
            {
                _board.HoveredTile = null;
            }

            _shortcuts.Update(elapsedMilliseconds);
            float targetOffsetX = ComputeTargetCameraOffset();
            float lerpFactor = 1 - MathF.Pow(0.05f, elapsedMilliseconds / 1000.0f);
            float currentOffsetX = _board.Camera.ScreenOffset.X;
            float newOffsetX = currentOffsetX + (targetOffsetX - currentOffsetX) * lerpFactor;
            _board.Camera.ScreenOffset = new Vector2(newOffsetX, 0);

            _board.Update(elapsedMilliseconds);
        }

        public void TriggerFocusToPlayerWindow()
        {
            PlayerWindow currentPlayerWindow = GetPlayerWindow(Board.State.CurrentEntity);
            currentPlayerWindow.CurrentTab = PlayerWindow.WindowTab.Stats;
            currentPlayerWindow.Focus();
            currentPlayerWindow.TriggerWiggle();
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
