using RunningWorker.Gameplay;
using TMPro;
using UnityEngine;

namespace RunningWorker.UI
{
    /// <summary>Live score, distance and best score. Text is only rebuilt when a value changes.</summary>
    [DisallowMultipleComponent]
    public sealed class StatsView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI distanceText;
        [SerializeField] private TextMeshProUGUI bestText;

        private int shownScore = -1;
        private int shownDistance = -1;
        private int shownBest = -1;

        private void LateUpdate()
        {
            var session = game.Session;

            if (session.Score != shownScore)
            {
                shownScore = session.Score;
                scoreText.SetText("{0}", shownScore);
            }

            int distance = (int)session.Distance;
            if (distance != shownDistance)
            {
                shownDistance = distance;
                distanceText.SetText("{0} m", shownDistance);
            }

            int best = Mathf.Max(session.BestScore, session.Score);
            if (best != shownBest)
            {
                shownBest = best;
                bestText.SetText("Best {0}", shownBest);
            }
        }
    }
}
