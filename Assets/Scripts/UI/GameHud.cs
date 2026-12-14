using System.Collections.Generic;
using RunningWorker.Core;
using RunningWorker.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RunningWorker.UI
{
    /// <summary>Switches the screen panels with the <see cref="GameState"/> and wires their buttons.</summary>
    [DisallowMultipleComponent]
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private GameManager game;

        [Header("Panels")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button restartButton;

        [Header("Texts")]
        [SerializeField] private TextMeshProUGUI menuBestText;
        [SerializeField] private TextMeshProUGUI summaryText;

        private readonly List<(Button Button, UnityAction Action)> bindings = new List<(Button, UnityAction)>();

        private void OnEnable()
        {
            Bind(startButton, game.StartGame);
            Bind(pauseButton, game.Pause);
            Bind(resumeButton, game.Resume);
            Bind(pauseRestartButton, game.Restart);
            Bind(restartButton, game.Restart);
        }

        private void OnDisable()
        {
            foreach ((Button button, UnityAction action) in bindings)
            {
                button.onClick.RemoveListener(action);
            }

            bindings.Clear();
        }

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
            menuPanel.SetActive(state == GameState.Menu);
            hudPanel.SetActive(state == GameState.Playing || state == GameState.Paused);
            pausePanel.SetActive(state == GameState.Paused);
            gameOverPanel.SetActive(state == GameState.GameOver);

            GameSession session = game.Session;
            if (state == GameState.Menu)
            {
                menuBestText.gameObject.SetActive(session.BestScore > 0);
                menuBestText.SetText("Best {0}", session.BestScore);
            }
            else if (state == GameState.GameOver)
            {
                summaryText.text = BuildSummary(session);
            }
        }

        private static string BuildSummary(GameSession session)
        {
            string summary = $"Score  {session.Score}\nDistance  {(int)session.Distance} m\nBest  {session.BestScore}";
            return session.IsNewBest ? summary + "\n<color=#FFD54A>New best!</color>" : summary;
        }

        // Buttons are deselected after a click: otherwise Space, which also submits the selected button,
        // would press it again while jumping.
        private void Bind(Button button, UnityAction action)
        {
            UnityAction wrapped = () =>
            {
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }

                action();
            };

            button.onClick.AddListener(wrapped);
            bindings.Add((button, wrapped));
        }
    }
}
