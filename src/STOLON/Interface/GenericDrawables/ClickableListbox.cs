namespace STOLON
{
    public class ClickableListbox : Listbox
    {
        public Action<string>? OnClick { get; set; }

        private readonly IInputManager _input;

        public ClickableListbox(IInputManager input, Font2D font) : base(font)
        {
            _input = input;
        }

        public override void Update(int elapsedMilliseconds)
        {
            base.Update(elapsedMilliseconds);

            //HighlightedLineIndex = _input.Mouse.IsOn(this) ? GetLineIndexAt(_input.Mouse.Position) : -1;

            //if (HighlightedLineIndex >= 0 && _input.Mouse.IsClicked(MouseButton.Left))
            //    OnClick?.Invoke(_lines[HighlightedLineIndex]);
        }

        public override void Draw(DrawingContext drawingContext)
        {
            base.Draw(drawingContext);

            if (_lines.Length > 0)
                drawingContext.RegisterDraw(this, new Rectangle((int)Position.X, (int)Position.Y, Width, Height));
        }
    }
}