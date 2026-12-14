using System;
using RunningWorker.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// Owns the <see cref="GameSession"/> for the scene and wires the player into it.
    /// Runs before other gameplay scripts so <see cref="Session"/> is ready in their Start.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        private const string RestartActionPath = "Gameplay/Restart";

        [SerializeField] private InputActionAsset actions;
        [SerializeField] private PlayerController player;
        [SerializeField, Min(0)] private int pointsPerFood = 1;

        private InputAction restartAction;

        public GameSession Session { get; private set; }

        public void StartGame() => Session.Start();

        public void Restart()
        {
            // Reloading the scene is the simplest way to reset every spawned object.
            Scene scene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(scene.buildIndex);
        }

        private void Awake()
        {
            Session = new GameSession();

            if (actions == null)
            {
                throw new InvalidOperationException($"{nameof(GameManager)} needs an input actions asset.");
            }

            if (player == null)
            {
                throw new InvalidOperationException($"{nameof(GameManager)} needs a {nameof(PlayerController)}.");
            }

            restartAction = actions.FindAction(RestartActionPath, throwIfNotFound: true);
        }

        private void OnEnable()
        {
            Session.StateChanged += OnStateChanged;
            player.Crashed += OnPlayerCrashed;
            player.Collected += OnPlayerCollected;
            restartAction.performed += OnRestartPerformed;
            restartAction.Enable();
        }

        private void OnDisable()
        {
            Session.StateChanged -= OnStateChanged;
            player.Crashed -= OnPlayerCrashed;
            player.Collected -= OnPlayerCollected;
            restartAction.performed -= OnRestartPerformed;
            restartAction.Disable();
        }

        private void Start() => OnStateChanged(Session.State);

        private void OnStateChanged(GameState state) => player.SetControllable(state == GameState.Playing);

        private void OnPlayerCrashed() => Session.End();

        private void OnPlayerCollected(GameObject item) => Session.AddScore(pointsPerFood);

        private void OnRestartPerformed(InputAction.CallbackContext context)
        {
            if (Session.State == GameState.GameOver)
            {
                Restart();
            }
        }
    }
}
