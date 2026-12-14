using UnityEngine;

namespace RunningWorker.Gameplay
{
    internal static class AudioUtil
    {
        /// <summary>Returns a random non-null clip, or null if there is none.</summary>
        public static AudioClip PickRandom(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0)
            {
                return null;
            }

            int start = Random.Range(0, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                AudioClip clip = clips[(start + i) % clips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }
    }
}
