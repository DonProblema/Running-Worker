using System;

namespace RunningWorker.Core
{
    /// <summary>Closed range of floats with interpolation helpers.</summary>
    public readonly struct FloatRange : IEquatable<FloatRange>
    {
        public FloatRange(float min, float max)
        {
            if (float.IsNaN(min) || float.IsNaN(max) || max < min)
            {
                throw new ArgumentException($"Invalid range [{min}, {max}].");
            }

            Min = min;
            Max = max;
        }

        public float Min { get; }

        public float Max { get; }

        /// <summary>Linearly interpolates between two ranges, bound by bound.</summary>
        public static FloatRange Lerp(FloatRange from, FloatRange to, float t)
            => new FloatRange(MathUtil.Lerp(from.Min, to.Min, t), MathUtil.Lerp(from.Max, to.Max, t));

        /// <summary>Maps a value in [0, 1) into the range.</summary>
        public float At(float t) => MathUtil.Lerp(Min, Max, t);

        public bool Equals(FloatRange other) => Min.Equals(other.Min) && Max.Equals(other.Max);

        public override bool Equals(object obj) => obj is FloatRange other && Equals(other);

        public override int GetHashCode() => (Min.GetHashCode() * 397) ^ Max.GetHashCode();

        public override string ToString() => $"[{Min}, {Max}]";
    }
}
