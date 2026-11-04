using STOLON;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class WiggleController : IController
    {
        public float DurationMs { get; init; } = 450f;
        public float Amplitude { get; init; } = 5f;
        public float AngularFrequency { get; init; } = 0.025f;

        private float _timeRemaining;
        private float _lastOffset;
        private int _lastPixelOffset;

        public bool IsActive => _timeRemaining > 0f;

        public float Offset
        {
            get
            {
                if (_timeRemaining <= 0f) return 0f;
                float elapsed = DurationMs - _timeRemaining;
                float decay = _timeRemaining / DurationMs;
                return MathF.Sin(elapsed * AngularFrequency) * Amplitude * decay;
            }
        }

        /// <summary>
        /// Change in <see cref="Offset"/> since the previous <see cref="Update"/> call.
        /// </summary>
        public float Delta { get; private set; }

        /// <summary>
        /// Change in <see cref="Offset"/> since the previous <see cref="Update"/> call.
        /// Used for to guarantee same end- as start- spot for onpixel graphics.
        /// </summary>
        public int OnPixelDelta { get; private set; }

        public void Trigger() => _timeRemaining = DurationMs;

        public void Update(int elapsedMilliseconds)
        {
            if (_timeRemaining > 0f)
                _timeRemaining = MathF.Max(0f, _timeRemaining - elapsedMilliseconds);

            float current = Offset;

            Delta = current - _lastOffset;
            _lastOffset = current;

            int currentPixel = (int)MathF.Round(current);
            OnPixelDelta = currentPixel - _lastPixelOffset;
            _lastPixelOffset = currentPixel;
        }
    }
}