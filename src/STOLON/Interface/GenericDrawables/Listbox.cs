namespace STOLON
{
    public class Listbox : IComponent
    {
        public const int Padding = 2;

        public IReadOnlyList<string> Lines => _lines;
        public Font2D Font { get; set; }

        public int Width { get; private set; }

        private int _highlightedLineIndex = -1;
        public int HighlightedLineIndex
        {
            get => _highlightedLineIndex;
            set
            {
                if (value < -1 || value >= _lines.Length)
                    throw new ArgumentOutOfRangeException(nameof(value), value, $"Highlighted line index must be -1 (no selection) or in [0, {_lines.Length - 1}].");
                _highlightedLineIndex = value;
            }
        }

        public int Height
        {
            get
            {
                if (_lines.Length == 0) return 0;
                return _lines.Length * (int)Font.Dimensions.Y + (_lines.Length - 1) * 2 * Padding + 2 * Padding + 1;
            }
        }

        public Vector2 Position { get; set; }

        protected string[] _lines = Array.Empty<string>();
        protected bool _needRecomputeLayout = true;

        public Listbox(Font2D font)
        {
            HighlightedLineIndex = -1;
            Font = font;
        }

        public void SetLines(IEnumerable<string> lines)
        {
            string[] newLines = lines.ToArray();
            if (newLines.Length == _lines.Length && newLines.SequenceEqual(_lines)) return;
            _lines = newLines;
            _needRecomputeLayout = true;
        }

        public void ClearLines()
        {
            _lines = Array.Empty<string>();
            _needRecomputeLayout = true;
        }

        public virtual void Update(int elapsedMilliseconds)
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

            if (_lines.Length == 0)
                HighlightedLineIndex = -1;
            else if (HighlightedLineIndex >= _lines.Length)
                HighlightedLineIndex = _lines.Length - 1;
        }

        public virtual void Draw(DrawingContext drawingContext)
        {
            if (_lines.Length == 0) return;

            int lineHeight = (int)Font.Dimensions.Y;
            int stride = lineHeight + 2 * Padding;

            drawingContext.DrawFilledRoundedRectangle(new Rectangle((int)Position.X, (int)Position.Y, Width, Height), insideColor: Color.Black);

            int currentY = (int)Position.Y + 1;

            // draw from last to first so that index 0 ends up at the highest Y
            for (int i = _lines.Length - 1; i >= 0; i--)
            {
                int rowTop = currentY;
                currentY += Padding;

                Vector2 textPosition = new Vector2((int)Position.X + Padding + 1, currentY - 2);

                if (i == HighlightedLineIndex)
                {
                    drawingContext.DrawArea(
                        new Rectangle((int)Position.X + 1, rowTop, Width - 2, stride),
                        color: Color.White);
                    drawingContext.DrawString(Font, _lines[i], textPosition, color: Color.Black);
                }
                else
                {
                    drawingContext.DrawString(Font, _lines[i], textPosition);
                }


                currentY += lineHeight;
                currentY += Padding;
                drawingContext.DrawHorizontalLine(new Vector2((int)Position.X, currentY), Width - 1);
            }
        }

        /// <summary>
        /// Returns the line index under <paramref name="position"/>, or -1 if none.
        /// </summary>
        public int GetLineIndexAt(Vector2 position)
        {
            if (_lines.Length == 0) return -1;
            int stride = (int)Font.Dimensions.Y + 2 * Padding;
            int y = (int)position.Y - (int)Position.Y - 1 - Padding;
            if (y < 0) return -1;
            int rowFromBottom = y / stride;
            if (rowFromBottom >= _lines.Length) return -1;
            return _lines.Length - 1 - rowFromBottom;
        }
    }
}