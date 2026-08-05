namespace STOLON
{
    public class ButterflyButton : IComponent
    {
        private readonly Texture2D _body;
        private readonly Texture2D _overlayLeftHover;
        private readonly Texture2D _overlayRightHover;

        private readonly IInputManager _input;
        private readonly Font2D _font;

        public Vector2 Position { get; set; }
        public Matrix Transform { get; set; }

        public int Width => _body.Width;
        public int Height => _body.Height;

        public bool IsLeftClicked { get; private set; }
        public bool IsRightClicked { get; private set; }

        public string Text { get; set; }

        private bool _isLeftHovered;
        private bool _isRightHovered;

        private Vector2 _textPos;

        private const int WingWidth = 8;
        private const int BodyWidth = 9;

        public ButterflyButton(ITexture2DCollection textures, IFont2DCollection fonts, IInputManager input)
        {
            _input = input;

            _body = textures["UI\\ButterflyButton\\body"];
            _overlayLeftHover = textures["UI\\ButterflyButton\\left-hover"];
            _overlayRightHover = textures["UI\\ButterflyButton\\right-hover"];

            _font = fonts.Medium;

            Text = string.Empty;
        }

        public void Update(int elapsedMilliseconds)
        {
            Rectangle leftHitbox = new Rectangle(Position.ToPoint(), new Point(WingWidth, Height));
            Rectangle rightHitbox = new Rectangle(Position.ToPoint() + new Point(WingWidth + BodyWidth, 0), new Point(WingWidth, Height));

            Vector2 transformedMousePos = _input.Mouse.GetTransformedMousePosition(Transform);

            _isLeftHovered = leftHitbox.Contains(transformedMousePos);
            _isRightHovered = rightHitbox.Contains(transformedMousePos);

            IsLeftClicked = _isLeftHovered && _input.IsClicked(MouseButton.Left);
            IsRightClicked = _isRightHovered && _input.IsClicked(MouseButton.Left);

            _textPos = Centering.Center(_font.FastMeasure(Text).ToPoint(), new Rectangle(new Point((int)(Position.X + WingWidth), (int)Position.Y), new Point(BodyWidth, Height)));
            _textPos += new Vector2(1, -2);
        }

        public void Draw(DrawingContext drawingContext)
        {
            drawingContext.Draw(_body, Position);

            if (_isLeftHovered)
            {
                drawingContext.Draw(_overlayLeftHover, Position);
            }
            else if (_isRightHovered)
            {
                drawingContext.Draw(_overlayRightHover, Position);
            }

            drawingContext.DrawString(_font, Text, _textPos);
        }
    }
}
