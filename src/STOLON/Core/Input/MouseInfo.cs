namespace STOLON
{
    public struct DoubleClickTracker
    {
        public const int DefaultDoubleClickTimeMs = 400;
        public const float DefaultMaxDistanceSquared = 16f; // 4px radius

        private int _lastClickMs;
        private Vector2 _lastClickPos;
        private bool _hasLastClick;

        public readonly bool HasLastClick => _hasLastClick;

        /// <summary>
        /// Registers a click and returns true if it completed a double-click. After a successful double-click the tracker resets.
        /// </summary>
        public bool RegisterClick(Vector2 pos, int currentMs)
        {
            bool isDouble = _hasLastClick
                && (currentMs - _lastClickMs) <= DefaultDoubleClickTimeMs
                && Vector2.DistanceSquared(pos, _lastClickPos) <= DefaultMaxDistanceSquared;

            if (isDouble)
            {
                Reset();
            }
            else
            {
                _hasLastClick = true;
                _lastClickMs = currentMs;
                _lastClickPos = pos;
            }

            return isDouble;
        }

        public void Update(int currentMs)
        {
            if (_hasLastClick && (currentMs - _lastClickMs) > DefaultDoubleClickTimeMs)
                _hasLastClick = false;
        }

        public void Reset() => _hasLastClick = false;
    }

    public sealed class MouseInfo : IUpdatable
    {
        private readonly Lazy<DrawingContext> _drawingContext;

        private MouseState _currentState;
        private MouseState _previousState;
        private Vector2 _previousPos;
        private bool _isOnScreen;
        private MouseCursor? _pendingCursor;

        private IDrawable? _hovered;
        private readonly List<IDrawable> _hoveredAncestors;

        private readonly DoubleClickTracker[] _doubleClickTrackers;
        private readonly bool[] _isDoubleClicked;

        private const int MaxDrawables = 128;

        public MouseCursor Cursor { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Delta { get; private set; }
        public int ScrollValue { get; private set; }

        public IDrawable? Hovered => _hovered;

        /// <summary>
        /// Gets the change in scroll value since the last frame (positive = scrolled up, negative = down).
        /// </summary>
        public int ScrollDelta { get; private set; }

        public MouseInfo(Lazy<DrawingContext> drawingContext)
        {
            _drawingContext = drawingContext;

            _hoveredAncestors = new List<IDrawable>();

            int mouseButtons = Enum.GetValues<MouseButton>().Length;

            _doubleClickTrackers = new DoubleClickTracker[mouseButtons];
            _isDoubleClicked = new bool[mouseButtons];

            Cursor = MouseCursor.Arrow;
        }

        private static bool IsPressedImpl(in MouseState state, in MouseButton button) => button switch
        {
            MouseButton.Left => state.LeftButton,
            MouseButton.Middle => state.MiddleButton,
            MouseButton.Right => state.RightButton,
            MouseButton.XButton1 => state.XButton1,
            MouseButton.XButton2 => state.XButton2,
            _ => throw new InvalidOperationException(),
        } == ButtonState.Pressed;

        private Vector2 TransformMousePos(Vector2 pos)
            => Vector2.Transform(pos - _drawingContext.Value.GameWindowDrawOffsetWithCorrectedY, _drawingContext.Value.InvertYMatrix) / _drawingContext.Value.Scale;

        public void SetCursor(MouseCursor cursor)
        {
            ArgumentNullException.ThrowIfNull(cursor);

            _pendingCursor = cursor;
        }

        public void CollapseCursor()
        {
            if (_pendingCursor is null || _pendingCursor == Cursor) return;

            Mouse.SetCursor(_pendingCursor);

            Cursor = _pendingCursor;
        }

        public void Update(int elapsedMilliseconds)
        {
            _pendingCursor = null;

            SetCursor(MouseCursor.Arrow);

            _previousState = _currentState;
            _currentState = Mouse.GetState();

            _previousPos = Position;
            Position = TransformMousePos(_currentState.Position.ToVector2());
            Delta = (Position - _previousPos);

            ScrollDelta = _currentState.ScrollWheelValue - _previousState.ScrollWheelValue;

            _isOnScreen = !STOLON.Instance.GraphicsDevice.Viewport.Bounds.Contains(_currentState.Position);

            for (int i = 0; i < _doubleClickTrackers.Length; i++)
            {
                ref DoubleClickTracker tracker = ref _doubleClickTrackers[i];
                tracker.Update(STOLON.Instance.ElapsedMs);
                _isDoubleClicked[i] = IsClicked((MouseButton)i) && tracker.RegisterClick(Position, STOLON.Instance.ElapsedMs);
            }
        }

        /// <summary>
        /// Resets double-click state.
        /// </summary>
        public void ResetDoubleClicks()
        {
            for (int i = 0; i < _doubleClickTrackers.Length; i++)
            {
                _doubleClickTrackers[i].Reset();
                _isDoubleClicked[i] = false;
            }
        }

        /// <summary>
        /// Recomputes the hovered drawable and its ancestor chain from the given frame hitbox snapshot.
        /// </summary>
        public void UpdateHoverTargets(DrawableHitboxInfo[] snapshot)
        {
            _hovered = null;
            _hoveredAncestors.Clear();

            for (int i = 0; i < snapshot.Length; i++)
            {
                ref readonly DrawableHitboxInfo item = ref snapshot[i];

                if (item.Hitbox.Contains(Position))
                {
                    _hovered = item.Target;
                    BuildAncestorChain(item, snapshot);
                    break;
                }
            }
        }

        private void BuildAncestorChain(in DrawableHitboxInfo hitInfo, DrawableHitboxInfo[] snapshot)
        {
            IDrawable? parent = hitInfo.Parent;

            while (parent is not null && _hoveredAncestors.Count < MaxDrawables)
            {
                for (int i = 0; i < _hoveredAncestors.Count; i++)
                {
                    if (ReferenceEquals(_hoveredAncestors[i], parent))
                        return;
                }

                _hoveredAncestors.Add(parent);
                parent = ResolveParent(parent, snapshot);
            }
        }

        private static IDrawable? ResolveParent(IDrawable element, DrawableHitboxInfo[] snapshot)
        {
            for (int i = 0; i < snapshot.Length; i++)
            {
                ref readonly DrawableHitboxInfo item = ref snapshot[i];
                if (ReferenceEquals(item.Target, element))
                    return item.Parent;
            }

            return null;
        }

        public bool IsPressed(MouseButton button) => IsPressedImpl(_currentState, button);

        public bool IsClicked(MouseButton button) => IsPressedImpl(_currentState, button) && !IsPressedImpl(_previousState, button);

        /// <summary>
        /// Uses <see cref="DoubleClickTracker.DefaultDoubleClickTimeMs"/> and <see cref="DoubleClickTracker.DefaultMaxDistanceSquared"/>.
        /// </summary>
        public bool IsDoubleClicked(MouseButton button)
        {
            int index = (int)button;
            if ((uint)index >= (uint)_isDoubleClicked.Length)
                throw new InvalidOperationException();

            return _isDoubleClicked[index];
        }

        public bool IsOn<TElement>() where TElement : class, IDrawable
        {
            if (IsOnExact<TElement>()) return true;

            for (int i = 0; i < _hoveredAncestors.Count; i++)
            {
                if (_hoveredAncestors[i] is TElement) return true;
            }

            return false;
        }

        public bool IsOn<TElement>(TElement element) where TElement : class, IDrawable
        {
            if (IsOnExact(element)) return true;

            for (int i = 0; i < _hoveredAncestors.Count; i++)
            {
                if (ReferenceEquals(_hoveredAncestors[i], element)) return true;
            }

            return false;
        }

        public bool IsOnExact<TElement>() where TElement : class, IDrawable
        {
            return _hovered is TElement;
        }

        public bool IsOnExact<TElement>(TElement element) where TElement : class, IDrawable
        {
            return ReferenceEquals(element, _hovered);
        }

        public int GetCoefficient()
        {
            int result = 0;

            if (IsClicked(MouseButton.Left)) result += 1;
            if (IsClicked(MouseButton.Right)) result += -1;

            return result;
        }

        public Vector2 GetTransformedMousePosition(Matrix transform)
        {
            return Vector2.Transform(Position, transform);
        }
    }
}