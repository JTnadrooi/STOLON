namespace STOLON
{
    public class SmoothBar : IComponent
    {
        private float _currentFillModifier;

        public float TargetFillModifier { get; set; } // [0-1]
        public float CurrentFillModifier => _currentFillModifier;

        public Vector2 Position { get; set; }
        public int Height { get; set; } = 128;
        public int Width { get; set; } = 16;

        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Width, Height);

        public SmoothBar(float initialValue)
        {
            TargetFillModifier = initialValue;
            _currentFillModifier = initialValue;
        }

        public void Update(int elapsedMilliseconds)
        {
            NumberHelper.Approach(ref _currentFillModifier, TargetFillModifier, elapsedMilliseconds);
        }

        public void SetFillModifierInstant(float value)
        {
            TargetFillModifier = value;
            _currentFillModifier = value;
        }

        public void Draw(DrawingContext drawingContext)
        {
            drawingContext.DrawRoundedRectangle(new Rectangle((int)Position.X, (int)Position.Y, Width, Height));
            drawingContext.DrawArea(new Rectangle((int)Position.X, (int)Position.Y + 1, Width, (int)(Height * _currentFillModifier - 2)));
        }
    }
}