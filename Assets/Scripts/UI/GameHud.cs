using RunningWorker.Core;
using RunningWorker.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RunningWorker.UI
{
    /// <summary>Shows the right panels for each <see cref="GameState"/> and the live score.</summary>
    [DisallowMultipleComponent]
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI gameOverText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button restartButton;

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
            game.Session.StateChanged += OnStateChanged;
            game.Session.ScoreChanged += OnScoreChanged;
            OnStateChanged(game.Session.State);
            OnScoreChanged(game.Session.Score);
        }

        private void OnDestroy()
        {
            if (game != null && game.Session != null)
            {
                game.Session.StateChanged -= OnStateChanged;
                game.Session.ScoreChanged -= OnScoreChanged;
            }
        }

        private void OnStateChanged(GameState state)
        {
            titleText.gameObject.SetActive(state == GameState.Menu);
            startButton.gameObject.SetActive(state == GameState.Menu);
            scoreText.gameObject.SetActive(state != GameState.Menu);
            gameOverText.gameObject.SetActive(state == GameState.GameOver);
            restartButton.gameObject.SetActive(state == GameState.GameOver);
        }

        private void OnScoreChanged(int score) => scoreText.text = $"Score: {score}";
    }
}
