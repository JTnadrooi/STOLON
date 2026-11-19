namespace STOLON
{
    public interface IInputManager
    {
        // should be interfaces eventually
        KeyboardInfo Keyboard { get; }
        MouseInfo Mouse { get; }

        void Update(int elapsedMilliseconds);
        void PostUpdate(int elapsedMilliseconds);

        [Obsolete] // Use the RegisterDraw() on DrawingContext instead.
        void RegisterDraw<TElement>(TElement element, in Rectangle hitbox, IDrawable? parent = null) where TElement : class, IDrawable;
    }
}