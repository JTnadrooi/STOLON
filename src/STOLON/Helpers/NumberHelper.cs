namespace STOLON
{
    public static class NumberHelper
    {
        /// <summary>
        /// Exponential ease toward <paramref name="target"/>. Never overshoots. Snaps when within <paramref name="snapThreshold"/>.
        /// </summary>
        public static void Approach(ref float value, float target, int elapsedMilliseconds, float speed = 6f, float snapThreshold = 0.001f)
        {
            float t = 1f - MathF.Exp(-speed * elapsedMilliseconds / 1000f);
            value = MathHelper.Lerp(value, target, t);

            if (MathF.Abs(value - target) < snapThreshold)
                value = target;
        }

        public static void OnPixel(ref Vector2 pos)
        {
            pos.X = (int)pos.X;
            pos.Y = (int)pos.Y;
        }
    }
}
