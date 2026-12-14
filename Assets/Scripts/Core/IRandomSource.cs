namespace RunningWorker.Core
{
    /// <summary>Source of randomness, so gameplay rules can be tested with a fixed sequence.</summary>
    public interface IRandomSource
    {
        /// <summary>Returns a value in [0, 1).</summary>
        float Value();
    }
}
