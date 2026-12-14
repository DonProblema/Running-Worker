namespace RunningWorker.Core
{
    /// <summary>Outcome of the player touching an obstacle.</summary>
    public enum HitResult
    {
        /// <summary>The hit did not count: the player was invulnerable or no run is active.</summary>
        Ignored,

        /// <summary>The player lost a life and is briefly invulnerable.</summary>
        LifeLost,

        /// <summary>The player lost the last life and the run ended.</summary>
        GameOver,
    }
}
