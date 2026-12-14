using System.Collections.Generic;
using RunningWorker.Core;

namespace RunningWorker.Tests
{
    /// <summary>Returns the given values in order, repeating the last one.</summary>
    internal sealed class SequenceRandom : IRandomSource
    {
        private readonly Queue<float> values;
        private float last;

        public SequenceRandom(params float[] values) => this.values = new Queue<float>(values);

        public float Value()
        {
            if (values.Count > 0)
            {
                last = values.Dequeue();
            }

            return last;
        }
    }
}
