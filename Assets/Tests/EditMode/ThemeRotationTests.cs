using System;
using NUnit.Framework;
using RunningWorker.Core;

namespace RunningWorker.Tests
{
    public sealed class ThemeRotationTests
    {
        [Test]
        public void Constructor_PicksTheStartingThemeAtRandom()
        {
            Assert.That(new ThemeRotation(4, 600f, new SequenceRandom(0f)).Current, Is.EqualTo(0));
            Assert.That(new ThemeRotation(4, 600f, new SequenceRandom(0.5f)).Current, Is.EqualTo(2));
            Assert.That(new ThemeRotation(4, 600f, new SequenceRandom(0.99f)).Current, Is.EqualTo(3));
        }

        [Test]
        public void Advance_KeepsTheThemeUntilTheNextChange()
        {
            var rotation = new ThemeRotation(4, 600f, new SequenceRandom(0.5f));

            Assert.That(rotation.Advance(0f), Is.False);
            Assert.That(rotation.Advance(599.9f), Is.False);
            Assert.That(rotation.Current, Is.EqualTo(2));
        }

        [Test]
        public void Advance_ChangesToADifferentTheme()
        {
            // Starts on theme 2; the next pick among the other three (0, 1, 3) lands on the current index.
            var rotation = new ThemeRotation(4, 600f, new SequenceRandom(0.5f, 0.7f));

            Assert.That(rotation.Advance(600f), Is.True);
            Assert.That(rotation.Current, Is.EqualTo(3));
        }

        [Test]
        public void Advance_PicksThemesBelowTheCurrentOne()
        {
            var rotation = new ThemeRotation(4, 600f, new SequenceRandom(0.5f, 0f));

            rotation.Advance(600f);

            Assert.That(rotation.Current, Is.EqualTo(0));
        }

        [Test]
        public void Advance_NeverRepeatsATheme()
        {
            var random = new Random(7);
            var rotation = new ThemeRotation(3, 100f, new FuncRandom(() => (float)random.NextDouble()));

            for (int meters = 100; meters <= 10_000; meters += 100)
            {
                int previous = rotation.Current;
                Assert.That(rotation.Advance(meters), Is.True);
                Assert.That(rotation.Current, Is.Not.EqualTo(previous));
                Assert.That(rotation.Current, Is.InRange(0, 2));
            }
        }

        [Test]
        public void Advance_ChangesOnceAfterALongJump()
        {
            var rotation = new ThemeRotation(4, 600f, new SequenceRandom(0f, 0f));

            Assert.That(rotation.Advance(1900f), Is.True);
            Assert.That(rotation.Advance(1999f), Is.False);
            Assert.That(rotation.Advance(2400f), Is.True);
        }

        [Test]
        public void Advance_WithOneTheme_NeverChanges()
        {
            var rotation = new ThemeRotation(1, 600f, new SequenceRandom(0.9f));

            Assert.That(rotation.Advance(600f), Is.False);
            Assert.That(rotation.Advance(5000f), Is.False);
            Assert.That(rotation.Current, Is.EqualTo(0));
        }

        [Test]
        public void Constructor_RejectsInvalidArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ThemeRotation(0, 600f, new SequenceRandom(0f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ThemeRotation(2, 0f, new SequenceRandom(0f)));
            Assert.Throws<ArgumentNullException>(() => new ThemeRotation(2, 600f, null));
        }

        private sealed class FuncRandom : IRandomSource
        {
            private readonly Func<float> next;

            public FuncRandom(Func<float> next) => this.next = next;

            public float Value() => next();
        }
    }
}
