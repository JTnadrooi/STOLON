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

            private const int EndTurnWidth = 80;
            private const int EndTurnHeight = 16;
            private const int EndTurnMarginBottom = 8;

            private const int WiggleDurationMs = 450;
            private const float WiggleAmplitude = 5f;
            private const float WiggleAngularFrequency = 0.025f;

            private readonly BoardWindow _window;
            private StatsView _stats;
            private bool _endTurnHovered;
            private string _endTurnButtonText;
            private Vector2 _endTurnButtonTextPos;
            private float _wiggleTimeRemaining;

            public ShortcutView(BoardWindow window)
            {
                _window = window;
                _stats = new StatsView(window._fonts.Medium);
                _endTurnButtonText = string.Empty;
            }

            private Rectangle GetEndTurnBounds()
            {
                float offsetX = 0f;
                if (_wiggleTimeRemaining > 0f)
                {
                    // Time since the wiggle started.
                    float elapsed = WiggleDurationMs - _wiggleTimeRemaining;
                    // Linear envelope so it settles back to center exactly when the timer ends.
                    float decay = _wiggleTimeRemaining / WiggleDurationMs;
                    offsetX = MathF.Sin(elapsed * WiggleAngularFrequency) * WiggleAmplitude * decay;
                }

                return new Rectangle(
                    (int)(_bounds.X + (_bounds.Width - EndTurnWidth) / 2 + offsetX),
                    _bounds.Y + EndTurnMarginBottom,   // near the (visual) bottom
                    EndTurnWidth,
                    EndTurnHeight);
            }

            public void Update(int elapsedMilliseconds)
            {
                if (_wiggleTimeRemaining > 0f)
                    _wiggleTimeRemaining = MathF.Max(0f, _wiggleTimeRemaining - elapsedMilliseconds);

                Rectangle boardBounds = _window._board.GetScreenBoardBounds();
                _bounds = new Rectangle(Math.Min(boardBounds.X - BoundsMargin - MaxWidth, -2), BoundsMargin, MaxWidth, _window.InnerBounds.Height - BoundsMargin * 2);

                _stats.SetStats(_window._board.GetStats());
                _stats.Position = _bounds.Location.ToVector2() + new Vector2(2, EndTurnMarginBottom + EndTurnHeight + 2);
                _stats.Size = new Point(_bounds.Width - 2, _bounds.Height - EndTurnMarginBottom - EndTurnHeight - 4);
                _stats.Update(elapsedMilliseconds);

                Rectangle endTurnBounds = GetEndTurnBounds();
                Vector2 windowMouse = _window._input.Mouse.GetTransformedMousePosition(_window.Transform);
                _endTurnHovered = endTurnBounds.Contains(windowMouse.ToPoint());
                _endTurnButtonText = _endTurnHovered ? "> End turn <" : "End turn";

                Vector2 textSize = _window._fonts.Medium.FastMeasure(_endTurnButtonText);
                _endTurnButtonTextPos = Centering.Center(textSize.ToPoint(), endTurnBounds);
                NumberHelper.OnPixel(ref _endTurnButtonTextPos);

                if (_endTurnHovered && _window._input.Mouse.IsClicked(MouseButton.Left))
                {
                    if (_window._board.State.CurrentEntity.TurnBytesUsed > 0)
                        _window._shell.Command("tend");
                }
            }

            public void Draw(DrawingContext drawingContext)
            {
                drawingContext.DrawFilledRoundedRectangle(_bounds, insideColor: Color.Black);
                _stats.Draw(drawingContext);

                Rectangle endTurnBounds = GetEndTurnBounds();
                drawingContext.DrawFilledRoundedRectangle(endTurnBounds, Color.White,
                    insideColor: _endTurnHovered ? Color.White : Color.Black);

                drawingContext.DrawString(_window._fonts.Medium, _endTurnButtonText, _endTurnButtonTextPos,
                    color: _endTurnHovered ? Color.Black : Color.White);

                Rectangle screenDrawBounds = _bounds;
                screenDrawBounds.X += _window.InnerBounds.X;
                screenDrawBounds.Y += _window.InnerBounds.Y;

                drawingContext.RegisterDraw(this, screenDrawBounds, _window);
            }

            public void InvalidMove()
            {
                _wiggleTimeRemaining = WiggleDurationMs;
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

        private ShortcutView _shortcutView;

        private readonly Board _board;
        public Board Board => _board;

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

            _board = new Board(deps.Textures, deps.Fonts, deps.Input, logger, shell, address.GetInitialState(player1, player2));
            _board.Camera.ScreenOffset = new Vector2(ComputeDesiredOffset(), 0); // 50
            _shortcutView = new ShortcutView(this);
            _shell = shell;

            IsSingleInstance = true;
            MinSize = new Point((int)(InitialSizeX * 1), (int)(InitialSizeY * .8));
            Name = "Board";

            //((BoardCommandProvider)_commandManager.Engine.Providers["board"]))
            _commandManager.SetFlag(new BoardCommandFlag(_board, player1));

            AddButton(new CloseWindowButton(deps.Textures));
            AddButton(new ToggleLockWindowButton(deps.Textures));

            BindChildWindow(new PlayerWindow(deps, _board, _board.State.Player1));
            BindChildWindow(new PlayerWindow(deps, _board, _board.State.Player2));
        }

        private float ComputeDesiredOffset()
        {
            if (InnerBounds.Width > 500)
                return 0;

            float boardLeftNoOffset = _board.Camera.ScreenSize.X / 2 - _board.Camera.Position.X * _board.BaseZoom;

            float minBoardLeft = ShortcutView.MaxWidth + ShortcutView.BoundsMargin;

            return Math.Max(0, minBoardLeft - boardLeftNoOffset);
        }

        protected override void UpdateContents(int elapsedMilliseconds)
        {
            _board.Transform = Transform;
            _board.Camera.Dimensions = InnerBounds.Size;

            Vector2 worldMousePos = _input.Mouse.GetTransformedMousePosition(Transform * _board.Camera.Transform);

            int mouseStateCoefficient = _input.Mouse.GetCoefficient();

            if (IsFocus && !_shell.IsTyping)
            {
                if (_input.IsPressed(Keys.LeftShift))
                {
                    if (mouseStateCoefficient == 0) mouseStateCoefficient = 1;

                    if (_input.IsPressed(Keys.D))
                        _board.TargetCameraPos.X += 1;
                    if (_input.IsPressed(Keys.A))
                        _board.TargetCameraPos.X += -1;

                    if (_input.IsPressed(Keys.W))
                        _board.TargetCameraPos.Y += 1;
                    if (_input.IsPressed(Keys.S))
                        _board.TargetCameraPos.Y += -1;

                    if (_input.IsPressed(Keys.Space))
                    {
                        if (_board.State.CurrentEntity.TurnBytesUsed > 0)
                        {
                            _shell.Command("tend");
                        }
                    }
                }
            }
            else mouseStateCoefficient = 0;

            _board.TargetZoom = 0.3f * Math.Min((float)_board.Camera.Dimensions.X / BoardWindow.InitialSizeX, (float)_board.Camera.Dimensions.Y / BoardWindow.InitialSizeY);
            //if (_input.IsPressed(MouseButton.Right)) _desiredCameraPos += (_input.PreviousMouse.Position - _input.CurrentMouse.Position).ToVector2(); // do this smarterly.

            float smoothness = 0.003f;

            _board.Camera.Zoom += (_board.TargetZoom - _board.Camera.Zoom) * 0.1f + mouseStateCoefficient * smoothness;
            _board.Camera.Position += (_board.TargetCameraPos - _board.Camera.Position) * 0.1f + (worldMousePos - _board.Camera.Position) * smoothness * Math.Abs(mouseStateCoefficient);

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
                        _shortcutView.InvalidMove();
                }
                if (_input.Mouse.IsClicked(MouseButton.Right))
                {
                    if (_input.IsMouseOn<Board>())
                        _shortcutView.InvalidMove();

                    PlayerWindow currentPlayerWindow = ((PlayerWindow)ChildWindows.First(w => w is PlayerWindow playerWindow && playerWindow.Entity == currentEntity));
                    currentPlayerWindow.CurrentTab = PlayerWindow.WindowTab.Stats;
                    currentPlayerWindow.Focus();
                }
            }
            _shortcutView.Update(elapsedMilliseconds);

            float desiredOffsetX = ComputeDesiredOffset();

            float lerpFactor = 1 - MathF.Pow(0.05f, elapsedMilliseconds / 1000.0f);
            float currentOffsetX = _board.Camera.ScreenOffset.X;
            float newOffsetX = currentOffsetX + (desiredOffsetX - currentOffsetX) * lerpFactor;
            _board.Camera.ScreenOffset = new Vector2(newOffsetX, 0);
        }

        protected override void DrawContents(DrawingContext drawingContext)
        {
            _board.Draw(drawingContext);

            drawingContext.RegisterDraw(_board, this.InnerBounds, this);

            _shortcutView.Draw(drawingContext);
        }
    }
}
