namespace STOLON
{
    public class StatsView : IComponent
    {
        private Stat[] _entries;
        public Stat[] Entries => _entries;

        private readonly Font2D _font;

        private Vector2 _textPos;
        private string _text;

        public Point Size { get; set; }
        public Vector2 Position { get; set; }

        public int Height => (int)(_entries.Length * _font.Dimensions.Y);

        public StatsView(Font2D font, Stat[]? stats = null)
        {
            _font = font;
            _text = string.Empty;

            _entries = stats ?? Array.Empty<Stat>();
        }

        /// <summary>
        /// Does not make a defensive copy.
        /// </summary>
        public void SetStats(Stat[] stats)
        {
            _entries = stats;
        }

        public void Update(int elapsedMilliseconds)
        {
            _text = Stats.Compile(_entries);
            Vector2 textSize = _font.FastMeasureMultiline(_text);

            _textPos = Position + new Vector2(2, Size.Y - textSize.Y - 3);
        }

        public void Draw(DrawingContext drawingContext)
        {
            if (_entries.Length > 0)
            {
                drawingContext.DrawString(_font, _text, _textPos);
            }
        }
    }
}
