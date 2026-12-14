using System.Collections;
using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Spawns an obstacle with food above it at random intervals while a run is active.</summary>
    [DisallowMultipleComponent]
    public sealed class ObstacleSpawner : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject obstaclePrefab;
        [SerializeField] private GameObject foodPrefab;
        [SerializeField] private Vector3 obstacleSpawnPoint = new Vector3(25f, 0f, 0f);
        [SerializeField] private Vector3 foodSpawnPoint = new Vector3(25f, 5f, 0f);
        [SerializeField] private Vector2 intervalRange = new Vector2(1.5f, 5f);

        private Coroutine spawning;

        private void Start()
        {
            game.Session.StateChanged += OnStateChanged;
            OnStateChanged(game.Session.State);
        }

        private void OnDestroy()
        {
            if (game != null && game.Session != null)
            {
                game.Session.StateChanged -= OnStateChanged;
            }
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Playing && spawning == null)
            {
                spawning = StartCoroutine(SpawnLoop());
            }
            else if (state != GameState.Playing && spawning != null)
            {
                StopCoroutine(spawning);
                spawning = null;
            }
        }

        private IEnumerator SpawnLoop()
        {
            while (game.Session.IsPlaying)
            {
                yield return new WaitForSeconds(Random.Range(intervalRange.x, intervalRange.y));

                if (game.Session.IsPlaying)
                {
                    Spawn(obstaclePrefab, obstacleSpawnPoint);
                    Spawn(foodPrefab, foodSpawnPoint);
                }
            }

            spawning = null;
        }

        private void Spawn(GameObject prefab, Vector3 position)
        {
            if (prefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(prefab, position, prefab.transform.rotation);
            if (instance.TryGetComponent(out ScrollLeft scroll))
            {
                scroll.Init(game);
            }
        }

        private void OnValidate()
        {
            if (intervalRange.y < intervalRange.x)
            {
                intervalRange.y = intervalRange.x;
            }
        }
    }
}
