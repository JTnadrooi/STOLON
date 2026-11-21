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

    public static class FlashControllerDrawingExtensions
    {
        public static void DrawFlash(this DrawingContext drawingContext, FlashController flash, Rectangle bounds, Color? color = null, Vector2? scale = null)
        {
            if (flash.IsVisible)
            {
                drawingContext.DrawDither(bounds, flash.Progress, color ?? Color.White, scale);
            }
        }

        public static void DrawFlash(this DrawingContext drawingContext, FlashController flash, Rectangle bounds, int frame, Color? color = null, Vector2? scale = null)
        {
            if (flash.IsVisible)
            {
                drawingContext.DrawDither(bounds, frame, color ?? Color.White, scale);
            }
        }

        public static void DrawFlash(this DrawingContext drawingContext, FlashController flash, Vector2 position, Point dimensions, Color? color = null, Vector2? scale = null)
        {
            if (flash.IsVisible)
            {
                drawingContext.DrawDither(position, dimensions, flash.Progress, color ?? Color.White, scale);
            }
        }

        public static void DrawFlash(this DrawingContext drawingContext, FlashController flash, Vector2 position, Point dimensions, int frame, Color? color = null, Vector2? scale = null)
        {
            if (flash.IsVisible)
            {
                drawingContext.DrawDither(position, dimensions, frame, color ?? Color.White, scale);
            }
        }
    }
}