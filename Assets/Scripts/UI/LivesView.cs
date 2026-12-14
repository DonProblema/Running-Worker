using System.Collections.Generic;
using RunningWorker.Core;
using RunningWorker.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RunningWorker.UI
{
    /// <summary>One heart per life, plus a bar showing progress to the next life.</summary>
    [DisallowMultipleComponent]
    public sealed class LivesView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [Tooltip("First heart; the rest are cloned from it up to the maximum lives.")]
        [SerializeField] private Image heartTemplate;
        [SerializeField] private GameObject progressRoot;
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private Color fullColor = new Color(1f, 0.27f, 0.33f);
        [SerializeField] private Color emptyColor = new Color(0.15f, 0.15f, 0.15f, 0.55f);
        [SerializeField, Min(1f)] private float punchScale = 1.4f;
        [SerializeField, Min(0.01f)] private float punchSeconds = 0.25f;

        private readonly List<Image> hearts = new List<Image>();
        private int shownLives;

        private void Start()
        {
            GameSession session = game.Session;
            hearts.Add(heartTemplate);
            for (int i = 1; i < session.MaxLives; i++)
            {
                Image heart = Instantiate(heartTemplate, heartTemplate.transform.parent);
                heart.name = $"{heartTemplate.name} {i + 1}";
                hearts.Add(heart);
            }

            shownLives = session.Lives;
            session.LivesChanged += OnLivesChanged;
            session.FoodCollected += OnFoodCollected;
            session.Hit += OnHit;
            Refresh();
        }

        private void OnDestroy()
        {
            if (game == null || game.Session == null)
            {
                return;
            }

            game.Session.LivesChanged -= OnLivesChanged;
            game.Session.FoodCollected -= OnFoodCollected;
            game.Session.Hit -= OnHit;
        }

        private void OnLivesChanged(int lives)
        {
            // Punch the heart that changed: the one gained, or the one just lost.
            int changed = lives > shownLives ? lives - 1 : lives;
            shownLives = lives;
            Refresh();

            if (changed >= 0 && changed < hearts.Count)
            {
                StartCoroutine(UiPunch.Play(hearts[changed].transform, punchScale, punchSeconds));
            }
        }

        private void OnFoodCollected(int points) => Refresh();

        private void OnHit(HitResult result) => Refresh();

        private void Refresh()
        {
            GameSession session = game.Session;
            for (int i = 0; i < hearts.Count; i++)
            {
                hearts[i].color = i < session.Lives ? fullColor : emptyColor;
            }

            bool recovering = session.Lives > 0 && session.Lives < session.MaxLives;
            progressRoot.SetActive(recovering);
            if (!recovering)
            {
                return;
            }

            progressFill.anchorMax = new Vector2((float)session.FoodTowardsLife / session.FoodPerLife, 1f);
            progressText.SetText("Next life {0}/{1}", (float)session.FoodTowardsLife, session.FoodPerLife);
        }
    }
}
