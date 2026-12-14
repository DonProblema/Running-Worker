using System;
using System.Collections.Generic;

namespace RunningWorker.Core
{
    /// <summary>A spawn pattern as the scheduler sees it: how likely it is and from which difficulty.</summary>
    public readonly struct SpawnOption
    {
        public SpawnOption(float weight, float minDifficulty)
        {
            Weight = weight;
            MinDifficulty = minDifficulty;
        }

        public float Weight { get; }

        public float MinDifficulty { get; }
    }

    /// <summary>Decides when the next spawn is due and which pattern it uses.</summary>
    public sealed class SpawnScheduler
    {
        // Absorbs float rounding when frame times add up exactly to the interval.
        private const float TimeEpsilon = 1e-4f;

        private readonly GameRules rules;
        private readonly IRandomSource random;

        public SpawnScheduler(GameRules rules, IRandomSource random)
        {
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            TimeUntilNext = NextInterval(0f);
        }

        public float TimeUntilNext { get; private set; }

        /// <summary>Seconds between spawns at the given difficulty.</summary>
        public FloatRange IntervalAt(float difficulty)
            => FloatRange.Lerp(rules.StartSpawnInterval, rules.EndSpawnInterval, difficulty);

        /// <summary>Advances the timer. Returns true when a spawn is due, and schedules the next one.</summary>
        public bool Tick(float deltaTime, float difficulty)
        {
            TimeUntilNext -= deltaTime;
            if (TimeUntilNext > TimeEpsilon)
            {
                return false;
            }

            TimeUntilNext += NextInterval(difficulty);
            if (TimeUntilNext <= 0f)
            {
                // A long frame must not cause a burst of spawns.
                TimeUntilNext = NextInterval(difficulty);
            }

            return true;
        }

        /// <summary>Picks a pattern by weight among those unlocked at the difficulty.</summary>
        /// <returns>The index of the pattern, or -1 if none is available.</returns>
        public int Pick(IReadOnlyList<SpawnOption> options, float difficulty)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            float total = 0f;
            for (int i = 0; i < options.Count; i++)
            {
                total += WeightAt(options[i], difficulty);
            }

            if (total <= 0f)
            {
                return -1;
            }

            float roll = random.Value() * total;
            int last = -1;
            for (int i = 0; i < options.Count; i++)
            {
                float weight = WeightAt(options[i], difficulty);
                if (weight <= 0f)
                {
                    continue;
                }

                last = i;
                if (roll < weight)
                {
                    return i;
                }

                roll -= weight;
            }

            // Floating point leftovers land on the last available pattern.
            return last;
        }

        private static float WeightAt(SpawnOption option, float difficulty)
            => difficulty >= option.MinDifficulty && option.Weight > 0f ? option.Weight : 0f;

        private float NextInterval(float difficulty) => IntervalAt(difficulty).At(random.Value());
    }
}
