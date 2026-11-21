using AsitLib.CommandLine;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace STOLON
{
    [Dependency(ServiceLifetime.Singleton)]
    public sealed class Shell : IComponent
    {
        private readonly IRichLogger _logger;
        private readonly IFont2DCollection _fonts;
        private readonly ITexture2DCollection _textures;
        private readonly IInputManager _input;
        private readonly Kernel _kernel;
        private readonly CommandManager _commandManager;
        private readonly FoliageEngine _foliageEngine;

        private readonly WindowDependencies _windowDeps;

        private readonly List<ShellRegion> _regions;
        private readonly Vector2 _origin;

        internal IReadOnlyList<ShellRegion> Regions => _regions;

        private const bool EnableAutofill = false;
        private int _scrollAmount;
        private int _maxScrollAmount;

        private TextShellRegion? _typingRegion;
        private bool _stickToBottom = true;

        public bool HasInputLine
        {
            get => EnsureLastRegionIsTextRegion().HasInputLine;
            set => EnsureLastRegionIsTextRegion().HasInputLine = value;
        }

        /// <summary>
        /// Gets whether the user is currently typing on a <see cref="TextShellRegion"/>.
        /// </summary>
        public bool IsTyping => _typingRegion is not null;

        /// <summary>
        /// Called by a <see cref="TextShellRegion"/> whenever its <see cref="TextShellRegion.Cursor"/> changes.
        /// </summary>
        internal void NotifyCursorChanged(TextShellRegion region, bool hasCursor)
        {
            if (hasCursor)
                _typingRegion = region;
            else if (ReferenceEquals(_typingRegion, region))
                _typingRegion = null;
        }

        public Font2D Font { get; }

        public const int RegionClearance = 5;
        public const int CursorHeight = 8; // size of cursor texture, cursor in texture is one pixel shorter.

        public Shell(IRichLogger logger, ITexture2DCollection textures, IFont2DCollection fonts, IInputManager input, Kernel kernel, CommandManager commandManager, FoliageEngine foliageEngine)
        {
            _logger = logger;
            _fonts = fonts;
            _input = input;
            _textures = textures;
            _kernel = kernel;
            _commandManager = commandManager;
            _foliageEngine = foliageEngine;

            _windowDeps = new WindowDependencies()
            {
                FoliageEngine = foliageEngine,
                Fonts = fonts,
                Input = input,
                Kernel = kernel,
                Textures = textures
            };

            _regions = new List<ShellRegion>();
            _origin = new Vector2(10, 0);

            Font = fonts.Medium;
        }

        private TextShellRegion EnsureLastRegionIsTextRegion()
            => EnsureLastRegionIs<TextShellRegion>(() => new TextShellRegion(this, _commandManager, _logger, Font, _input, _textures));

        private TRegion EnsureLastRegionIs<TRegion>(Func<TRegion> regionFactory) where TRegion : TextShellRegion
        {
            if (_regions.LastOrDefault() is TRegion t) return t;
            else
            {
                TRegion newRegion = regionFactory.Invoke();

                WriteRegion(newRegion);

                return newRegion;
            }
        }

        private bool TryGetCursor([NotNullWhen(true)] out TextPosition? cursor)
        {
            TextPosition? result = null;

            foreach (ShellRegion region in _regions)
            {
                if (region is TextShellRegion textRegion)
                {
                    if (textRegion.Cursor is not null)
                    {
                        Debug.Assert(!result.HasValue, "Cursor cannot be on multiple textregion's at once.");

                        result = textRegion.Cursor;
                    }
                }
            }

            if (result.HasValue)
            {
                cursor = result.Value;
                return true;
            }

            cursor = null;
            return false;
        }

        //internal ShellRegion GetRegionUnderMouse()
        //{

        //}

        internal void UpdateRegionPositions(bool inUpdate)
        {
            float y = STOLON.VHeight - RegionClearance + _scrollAmount;

            foreach (ShellRegion r in _regions)
            {
                y -= r.Height + RegionClearance;
                r.Position = new Vector2(_origin.X, y);
                y += r.VerticalOverlap;
            }
        }

        public void Update(int elapsedMilliseconds)
        {
            foreach (ShellRegion region in _regions)
                region.Update(elapsedMilliseconds);

            bool isResizing = Regions.Any(r =>
                r is WindowShellRegion wsr && !wsr.IsWindowClosed && wsr.Window.IsResizing);

            if (!isResizing)
            {
                _scrollAmount -= _input.Mouse.ScrollDelta / 3;
                int max = GetMaxScrollAmount();
                _scrollAmount = Math.Clamp(_scrollAmount, 0, max);
                _stickToBottom = _scrollAmount == max;
            }

            UpdateRegionPositions(true);

            foreach (ShellRegion region in _regions)
                region.PostUpdate();
        }

        public void Draw(DrawingContext drawingContext)
        {
            drawingContext.RegisterDraw(this, STOLON.Bounds);

            foreach (ShellRegion region in _regions)
            {
                region.Draw(drawingContext);
            }

            foreach (ShellRegion region in _regions)
            {
                region.PostDraw(drawingContext);
            }
        }

        private bool IsLastSectionAcceptingInput()
        {
            if (_regions.Count == 0) return false;
            switch (_regions[^1])
            {
                case TextShellRegion textRegion:
                    return textRegion.HasInputLine;
                default:
                    return false;
            }
        }

        public void Write(string str) => EnsureLastRegionIsTextRegion().Write(str);

        public ShellRegion WriteTexture(Texture2D texture, bool directEmbed = false)
        {
            if (directEmbed)
            {
                return WriteRegion(new TextureShellRegion(this, texture));
            }
            else
            {
                return WriteWindow(new TextureWindow(_windowDeps, texture)
                {
                    IsDrawnByKernel = false,
                });
            }
        }

        public WindowShellRegion WriteEntityDefinition(EntityDefinition entityDefinition)
        {
            return WriteWindow(new TextureWindow(_windowDeps, entityDefinition)
            {
                IsDrawnByKernel = false,
            });
        }

        public WindowShellRegion WriteWindow(Window window)
        {
            return WriteRegion(new WindowShellRegion(this, _kernel, _textures, _fonts, window));
        }

        public TShellRegion WriteRegion<TShellRegion>(TShellRegion region) where TShellRegion : ShellRegion
        {
            bool reAddInputLine = false;
            bool isCursorPostText = false;

            if (IsLastSectionAcceptingInput())
            {
                isCursorPostText = (_regions[^1] as TextShellRegion).Cursor?.IsPostText ?? false;
                (_regions[^1] as TextShellRegion).HasInputLine = false;
                reAddInputLine = true;
            }

            _regions.Add(region);

            if (reAddInputLine)
            {
                HasInputLine = true;

                if (isCursorPostText)
                    (_regions[^1] as TextShellRegion).Cursor = TextPosition.GetPostText((TextShellRegion)_regions[^1]);
            }

            return region;
        }

        public void WriteLine(string str) => EnsureLastRegionIsTextRegion().WriteLine(str);

        public void Input(string str) => EnsureLastRegionIsTextRegion().Input(str);

        /// <summary>
        /// Scrolls the content to the specified position.
        /// </summary>
        /// <param name="scrollAmount">The scroll position, in pixels. The value is automatically clamped between 0 and the maximum scroll range.</param>
        public void ScrollTo(int scrollAmount)
        {
            int max = GetMaxScrollAmount();
            _scrollAmount = Math.Clamp(scrollAmount, 0, max);
            _stickToBottom = _scrollAmount == max;

            UpdateRegionPositions(false);
        }

        public void Command(string command) => TryCommand(command, out _, out _);
        public bool TryCommand(string command, [NotNullWhen(true)] out CommandResult? result, [NotNullWhen(false)] out CommandException? commandException)
        {
            TextShellRegion textRegion = EnsureLastRegionIsTextRegion();
            textRegion.ClearInput();
            textRegion.Input(command);
            command = textRegion.GetInputAsProcessing();
            return _commandManager.TryExecute(command, out result, out commandException);
        }

        public int GetMaxScrollAmount()
        {
            int max = 16;
            foreach (ShellRegion r in _regions)
            {
                max += r.Height + RegionClearance;
                max -= r.VerticalOverlap;
            }
            max -= STOLON.VHeight;
            return Math.Max(max, 0);
        }

        /// <summary>
        /// Re-clamps the current scroll position after content size changes and auto-scrolls to the bottom if the user was already there.
        /// </summary>
        public void RefreshScrollAmount()
        {
            int max = GetMaxScrollAmount();
            _scrollAmount = Math.Clamp(_scrollAmount, 0, max);
            if (_stickToBottom)
                _scrollAmount = max;
        }
    }
}
