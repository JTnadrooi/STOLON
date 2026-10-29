using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace STOLON
{
    public enum MouseButton
    {
        Left,
        Middle,
        Right,
        XButton1,
        XButton2,
    }

    [Dependency(ServiceLifetime.Singleton)]
    public sealed class InputManager : IInputManager
    {
        private readonly record struct DrawableHitboxInfo(IDrawable Target, in Rectangle Hitbox, IDrawable? Parent);

        public KeyboardInfo Keyboard { get; }
        public MouseInfo Mouse { get; }

        public IDrawable? MouseOn => _hovered;

        private readonly List<DrawableHitboxInfo> _frameHitboxes;
        private DrawableHitboxInfo[] _hitboxSnapshot;
        private IDrawable? _hovered;
        private readonly List<IDrawable> _hoveredAncestors;

        private const int MaxDrawables = 128;

        public InputManager(Lazy<DrawingContext> drawingContext)
        {
            Keyboard = new KeyboardInfo();
            Mouse = new MouseInfo(drawingContext);

            _frameHitboxes = new List<DrawableHitboxInfo>(64);
            _hitboxSnapshot = Array.Empty<DrawableHitboxInfo>();
            _hoveredAncestors = new List<IDrawable>();
        }

        public void Update(int elapsedMilliseconds)
        {
            if (_frameHitboxes.Count > 0)
            {
                if (_hitboxSnapshot.Length < _frameHitboxes.Count)
                {
                    if (_frameHitboxes.Count < MaxDrawables)
                        _hitboxSnapshot = new DrawableHitboxInfo[_frameHitboxes.Count];
                    else throw new InvalidOperationException($"Cannot have more than {MaxDrawables} IDrawable's registered in one frame.");
                }

                for (int i = 0, j = _frameHitboxes.Count - 1; i < _frameHitboxes.Count; i++, j--)
                {
                    _hitboxSnapshot[i] = _frameHitboxes[j];
                }

                _frameHitboxes.Clear();
            }
            else
            {
                _hitboxSnapshot = Array.Empty<DrawableHitboxInfo>();
            }

            Keyboard.Update(elapsedMilliseconds);
            Mouse.Update(elapsedMilliseconds);
        }

        public void PostUpdate(int elapsedMilliseconds)
        {
            Mouse.CollapseCursor();

            _hovered = null;
            _hoveredAncestors.Clear();

            for (int i = 0; i < _hitboxSnapshot.Length; i++)
            {
                ref readonly DrawableHitboxInfo item = ref _hitboxSnapshot[i];

                if (item.Hitbox.Contains(Mouse.Position))
                {
                    _hovered = item.Target;
                    BuildAncestorChain(item);
                    break;
                }
            }
        }

        private void BuildAncestorChain(in DrawableHitboxInfo hitInfo)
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
                parent = ResolveParent(parent);
            }
        }

        private IDrawable? ResolveParent(IDrawable element)
        {
            for (int i = 0; i < _hitboxSnapshot.Length; i++)
            {
                ref readonly DrawableHitboxInfo item = ref _hitboxSnapshot[i];
                if (ReferenceEquals(item.Target, element))
                    return item.Parent;
            }

            return null;
        }

        public bool IsPressed(MouseButton button) => Mouse.IsPressed(button);
        public bool IsPressed(Keys key) => Keyboard.IsPressed(key);

        public bool IsClicked(MouseButton button) => Mouse.IsClicked(button);
        public bool IsClicked(Keys key) => Keyboard.IsClicked(key);

        public void RegisterDraw<TElement>(TElement element, in Rectangle hitbox, IDrawable? parent) where TElement : class, IDrawable
        {
            _frameHitboxes.Add(new DrawableHitboxInfo(element, hitbox, parent));
        }

        public bool IsMouseOn<TElement>() where TElement : class, IDrawable
        {
            if (IsMouseOnExact<TElement>()) return true;

            for (int i = 0; i < _hoveredAncestors.Count; i++)
            {
                if (_hoveredAncestors[i] is TElement) return true;
            }

            return false;
        }

        public bool IsMouseOn<TElement>(TElement element) where TElement : class, IDrawable
        {
            if (IsMouseOnExact(element)) return true;

            for (int i = 0; i < _hoveredAncestors.Count; i++)
            {
                if (ReferenceEquals(_hoveredAncestors[i], element)) return true;
            }

            return false;
        }

        public bool IsMouseOnExact<TElement>() where TElement : class, IDrawable
        {
            return _hovered is TElement;
        }

        public bool IsMouseOnExact<TElement>(TElement element) where TElement : class, IDrawable
        {
            return ReferenceEquals(element, _hovered);
        }
    }
}