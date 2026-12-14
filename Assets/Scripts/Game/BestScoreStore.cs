using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Persists the local best score on this device.</summary>
    public static class BestScoreStore
    {
        private const string Key = "running-worker.best-score";

        public static int Load() => Mathf.Max(0, PlayerPrefs.GetInt(Key, 0));

        public static void Save(int score)
        {
            PlayerPrefs.SetInt(Key, score);
            PlayerPrefs.Save();
        }
    }
}
