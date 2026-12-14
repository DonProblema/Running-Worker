using RunningWorker.Core;
using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// Scrolls the object to the left at the run's speed to fake forward motion. Stops when the run is over.
    /// Spawned objects are destroyed once off screen; looping scenery (with a
    /// <see cref="RepeatBackground"/>) is kept.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScrollLeft : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [Tooltip("Multiplier on the run speed, e.g. below 1 for distant scenery.")]
        [SerializeField, Min(0f)] private float speedScale = 1f;
        [SerializeField] private float despawnX = -15f;

        private bool despawnOffscreen;

        /// <summary>Injects the game for objects created at runtime.</summary>
        public void Init(GameManager gameManager) => game = gameManager;

        private void Awake() => despawnOffscreen = !TryGetComponent(out RepeatBackground _);

        private void Start()
        {
            if (game == null)
            {
                game = FindAnyObjectByType<GameManager>();
            }
        }

        private void Update()
        {
            if (game == null || game.Session.State == GameState.GameOver)
            {
                return;
            }

            float speed = game.Session.Speed * speedScale;
            transform.Translate(Vector3.left * (speed * Time.deltaTime), Space.World);

            if (despawnOffscreen && transform.position.x < despawnX)
            {
                Destroy(gameObject);
            }
        }
    }
}
