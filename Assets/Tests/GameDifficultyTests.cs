using NUnit.Framework;

public class GameDifficultyTests
{
    [Test]
    public void Speed_StartsAtBase_AndIsCappedAtMax()
    {
        Assert.AreEqual(GameDifficulty.BaseSpeed, GameDifficulty.SpeedAt(0f), 0.001f);
        Assert.AreEqual(GameDifficulty.MaxSpeed, GameDifficulty.SpeedAt(GameDifficulty.SecondsToMaxDifficulty), 0.001f);
        Assert.AreEqual(GameDifficulty.MaxSpeed, GameDifficulty.SpeedAt(10000f), 0.001f);
    }

    [Test]
    public void Speed_NeverDecreasesOverTime()
    {
        float previous = GameDifficulty.SpeedAt(0f);
        for (float t = 1f; t <= 200f; t += 1f)
        {
            float current = GameDifficulty.SpeedAt(t);
            Assert.GreaterOrEqual(current, previous);
            previous = current;
        }
    }

    [Test]
    public void SpawnDelays_ShrinkButStayValid()
    {
        for (float t = 0f; t <= 200f; t += 5f)
        {
            float min = GameDifficulty.MinSpawnDelayAt(t);
            float max = GameDifficulty.MaxSpawnDelayAt(t);
            Assert.Greater(min, 0f);
            Assert.LessOrEqual(min, max);
        }
        Assert.Less(GameDifficulty.MaxSpawnDelayAt(200f), GameDifficulty.MaxSpawnDelayAt(0f));
    }

    [Test]
    public void Progress_IsClampedBetweenZeroAndOne()
    {
        Assert.AreEqual(0f, GameDifficulty.Progress(-5f));
        Assert.AreEqual(1f, GameDifficulty.Progress(1e6f));
    }
}
