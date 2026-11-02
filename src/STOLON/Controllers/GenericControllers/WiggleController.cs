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

        public void Trigger() => _timeRemaining = DurationMs;

        public void Update(int elapsedMilliseconds)
        {
            if (_timeRemaining > 0f)
                _timeRemaining = MathF.Max(0f, _timeRemaining - elapsedMilliseconds);
        }
    }
}