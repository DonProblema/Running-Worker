using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// Trauma-based camera shake: hits add trauma, which decays over time; the shake grows with trauma squared,
    /// so small hits stay subtle and big ones feel strong. Noise keeps the motion smooth rather than jittery.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField, Range(0f, 1f)] private float hitTrauma = 0.6f;
        [SerializeField, Range(0f, 1f)] private float deathTrauma = 0.9f;
        [Tooltip("Trauma lost per second.")]
        [SerializeField, Min(0.01f)] private float decayPerSecond = 1.5f;
        [Tooltip("Largest camera offset in world units. The camera is far from the action, so this needs to be large.")]
        [SerializeField, Min(0f)] private float maxOffset = 1.2f;
        [SerializeField, Min(0f)] private float maxRollDegrees = 2.5f;
        [SerializeField, Min(0.1f)] private float frequency = 22f;

        private Vector3 basePosition;
        private Quaternion baseRotation;
        private float trauma;
        private float seed;

        /// <summary>Adds trauma in [0, 1]; the total is capped at 1.</summary>
        public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        private void Start()
        {
            basePosition = transform.localPosition;
            baseRotation = transform.localRotation;
            seed = Random.value * 100f;
            game.Session.Hit += OnHit;
        }

        private void OnDestroy()
        {
            if (game != null && game.Session != null)
            {
                game.Session.Hit -= OnHit;
            }
        }

        private void OnHit(HitResult result) => AddTrauma(result == HitResult.GameOver ? deathTrauma : hitTrauma);

        private void LateUpdate()
        {
            if (trauma <= 0f)
            {
                return;
            }

            float shake = trauma * trauma;
            float time = Time.time * frequency;
            var offset = new Vector3(Noise(seed, time), Noise(seed + 1f, time), 0f) * (maxOffset * shake);
            float roll = Noise(seed + 2f, time) * maxRollDegrees * shake;

            transform.localPosition = basePosition + offset;
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, roll);

            trauma = Mathf.Max(0f, trauma - (decayPerSecond * Time.deltaTime));
            if (trauma == 0f)
            {
                transform.localPosition = basePosition;
                transform.localRotation = baseRotation;
            }
        }

        // Perlin noise mapped to [-1, 1].
        private static float Noise(float x, float y) => (Mathf.PerlinNoise(x, y) * 2f) - 1f;
    }
}
