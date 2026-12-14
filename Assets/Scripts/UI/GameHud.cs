using System.Text;
using RunningWorker.Core;
using RunningWorker.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RunningWorker.UI
{
    /// <summary>Shows the right panels for each <see cref="GameState"/> and the run's live stats.</summary>
    [DisallowMultipleComponent]
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI gameOverText;
        [SerializeField] private TextMeshProUGUI pausedText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button restartButton;

        private readonly StringBuilder builder = new StringBuilder(96);
        private bool dirty = true;

        private void OnEnable()
        {
            startButton.onClick.AddListener(game.StartGame);
            restartButton.onClick.AddListener(game.Restart);
        }

        private void OnDisable()
        {
            startButton.onClick.RemoveListener(game.StartGame);
            restartButton.onClick.RemoveListener(game.Restart);
        }

        private void Start()
        {
            GameSession session = game.Session;
            session.StateChanged += OnStateChanged;
            session.ScoreChanged += MarkDirty;
            session.LivesChanged += MarkDirty;
            session.FoodCollected += MarkDirty;
            session.Hit += OnHit;
            OnStateChanged(session.State);
        }

        private void OnDestroy()
        {
            if (game == null || game.Session == null)
            {
                return;
            }

            GameSession session = game.Session;
            session.StateChanged -= OnStateChanged;
            session.ScoreChanged -= MarkDirty;
            session.LivesChanged -= MarkDirty;
            session.FoodCollected -= MarkDirty;
            session.Hit -= OnHit;
        }

        // Rebuilt at most once per frame, however many stats changed.
        private void LateUpdate()
        {
            if (dirty)
            {
                dirty = false;
                scoreText.SetText(BuildStats(game.Session));
            }
        }

        private void OnStateChanged(GameState state)
        {
            titleText.gameObject.SetActive(state == GameState.Menu);
            startButton.gameObject.SetActive(state == GameState.Menu);
            scoreText.gameObject.SetActive(state != GameState.Menu);
            gameOverText.gameObject.SetActive(state == GameState.GameOver);
            restartButton.gameObject.SetActive(state == GameState.GameOver);
            if (pausedText != null)
            {
                pausedText.gameObject.SetActive(state == GameState.Paused);
            }

            dirty = true;
        }

        private void OnHit(HitResult result) => dirty = true;

        private void MarkDirty(int value) => dirty = true;

        private StringBuilder BuildStats(GameSession session)
        {
            builder.Clear();
            builder.Append("Score: ").Append(session.Score);
            builder.Append("   Best: ").Append(System.Math.Max(session.BestScore, session.Score));

            builder.Append("\nLives: ").Append(session.Lives).Append('/').Append(session.MaxLives);
            if (session.Lives < session.MaxLives && session.State != GameState.GameOver)
            {
                builder.Append("  (+").Append(session.FoodTowardsLife).Append('/').Append(session.FoodPerLife).Append(')');
            }

            if (session.ComboMultiplier > 1 && session.State != GameState.GameOver)
            {
                builder.Append("\nCombo x").Append(session.ComboMultiplier);
            }

            if (session.State == GameState.GameOver)
            {
                builder.Append("\nDistance: ").Append((int)session.Distance).Append(" m");
                if (session.IsNewBest)
                {
                    builder.Append("\nNew best!");
                }
            }

            return builder;
        }
    }
}
