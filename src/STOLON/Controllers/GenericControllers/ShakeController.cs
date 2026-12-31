using System;

namespace STOLON
{
    public class ShakeController : IController
    {
        /// <summary>
        /// Total duration of the shake in milliseconds.
        /// </summary>
        public float DurationMs { get; init; } = 500f;

        /// <summary>
        /// Maximum offset (in pixels) at the start of the shake.
        /// </summary>
        public float Amplitude { get; init; } = 5f;

        private readonly Random _random = new Random();
        private float _timeRemaining;
        private Vector2 _offset;

        public bool IsActive => _timeRemaining > 0f;

        /// <summary>
        /// Current shake offset to apply to drawn elements.
        /// </summary>
        public Vector2 Offset => _offset;

        public void Trigger() => _timeRemaining = DurationMs;

        public void Update(int elapsedMilliseconds)
        {
            if (_timeRemaining > 0f)
            {
                _timeRemaining = MathF.Max(0f, _timeRemaining - elapsedMilliseconds);

                if (_timeRemaining > 0f)
                {
                    float decay = _timeRemaining / DurationMs;
                    _offset = new Vector2(((_random.NextSingle() * 2f - 1f) * Amplitude * decay), ((_random.NextSingle() * 2f - 1f) * Amplitude * decay));
                    NumberHelper.OnPixel(ref _offset);
                }
                else
                {
                    _offset = Vector2.Zero;
                }
            }
            else
            {
                _offset = Vector2.Zero;
            }
        }
    }
}