using System;
using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Inspector-editable mirror of <see cref="GameRules"/>, so balance is tuned without code.</summary>
    [Serializable]
    public sealed class GameTuning
    {
        [Header("Lives")]
        [SerializeField, Min(1)] private int maxLives = 3;
        [Tooltip("Food collected in a row, without being hit, to restore one life.")]
        [SerializeField, Min(1)] private int foodPerLife = 8;
        [SerializeField, Min(0f)] private float invulnerabilitySeconds = 1.5f;

        [Header("Score")]
        [SerializeField, Min(0f)] private float pointsPerMeter = 1f;
        [SerializeField, Min(0)] private int foodPoints = 25;
        [SerializeField, Min(1)] private int maxComboMultiplier = 5;

        [Header("Difficulty")]
        [SerializeField, Min(0.1f)] private float startSpeed = 20f;
        [SerializeField, Min(0.1f)] private float maxSpeed = 40f;
        [SerializeField, Min(1f)] private float difficultyRampSeconds = 120f;
        [Tooltip("Seconds between spawns at the start (min, max). Keep the minimum above the jump airtime (~1.3 s).")]
        [SerializeField] private Vector2 startSpawnInterval = new Vector2(1.8f, 3.2f);
        [Tooltip("Seconds between spawns once the ramp is complete (min, max).")]
        [SerializeField] private Vector2 endSpawnInterval = new Vector2(1.5f, 2.2f);

        public GameRules ToRules() => new GameRules
        {
            MaxLives = maxLives,
            FoodPerLife = foodPerLife,
            InvulnerabilitySeconds = invulnerabilitySeconds,
            PointsPerMeter = pointsPerMeter,
            FoodPoints = foodPoints,
            MaxComboMultiplier = maxComboMultiplier,
            StartSpeed = startSpeed,
            MaxSpeed = Mathf.Max(maxSpeed, startSpeed),
            DifficultyRampSeconds = difficultyRampSeconds,
            StartSpawnInterval = ToRange(startSpawnInterval),
            EndSpawnInterval = ToRange(endSpawnInterval),
        };

        private static FloatRange ToRange(Vector2 value) => new FloatRange(value.x, Mathf.Max(value.x, value.y));
    }
}
