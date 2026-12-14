using RunningWorker.Core;
using RunningWorker.Gameplay;
using TMPro;
using UnityEngine;

namespace RunningWorker.UI
{
    /// <summary>Shows the combo multiplier while a streak is going, with a punch on each food.</summary>
    [DisallowMultipleComponent]
    public sealed class ComboView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField, Min(1f)] private float punchScale = 1.3f;
        [SerializeField, Min(0.01f)] private float punchSeconds = 0.2f;

        private Coroutine punch;

        private void Start()
        {
            GameSession session = game.Session;
            session.FoodCollected += OnFoodCollected;
            session.Hit += OnHit;
            session.StateChanged += OnStateChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (game == null || game.Session == null)
            {
                return;
            }

            game.Session.FoodCollected -= OnFoodCollected;
            game.Session.Hit -= OnHit;
            game.Session.StateChanged -= OnStateChanged;
        }

        private void OnFoodCollected(int points)
        {
            Refresh();
            if (!label.gameObject.activeInHierarchy)
            {
                return;
            }

            if (punch != null)
            {
                StopCoroutine(punch);
            }

            punch = StartCoroutine(UiPunch.Play(label.transform, punchScale, punchSeconds));
        }

        private void OnHit(HitResult result) => Refresh();

        private void OnStateChanged(GameState state) => Refresh();

        private void Refresh()
        {
            GameSession session = game.Session;
            bool streak = session.ComboMultiplier > 1 && session.State != GameState.GameOver;
            label.gameObject.SetActive(streak);
            if (streak)
            {
                label.SetText("x{0} COMBO", session.ComboMultiplier);
            }
        }
    }
}
