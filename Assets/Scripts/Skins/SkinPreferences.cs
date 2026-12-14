using UnityEngine;

namespace RunningWorker.Gameplay
{
    /// <summary>Remembers the chosen skin on this device.</summary>
    public static class SkinPreferences
    {
        private const string Key = "running-worker.skin";

        public static string Load() => PlayerPrefs.GetString(Key, string.Empty);

        public static void Save(string skinId)
        {
            PlayerPrefs.SetString(Key, skinId);
            PlayerPrefs.Save();
        }
    }
}
