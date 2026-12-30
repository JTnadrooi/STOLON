namespace STOLON
{
    public class WinAnimationController : IController
    {
        public float FlashLerpSpeed { get; init; } = 0.1f;
        public float FlashVisibleThreshold { get; init; } = 0.1f;

        private const int FlashCount = 3;

        private readonly int _width;
        private readonly int _height;
        private readonly FlashController[,] _flashes;
        private readonly int[,] _flashCounts;

        private bool _running;

        public bool IsRunning => _running;

        public FlashController this[int x, int y] => _flashes[x, y];

        public WinAnimationController(BoardState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            _width = state.Dimensions.X;
            _height = state.Dimensions.Y;

            _flashes = new FlashController[_width, _height];
            _flashCounts = new int[_width, _height];

            for (int x = 0; x < _width; x++)
                for (int y = 0; y < _height; y++)
                    _flashes[x, y] = CreateFlash();
        }

        public void Start(Point[] tilesToFlash)
        {
            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    _flashes[x, y] = CreateFlash();
                    _flashCounts[x, y] = 0;
                }
            }

            foreach (Point p in tilesToFlash)
            {
                if (p.X < 0 || p.X >= _width || p.Y < 0 || p.Y >= _height)
                    throw new ArgumentOutOfRangeException(
                        nameof(tilesToFlash),
                        $"Tile ({p.X},{p.Y}) is outside the board dimensions ({_width}x{_height}).");

                _flashes[p.X, p.Y].Trigger();
                _flashCounts[p.X, p.Y] = 1;
            }

            _running = tilesToFlash.Length > 0;
        }

        public void Update(int elapsedMilliseconds)
        {
            if (!_running)
                return;

            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    FlashController flash = _flashes[x, y];

                    if (_flashCounts[x, y] == 0)
                        continue;

                    flash.Update(elapsedMilliseconds);

                    if (!flash.IsVisible && _flashCounts[x, y] < FlashCount)
                    {
                        flash.Trigger();
                        _flashCounts[x, y]++;
                    }
                }
            }

            if (!AnyFlashVisible() && AllFlashesFinished())
                _running = false;
        }

        private FlashController CreateFlash() => new FlashController
        {
            LerpSpeed = FlashLerpSpeed,
            VisibleThreshold = FlashVisibleThreshold,
        };

        private bool AnyFlashVisible()
        {
            for (int x = 0; x < _width; x++)
                for (int y = 0; y < _height; y++)
                    if (_flashes[x, y].IsVisible)
                        return true;

            return false;
        }

        private bool AllFlashesFinished()
        {
            for (int x = 0; x < _width; x++)
                for (int y = 0; y < _height; y++)
                    if (_flashCounts[x, y] > 0 &&
                        _flashCounts[x, y] < FlashCount)
                        return false;

            return true;
        }
    }
}