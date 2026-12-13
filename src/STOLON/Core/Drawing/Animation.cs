using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOLON
{
    public class AnimationController : IController
    {
        private float _frameProgress;

        public float Speed { get; set; } // 1f == 15fps
        public int FrameCount { get; }
        public int CurrentFrameIndex { get; private set; }

        public const float BaseFPS = 15;

        public AnimationController(int frameCount, float speed = 1f)
        {
            Speed = speed;
            FrameCount = frameCount;
        }

        public void Update(int elapsedMilliseconds)
        {
            if (Speed <= 0f || elapsedMilliseconds <= 0)
                return;

            _frameProgress += elapsedMilliseconds * (BaseFPS * Speed) / 1000f;

            if (_frameProgress < 1.0)
                return;

            int advances = (int)_frameProgress;
            _frameProgress -= advances;

            CurrentFrameIndex = ((CurrentFrameIndex + advances) % FrameCount + FrameCount) % FrameCount;
        }
    }
}