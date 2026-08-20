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
            private readonly BoardWindow _window;
            private StatsView _stats;

            public ShortcutView(BoardWindow window)
            {
                _window = window;
                _stats = new StatsView(window._fonts.Medium);
            }

            public void Update(int elapsedMilliseconds)
            {
                Rectangle boardBounds = _window._board.GetScreenBoardBounds();
                _bounds = new Rectangle(Math.Min(boardBounds.X - BoundsMargin - MaxWidth, -2), BoundsMargin, MaxWidth, _window.InnerBounds.Height - BoundsMargin * 2);

                _stats.SetStats(_window._board.GetStats());
                _stats.Position = _bounds.Location.ToVector2() + new Vector2(2, 0);
                _stats.Size = _bounds.Size - new Point(0, 2);
                _stats.Update(elapsedMilliseconds);
            }

            public void Draw(DrawingContext drawingContext)
            {
                drawingContext.DrawFilledRoundedRectangle(_bounds, insideColor: Color.Black);
                _stats.Draw(drawingContext);

                drawingContext.RegisterDraw(this, _bounds);
            }
        }

        private readonly IFont2DCollection _fonts;
        private readonly IInputManager _input;
        private readonly ILogger _logger;
        private readonly Address _address;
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

            // Screen X of the board's left edge (world x=0) with no offset
            float boardLeftNoOffset = _board.Camera.ScreenSize.X / 2 - _board.Camera.Position.X * _board.Camera.Zoom;

            // Minimum board left edge to leave room for the shortcut view
            float minBoardLeft = ShortcutView.MaxWidth + ShortcutView.BoundsMargin;

            return Math.Max(0, minBoardLeft - boardLeftNoOffset);
        }

        protected override void UpdateContents(int elapsedMilliseconds)
        {
            _board.Transform = Transform;
            _board.Camera.Dimensions = InnerBounds.Size;
            _board.Update(elapsedMilliseconds);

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

            _shortcutView.Draw(drawingContext);
        }
    }
}
