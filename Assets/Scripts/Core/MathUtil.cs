namespace RunningWorker.Core
{
    internal static class MathUtil
    {
        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        public static float Lerp(float from, float to, float t) => from + ((to - from) * Clamp01(t));
    }
}
