using System;

namespace RunningWorker.Core
{
    /// <summary>Tunable numbers of a run. Defaults are the shipped balance.</summary>
    public sealed class GameRules
    {
        /// <summary>Lives at the start of a run, and the most a player can hold.</summary>
        public int MaxLives { get; set; } = 3;

        /// <summary>Food collected in a row, without being hit, to restore one life.</summary>
        public int FoodPerLife { get; set; } = 8;

        /// <summary>Seconds of invulnerability after losing a life.</summary>
        public float InvulnerabilitySeconds { get; set; } = 1.5f;

        public float PointsPerMeter { get; set; } = 1f;

        /// <summary>Base points of a food item, multiplied by the current combo.</summary>
        public int FoodPoints { get; set; } = 25;

        /// <summary>Highest combo multiplier; each food in a row raises it by one, a hit resets it.</summary>
        public int MaxComboMultiplier { get; set; } = 5;

        /// <summary>Scroll speed, in meters per second, at the start of a run.</summary>
        public float StartSpeed { get; set; } = 20f;

        /// <summary>Scroll speed once the difficulty ramp is complete.</summary>
        public float MaxSpeed { get; set; } = 40f;

        /// <summary>Seconds of play to go from the easiest to the hardest settings.</summary>
        public float DifficultyRampSeconds { get; set; } = 120f;

        /// <summary>Seconds between spawns at the start. Keep the minimum above the jump airtime (~1.3 s).</summary>
        public FloatRange StartSpawnInterval { get; set; } = new FloatRange(1.8f, 3.2f);

        /// <summary>Seconds between spawns once the difficulty ramp is complete.</summary>
        public FloatRange EndSpawnInterval { get; set; } = new FloatRange(1.5f, 2.2f);

        /// <summary>Throws if a value would break the game rules.</summary>
        public void Validate()
        {
            Require(MaxLives >= 1, nameof(MaxLives), "must be at least 1");
            Require(FoodPerLife >= 1, nameof(FoodPerLife), "must be at least 1");
            Require(InvulnerabilitySeconds >= 0f, nameof(InvulnerabilitySeconds), "must not be negative");
            Require(PointsPerMeter >= 0f, nameof(PointsPerMeter), "must not be negative");
            Require(FoodPoints >= 0, nameof(FoodPoints), "must not be negative");
            Require(MaxComboMultiplier >= 1, nameof(MaxComboMultiplier), "must be at least 1");
            Require(StartSpeed > 0f, nameof(StartSpeed), "must be positive");
            Require(MaxSpeed >= StartSpeed, nameof(MaxSpeed), "must not be below the start speed");
            Require(DifficultyRampSeconds > 0f, nameof(DifficultyRampSeconds), "must be positive");
            Require(StartSpawnInterval.Min > 0f, nameof(StartSpawnInterval), "must be positive");
            Require(EndSpawnInterval.Min > 0f, nameof(EndSpawnInterval), "must be positive");
        }

        private static void Require(bool condition, string name, string message)
        {
            if (!condition)
            {
                throw new ArgumentException($"{name} {message}.", name);
            }
        }
    }
}
