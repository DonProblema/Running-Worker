using System;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    public enum SpawnKind
    {
        Obstacle,
        Food,
    }

    /// <summary>One object of a <see cref="SpawnPattern"/>, relative to the spawn origin.</summary>
    [Serializable]
    public sealed class SpawnItem
    {
        [SerializeField] private SpawnKind kind;
        [SerializeField] private Vector3 offset;

        // Used by Unity's serializer.
        private SpawnItem()
        {
        }

        public SpawnItem(SpawnKind kind, Vector3 offset)
        {
            this.kind = kind;
            this.offset = offset;
        }

        public SpawnKind Kind => kind;

        public Vector3 Offset => offset;
    }

    /// <summary>A group of obstacles and food spawned together.</summary>
    [Serializable]
    public sealed class SpawnPattern
    {
        [SerializeField] private string name;
        [SerializeField, Min(0f)] private float weight = 1f;
        [Tooltip("Difficulty (0 to 1) from which the pattern can appear.")]
        [SerializeField, Range(0f, 1f)] private float minDifficulty;
        [SerializeField] private SpawnItem[] items = Array.Empty<SpawnItem>();

        // Used by Unity's serializer.
        private SpawnPattern()
        {
        }

        public SpawnPattern(string name, float weight, float minDifficulty, params SpawnItem[] items)
        {
            this.name = name;
            this.weight = weight;
            this.minDifficulty = minDifficulty;
            this.items = items;
        }

        public string Name => name;

        public float Weight => weight;

        public float MinDifficulty => minDifficulty;

        public SpawnItem[] Items => items;
    }
}
