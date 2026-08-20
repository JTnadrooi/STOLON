namespace STOLON
{
    public class StatsView : IComponent
    {
        private Stat[] _stats;
        public Stat[] Entries => _stats;

        private readonly Font2D _font;

        private Vector2 _textPos;
        private string _text;

        public Point Size { get; set; }
        public Vector2 Position { get; set; }

        public StatsView(Font2D font, Stat[]? stats = null)
        {
            _font = font;
            _text = string.Empty;

            _stats = stats ?? Array.Empty<Stat>();
        }

        public void SetStats(ReadOnlySpan<Stat> stats)
        {
            _stats = stats.ToArray();
        }

        public void Update(int elapsedMilliseconds)
        {
            _text = Stats.Compile(_stats);
            Vector2 textSize = _font.FastMeasureMultiline(_text);

            _textPos = Position + new Vector2(2, Size.Y - textSize.Y - 3);
        }

        public void Draw(DrawingContext drawingContext)
        {
            if (_stats.Length > 0)
            {
                drawingContext.DrawString(_font, _text, _textPos);
            }
        }
    }
}
