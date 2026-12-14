using System.Collections;
using UnityEngine;

namespace RunningWorker.UI
{
    /// <summary>Small scale "punch" used to draw the eye to a HUD element that changed.</summary>
    internal static class UiPunch
    {
        public static IEnumerator Play(Transform target, float peakScale, float seconds)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                // Up and back down along a sine arc.
                float t = Mathf.Sin(elapsed / seconds * Mathf.PI);
                target.localScale = Vector3.one * Mathf.Lerp(1f, peakScale, t);
                yield return null;
            }

            target.localScale = Vector3.one;
        }
    }
}
