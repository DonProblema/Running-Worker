using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Spawns weighted patterns of obstacles and food, faster as the run gets harder.</summary>
    [DisallowMultipleComponent]
    public sealed class ObstacleSpawner : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject obstaclePrefab;
        [SerializeField] private GameObject foodPrefab;
        [SerializeField] private Vector3 spawnOrigin = new Vector3(25f, 0f, 0f);

        [SerializeField]
        private SpawnPattern[] patterns =
        {
            new SpawnPattern(
                "Barrier with food above", 3f, 0f,
                new SpawnItem(SpawnKind.Obstacle, Vector3.zero),
                new SpawnItem(SpawnKind.Food, new Vector3(0f, 5f, 0f))),
            new SpawnPattern(
                "Barrier", 2f, 0f,
                new SpawnItem(SpawnKind.Obstacle, Vector3.zero)),
            new SpawnPattern(
                "Food arc", 1.5f, 0f,
                new SpawnItem(SpawnKind.Food, new Vector3(-3f, 4f, 0f)),
                new SpawnItem(SpawnKind.Food, new Vector3(0f, 5f, 0f)),
                new SpawnItem(SpawnKind.Food, new Vector3(3f, 4f, 0f))),
            new SpawnPattern(
                "Double barrier", 1.5f, 0.35f,
                new SpawnItem(SpawnKind.Obstacle, Vector3.zero),
                new SpawnItem(SpawnKind.Obstacle, new Vector3(3.5f, 0f, 0f))),
        };

        private SpawnScheduler scheduler;
        private SpawnOption[] options;

        private void Start()
        {
            scheduler = new SpawnScheduler(game.Session.Rules, UnityRandomSource.Instance);
            options = new SpawnOption[patterns.Length];
            for (int i = 0; i < patterns.Length; i++)
            {
                options[i] = new SpawnOption(patterns[i].Weight, patterns[i].MinDifficulty);
            }
        }

        private void Update()
        {
            GameSession session = game.Session;
            if (!session.IsPlaying || !scheduler.Tick(Time.deltaTime, session.Difficulty))
            {
                return;
            }

            int index = scheduler.Pick(options, session.Difficulty);
            if (index >= 0)
            {
                Spawn(patterns[index]);
            }
        }

        private void Spawn(SpawnPattern pattern)
        {
            foreach (SpawnItem item in pattern.Items)
            {
                GameObject prefab = item.Kind == SpawnKind.Obstacle ? obstaclePrefab : foodPrefab;
                if (prefab == null)
                {
                    continue;
                }

                GameObject instance = Instantiate(prefab, spawnOrigin + item.Offset, prefab.transform.rotation);
                if (instance.TryGetComponent(out ScrollLeft scroll))
                {
                    scroll.Init(game);
                }
            }
        }
    }
}
