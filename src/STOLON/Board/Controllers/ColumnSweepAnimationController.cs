namespace STOLON
{
    public sealed class ColumnSweepAnimationController : IController
    {
        public float ColumnDelay { get; init; } = 80f;

        public float FlashLerpSpeed { get; init; } = 0.1f;

        public float FlashVisibleThreshold { get; init; } = 0.1f;

        private readonly int _columnCount;
        private readonly FlashController[] _flashes;
        private float _elapsed;
        private int _nextColumnToTrigger;
        private bool _running;

        public bool IsRunning => _running;

        public FlashController this[int column] => _flashes[column];

        public ColumnSweepAnimationController(int columnCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columnCount);
            _columnCount = columnCount;
            _flashes = new FlashController[columnCount];
            for (int i = 0; i < columnCount; i++)
                _flashes[i] = CreateFlash();
        }

        public void Start()
        {
            _elapsed = 0f;
            _nextColumnToTrigger = 0;
            for (int i = 0; i < _columnCount; i++)
                _flashes[i] = CreateFlash();
            _running = true;
        }

        public void Update(int elapsedMilliseconds)
        {
            if (!_running)
                return;

            _elapsed += elapsedMilliseconds;

            while (_nextColumnToTrigger < _columnCount &&
                   _elapsed >= _nextColumnToTrigger * ColumnDelay)
            {
                _flashes[_nextColumnToTrigger].Trigger();
                _nextColumnToTrigger++;
            }

            for (int i = 0; i < _columnCount; i++)
                _flashes[i].Update(elapsedMilliseconds);

            if (_nextColumnToTrigger >= _columnCount && !AnyFlashVisible())
                _running = false;
        }

        private FlashController CreateFlash() => new FlashController
        {
            LerpSpeed = FlashLerpSpeed,
            VisibleThreshold = FlashVisibleThreshold,
        };

        private bool AnyFlashVisible()
        {
            for (int i = 0; i < _columnCount; i++)
                if (_flashes[i].IsVisible)
                    return true;
            return false;
        }
    }
}