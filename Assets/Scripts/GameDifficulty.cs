using UnityEngine;

/// <summary>
/// Pure, stateless difficulty curve so it can be unit tested.
/// The game gets faster and spawns more often the longer the run lasts.
/// </summary>
public static class GameDifficulty
{
    public const float BaseSpeed = 20f;
    public const float MaxSpeed = 40f;
    // Seconds needed to reach MaxSpeed.
    public const float SecondsToMaxDifficulty = 120f;

    public const float BaseMinSpawnDelay = 1.5f;
    public const float BaseMaxSpawnDelay = 5f;
    public const float HardestMinSpawnDelay = 0.9f;
    public const float HardestMaxSpawnDelay = 2.2f;

    /// <summary>0 at the start of a run, 1 at maximum difficulty.</summary>
    public static float Progress(float elapsedSeconds)
    {
        return Mathf.Clamp01(elapsedSeconds / SecondsToMaxDifficulty);
    }

    public static float SpeedAt(float elapsedSeconds)
    {
        return Mathf.Lerp(BaseSpeed, MaxSpeed, Progress(elapsedSeconds));
    }

    public static float MinSpawnDelayAt(float elapsedSeconds)
    {
        return Mathf.Lerp(BaseMinSpawnDelay, HardestMinSpawnDelay, Progress(elapsedSeconds));
    }

    public static float MaxSpawnDelayAt(float elapsedSeconds)
    {
        return Mathf.Lerp(BaseMaxSpawnDelay, HardestMaxSpawnDelay, Progress(elapsedSeconds));
    }
}
