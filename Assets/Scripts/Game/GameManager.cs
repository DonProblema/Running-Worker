using System;
using RunningWorker.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// Owns the <see cref="GameSession"/> for the scene, advances it every frame and wires the player into it.
    /// Runs before other gameplay scripts so <see cref="Session"/> is ready and ticked first.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        private const string RestartActionPath = "Gameplay/Restart";
        private const string PauseActionPath = "Gameplay/Pause";

        [SerializeField] private InputActionAsset actions;
        [SerializeField] private PlayerController player;
        [SerializeField] private GameTuning tuning = new GameTuning();

        private InputAction restartAction;
        private InputAction pauseAction;

        public GameSession Session { get; private set; }

        public void StartGame() => Session.Start();

        public void Pause() => Session.Pause();

        public void Resume() => Session.Resume();

        public void TogglePause() => Session.TogglePause();

        public void Restart()
        {
            // Reloading the scene is the simplest way to reset every spawned object.
            Scene scene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(scene.buildIndex);
        }

        private void Awake()
        {
            if (actions == null)
            {
                throw new InvalidOperationException($"{nameof(GameManager)} needs an input actions asset.");
            }

            if (player == null)
            {
                throw new InvalidOperationException($"{nameof(GameManager)} needs a {nameof(PlayerController)}.");
            }

            Session = new GameSession(tuning.ToRules(), BestScoreStore.Load());
            restartAction = actions.FindAction(RestartActionPath, throwIfNotFound: true);
            pauseAction = actions.FindAction(PauseActionPath, throwIfNotFound: true);
        }

        private void OnEnable()
        {
            Session.StateChanged += OnStateChanged;
            player.ObstacleHit += OnObstacleHit;
            player.Collected += OnPlayerCollected;
            restartAction.performed += OnRestartPerformed;
            pauseAction.performed += OnPausePerformed;
            restartAction.Enable();
            pauseAction.Enable();
        }

        private void OnDisable()
        {
            Session.StateChanged -= OnStateChanged;
            player.ObstacleHit -= OnObstacleHit;
            player.Collected -= OnPlayerCollected;
            restartAction.performed -= OnRestartPerformed;
            pauseAction.performed -= OnPausePerformed;
            restartAction.Disable();
            pauseAction.Disable();
        }

        private void Start() => OnStateChanged(Session.State);

        private void Update() => Session.Tick(Time.deltaTime);

        private void OnDestroy() => ApplyPause(false);

#if !UNITY_EDITOR
        // Losing focus (tab switch, app in background) pauses the run instead of losing lives.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                Session.Pause();
            }
        }
#endif

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Session.Pause();
            }
        }

        private void OnStateChanged(GameState state)
        {
            player.SetControllable(state == GameState.Playing);
            ApplyPause(state == GameState.Paused);

            if (state == GameState.GameOver)
            {
                player.Die();
                if (Session.IsNewBest)
                {
                    BestScoreStore.Save(Session.BestScore);
                }
            }
        }

        private void OnObstacleHit(GameObject obstacle)
        {
            switch (Session.RegisterHit())
            {
                case HitResult.LifeLost:
                    player.TakeDamage(obstacle, Session.Rules.InvulnerabilitySeconds);
                    break;
                case HitResult.Ignored when Session.IsInvulnerable:
                    player.PassThrough(obstacle);
                    break;
            }
        }

        private void OnPlayerCollected(GameObject item) => Session.CollectFood();

        private void OnRestartPerformed(InputAction.CallbackContext context)
        {
            if (Session.State == GameState.GameOver)
            {
                Restart();
            }
        }

        private void OnPausePerformed(InputAction.CallbackContext context) => Session.TogglePause();

        private static void ApplyPause(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
        }
    }
}
