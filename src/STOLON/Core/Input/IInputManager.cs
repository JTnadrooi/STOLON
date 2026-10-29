
namespace STOLON
{
    public interface IInputManager
    {
        KeyboardInfo Keyboard { get; }
        MouseInfo Mouse { get; }

        bool IsClicked(Keys key);
        bool IsClicked(MouseButton button);
        bool IsPressed(Keys key);
        bool IsPressed(MouseButton button);
        void Update(int elapsedMilliseconds);
        void PostUpdate(int elapsedMilliseconds);
        bool IsMouseOn<TElement>(TElement element) where TElement : class, IDrawable;
        bool IsMouseOn<TElement>() where TElement : class, IDrawable;
        public bool IsMouseOnExact<TElement>() where TElement : class, IDrawable;
        public bool IsMouseOnExact<TElement>(TElement element) where TElement : class, IDrawable;

        [Obsolete] // Use the RegisterDraw() on DrawingContext instead.
        void RegisterDraw<TElement>(TElement element, in Rectangle hitbox, IDrawable? parent = null) where TElement : class, IDrawable;
    }
}