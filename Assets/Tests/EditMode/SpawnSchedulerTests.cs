using System;
using NUnit.Framework;
using RunningWorker.Core;

namespace RunningWorker.Tests
{
    public sealed class SpawnSchedulerTests
    {
        private static GameRules Rules() => new GameRules
        {
            StartSpawnInterval = new FloatRange(2f, 4f),
            EndSpawnInterval = new FloatRange(1f, 2f),
        };

        [Test]
        public void IntervalAt_InterpolatesBetweenStartAndEnd()
        {
            var scheduler = new SpawnScheduler(Rules(), new SequenceRandom(0f));

            Assert.That(scheduler.IntervalAt(0f), Is.EqualTo(new FloatRange(2f, 4f)));
            Assert.That(scheduler.IntervalAt(0.5f), Is.EqualTo(new FloatRange(1.5f, 3f)));
            Assert.That(scheduler.IntervalAt(2f), Is.EqualTo(new FloatRange(1f, 2f)));
        }

        [Test]
        public void Tick_SpawnsWhenTheIntervalElapses()
        {
            // First interval 2 s (random 0), then 3 s (random 0.5) at difficulty 0.
            var scheduler = new SpawnScheduler(Rules(), new SequenceRandom(0f, 0.5f));

            Assert.That(scheduler.Tick(1.9f, 0f), Is.False);
            Assert.That(scheduler.Tick(0.1f, 0f), Is.True);
            Assert.That(scheduler.TimeUntilNext, Is.EqualTo(3f).Within(1e-5));
        }

        [Test]
        public void Tick_LongFrame_SpawnsOnceAndReschedules()
        {
            var scheduler = new SpawnScheduler(Rules(), new SequenceRandom(0f));

            Assert.That(scheduler.Tick(30f, 0f), Is.True);
            Assert.That(scheduler.TimeUntilNext, Is.EqualTo(2f).Within(1e-5));
        }

        [TestCase(0.0f, 0)]
        [TestCase(0.49f, 0)]
        [TestCase(0.5f, 1)]
        [TestCase(0.99f, 1)]
        public void Pick_ChoosesByWeight(float roll, int expected)
        {
            var scheduler = new SpawnScheduler(Rules(), new SequenceRandom(0f, roll));
            var options = new[] { new SpawnOption(1f, 0f), new SpawnOption(1f, 0f) };

            Assert.That(scheduler.Pick(options, 0f), Is.EqualTo(expected));
        }

        [Test]
        public void Pick_SkipsPatternsAboveTheDifficulty()
        {
            var scheduler = new SpawnScheduler(Rules(), new SequenceRandom(0f, 0.99f));
            var options = new[] { new SpawnOption(1f, 0f), new SpawnOption(5f, 0.5f) };

            Assert.That(scheduler.Pick(options, 0.2f), Is.EqualTo(0));
            Assert.That(scheduler.Pick(options, 0.5f), Is.EqualTo(1));
        }

        [Test]
        public void Pick_NoAvailablePattern_ReturnsMinusOne()
        {
            var scheduler = new SpawnScheduler(Rules(), new SequenceRandom(0f));
            var options = new[] { new SpawnOption(0f, 0f), new SpawnOption(1f, 0.9f) };

            Assert.That(scheduler.Pick(options, 0.1f), Is.EqualTo(-1));
            Assert.That(scheduler.Pick(Array.Empty<SpawnOption>(), 1f), Is.EqualTo(-1));
        }

        [Test]
        public void Constructor_RequiresRulesAndRandom()
        {
            Assert.Throws<ArgumentNullException>(() => new SpawnScheduler(null, new SequenceRandom()));
            Assert.Throws<ArgumentNullException>(() => new SpawnScheduler(Rules(), null));
        }
    }
}
