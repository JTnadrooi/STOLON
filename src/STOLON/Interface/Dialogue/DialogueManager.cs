namespace STOLON
{
    [Dependency(ServiceLifetime.Singleton)]
    public class DialogueManager : IComponent
    {
        private sealed class LineState
        {
            public long LastPlayedMs;
        }

        private readonly Textframe _textframe;
        public Textframe Textframe => _textframe;

        private long _nowMs;
        private long _lastPlayEndMs = long.MinValue / 2;
        private long _lastPlayDurationMs;

        private readonly IRichLogger _logger;

        public const int BaseGapMs = 2000;

        public string? LastPlayedChainId { get; private set; }

        public DialogueManager(IRichLogger logger, ITexture2DCollection textures, IFont2DCollection fonts, IInputManager input)
        {
            _logger = logger;
            _textframe = new Textframe(logger, fonts, input);
        }

        public void Update(int elapsedMilliseconds)
        {
            _nowMs += elapsedMilliseconds;
            _textframe.Update(elapsedMilliseconds);
        }

        public void Draw(DrawingContext drawingContext) => _textframe.Draw(drawingContext);

        public void Queue(DialogueChain chain) => _textframe.Queue(chain);
        public void Queue(DialogueEntry entry) => _textframe.Queue(entry);
        public void Interrupt(DialogueChain chain) => _textframe.Interrupt(chain);
        public void Next() => _textframe.Next();

        public bool CanPlay(DialogueChain chain)
        {
            if (chain.Importance >= 1f)
            {
                return true;
            }
            long gapMs = ComputeRequiredGapMs(chain.Importance, _lastPlayDurationMs);
            return _nowMs - _lastPlayEndMs >= gapMs;
        }

        public void Commit(DialogueChain chain)
        {
            Console.WriteLine($"dialogue committing to chain: {chain}.");

            long durationMs = (long)chain.EstimatedDurationMs;
            _lastPlayEndMs = _nowMs + durationMs;
            _lastPlayDurationMs = durationMs;

            LastPlayedChainId = chain.Id;
        }

        public DialogueChain? PickAndCommit(DialoguePool pool)
        {
            DialogueChain? chain = pool.Pick(this);
            if (chain is null) return null;

            Commit(chain);
            return chain;
        }

        public void Speak(DialoguePool pool)
        {
            DialogueChain? chain = PickAndCommit(pool);
            Console.WriteLine($"dialogue speaking chain: {chain?.ToString() ?? StringHelpers.NULL_STRING}.");

            if (chain is null) return;

            if (chain.Importance >= 1f)
                _textframe.Interrupt(chain);
            else
                _textframe.Queue(chain);
        }

        private static long ComputeRequiredGapMs(float importance, long prevDurationMs)
        {
            if (importance >= 1f) throw new InvalidOperationException();

            float inv = Math.Clamp(1.0f - importance, 0.0f, 1.0f);
            const float DurationScale = 1f;
            return (long)(inv * (BaseGapMs + prevDurationMs * DurationScale));
        }
    }
}