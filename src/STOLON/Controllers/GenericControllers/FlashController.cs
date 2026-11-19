namespace STOLON
{
    /// <summary>
    /// A controller that produces a one-shot dither flash.
    /// <see cref="Trigger"/> sets <see cref="Progress"/> to its maximum (1), after which it decays back to zero.
    /// </summary>
    public class FlashController : IController
    {
        /// <summary>
        /// Speed at which <see cref="Progress"/> decays back to zero.
        /// </summary>
        public float LerpSpeed { get; init; } = 0.1f;

        /// <summary>
        /// Value at or below which the flash is considered invisible and stops decaying.
        /// </summary>
        public float VisibleThreshold { get; init; } = 0.1f;

        /// <summary>
        /// Current flash intensity in the range (0, 1].
        /// </summary>
        public float Progress { get; private set; }

        /// <summary>
        /// Gets whether the flash is currently strong enough to be drawn.
        /// </summary>
        public bool IsVisible => Progress > VisibleThreshold;

        public void Trigger() => Progress = 1f;

        public void Update(int elapsedMilliseconds)
        {
            if (Progress > VisibleThreshold)
                Progress = MathHelper.Lerp(Progress, 0f, LerpSpeed);
        }
    }
}