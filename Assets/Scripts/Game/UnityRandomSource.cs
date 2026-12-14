using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary><see cref="IRandomSource"/> backed by <see cref="Random"/>.</summary>
    public sealed class UnityRandomSource : IRandomSource
    {
        public static readonly UnityRandomSource Instance = new UnityRandomSource();

        private UnityRandomSource()
        {
        }

        // Random.value is inclusive of 1; the contract is [0, 1).
        public float Value() => Mathf.Min(Random.value, 0.99999994f);
    }
}
