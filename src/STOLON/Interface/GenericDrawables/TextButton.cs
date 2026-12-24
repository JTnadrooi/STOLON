using System;

namespace STOLON
{
    public class TextButton : IComponent
    {
        private readonly IInputManager _input;
        private readonly Font2D _font;
        private readonly WiggleController _wiggleController;

        public Rectangle Bounds { get; set; }
        public Matrix Transform { get; set; }

        public string Text { get; set; }
        public string HoverText { get; set; }

        public bool IsHovered { get; private set; }
        public bool IsClicked { get; private set; }

        public bool IsLocked { get; set; }

        public Action? OnClick { get; set; }

        public Vector2 Position
        {
            get => Bounds.Location.ToVector2();
            set => Bounds = new Rectangle(value.ToPoint(), Bounds.Size);
        }

        public int Width => Bounds.Width;
        public int Height => Bounds.Height;

        private Vector2 _textPos;

        public TextButton(IInputManager input, Font2D font)
        {
            _input = input;
            _font = font;
            Text = string.Empty;
            HoverText = string.Empty;
            _wiggleController = new WiggleController();
        }

        public void TriggerWiggle()
        {
            _wiggleController.Trigger();
        }

        public void Update(int elapsedMilliseconds)
        {
            _wiggleController.Update(elapsedMilliseconds);

            Rectangle wiggledBounds = Bounds;
            wiggledBounds.X += (int)_wiggleController.Offset;

            Vector2 transformedMousePos = _input.Mouse.GetTransformedMousePosition(Transform);
            IsHovered = !IsLocked && wiggledBounds.Contains(transformedMousePos.ToPoint());

            string displayText = IsHovered && !string.IsNullOrEmpty(HoverText) ? HoverText : Text;
            Vector2 textSize = _font.FastMeasure(displayText);
            _textPos = Centering.Center(textSize.ToPoint(), wiggledBounds);
            NumberHelper.OnPixel(ref _textPos);

            IsClicked = IsHovered && _input.Mouse.IsClicked(MouseButton.Left);
            if (IsClicked)
            {
                OnClick?.Invoke();
            }
        }

        public void Draw(DrawingContext drawingContext)
        {
            Rectangle wiggledBounds = Bounds;
            wiggledBounds.X += (int)_wiggleController.Offset;

            drawingContext.DrawFilledRoundedRectangle(wiggledBounds, Color.White,
                insideColor: IsHovered ? Color.White : Color.Black);

            string displayText = IsHovered && !string.IsNullOrEmpty(HoverText) ? HoverText : Text;
            drawingContext.DrawString(_font, displayText, _textPos,
                color: IsHovered ? Color.Black : Color.White);
        }
    }
}