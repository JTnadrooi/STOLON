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

    public readonly record struct DrawableHitboxInfo(IDrawable Target, Rectangle Hitbox, IDrawable? Parent);

    [Dependency(ServiceLifetime.Singleton)]
    public sealed class InputManager : IInputManager
    {
        public KeyboardInfo Keyboard { get; }
        public MouseInfo Mouse { get; }

        private readonly List<DrawableHitboxInfo> _frameHitboxes;
        private DrawableHitboxInfo[] _hitboxSnapshot;

        private const int MaxDrawables = 128;

        public InputManager(Lazy<DrawingContext> drawingContext)
        {
            Keyboard = new KeyboardInfo();
            Mouse = new MouseInfo(drawingContext);

            _frameHitboxes = new List<DrawableHitboxInfo>(64);
            _hitboxSnapshot = Array.Empty<DrawableHitboxInfo>();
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
            Mouse.UpdateHoverTargets(_hitboxSnapshot);
        }

        public void RegisterDraw<TElement>(TElement element, in Rectangle hitbox, IDrawable? parent) where TElement : class, IDrawable
        {
            _frameHitboxes.Add(new DrawableHitboxInfo(element, hitbox, parent));
        }
    }
}