using System;

namespace RunningWorker.Core
{
    /// <summary>
    /// Decides which environment theme is shown: a random one when the run starts, then a different one
    /// every <see cref="MetersPerTheme"/> meters, so the scenery never repeats twice in a row.
    /// </summary>
    public sealed class ThemeRotation
    {
        private readonly int themeCount;
        private readonly IRandomSource random;
        private float nextChangeAt;

        public ThemeRotation(int themeCount, float metersPerTheme, IRandomSource random)
        {
            if (themeCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(themeCount), "At least one theme is required.");
            }

            if (metersPerTheme <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(metersPerTheme), "The distance between themes must be positive.");
            }

            this.themeCount = themeCount;
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            MetersPerTheme = metersPerTheme;
            Current = Pick(themeCount);
            nextChangeAt = metersPerTheme;
        }

        public float MetersPerTheme { get; }

        /// <summary>Index of the theme being shown.</summary>
        public int Current { get; private set; }

        /// <summary>Moves on to a new theme once the run passes the next change; returns whether it changed.</summary>
        public bool Advance(float distance)
        {
            if (distance < nextChangeAt)
            {
                return false;
            }

            // One change at most, even after a long frame.
            while (nextChangeAt <= distance)
            {
                nextChangeAt += MetersPerTheme;
            }

            if (themeCount == 1)
            {
                return false;
            }

            // Pick among the other themes: skip over the current one.
            int next = Pick(themeCount - 1);
            Current = next >= Current ? next + 1 : next;
            return true;
        }

        private int Pick(int count) => Math.Min((int)(random.Value() * count), count - 1);
    }
}
