namespace STOLON
{
    public class Listbox : IComponent
    {
        public const int Padding = 2;

        public IReadOnlyList<string> Lines => _lines;
        public Font2D Font { get; set; }

        public int Width { get; private set; }

        public int Height
        {
            get
            {
                if (_lines.Length == 0) return 0;

                return _lines.Length * (int)Font.Dimensions.Y + (_lines.Length - 1) * 2 * Padding + 2 * Padding + 1;
            }
        }

        public Vector2 Position { get; set; }

        private string[] _lines = Array.Empty<string>();
        private bool _needRecomputeLayout = true;

        public Listbox(Font2D font)
        {
            Font = font;
        }

        public void SetLines(IEnumerable<string> lines)
        {
            string[] newLines = lines.ToArray();
            if (newLines.Length == _lines.Length && newLines.SequenceEqual(_lines)) return;
            _lines = newLines;
            _needRecomputeLayout = true;
        }

        public void Update(int elapsedMilliseconds)
        {
            if (_needRecomputeLayout)
            {
                _needRecomputeLayout = false;

                if (_lines.Length == 0)
                {
                    Width = 0;
                    return;
                }

                Width = Math.Max(48, _lines.Max(l => l.Length) * (int)Font.Dimensions.X + 2 * Padding);
            }
        }

        public void Draw(DrawingContext drawingContext)
        {
            if (_needRecomputeLayout) throw new InvalidOperationException("Cannot draw before Update.");
            if (_lines.Length == 0) return;

            int lineHeight = (int)Font.Dimensions.Y;

            drawingContext.DrawFilledRoundedRectangle(new Rectangle((int)Position.X, (int)Position.Y, Width, Height), insideColor: Color.Black);

            int currentY = (int)Position.Y + 1;

            for (int i = 0; i < _lines.Length; i++)
            {
                currentY += Padding;
                drawingContext.DrawString(Font, _lines[i], new Vector2((int)Position.X + Padding + 1, currentY - 2));
                currentY += lineHeight;
                currentY += Padding;
                drawingContext.DrawHorizontalLine(new Vector2((int)Position.X, currentY), Width - 1);
            }
        }
    }
}