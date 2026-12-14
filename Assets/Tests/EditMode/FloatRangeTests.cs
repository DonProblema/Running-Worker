using System;
using NUnit.Framework;
using RunningWorker.Core;

namespace RunningWorker.Tests
{
    public sealed class FloatRangeTests
    {
        [Test]
        public void Constructor_RejectsInvertedOrNaNBounds()
        {
            Assert.Throws<ArgumentException>(() => new FloatRange(2f, 1f));
            Assert.Throws<ArgumentException>(() => new FloatRange(float.NaN, 1f));
        }

        [TestCase(0f, 10f)]
        [TestCase(0.5f, 15f)]
        [TestCase(1f, 20f)]
        public void At_MapsIntoTheRange(float t, float expected)
        {
            Assert.That(new FloatRange(10f, 20f).At(t), Is.EqualTo(expected));
        }
    }
}
