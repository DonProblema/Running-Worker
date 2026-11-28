using System.Collections.Generic;
using NUnit.Framework;

public class HighScoreTableTests
{
    private static HighScoreEntry E(int score, string name = "P")
    {
        return new HighScoreEntry { name = name, score = score };
    }

    [Test]
    public void Insert_KeepsDescendingOrder()
    {
        var table = new List<HighScoreEntry>();
        HighScoreTable.Insert(table, E(5));
        HighScoreTable.Insert(table, E(20));
        HighScoreTable.Insert(table, E(10));

        Assert.AreEqual(new[] { 20, 10, 5 }, table.ConvertAll(e => e.score).ToArray());
        Assert.AreEqual(20, HighScoreTable.Best(table));
    }

    [Test]
    public void Insert_ReturnsRank()
    {
        var table = new List<HighScoreEntry> { E(30), E(10) };
        Assert.AreEqual(1, HighScoreTable.Insert(table, E(20)));
        Assert.AreEqual(0, HighScoreTable.Insert(table, E(99)));
    }

    [Test]
    public void Insert_TrimsToCapacity_AndRejectsLowScores()
    {
        var table = new List<HighScoreEntry>();
        for (int i = 1; i <= 5; i++) HighScoreTable.Insert(table, E(i * 10), 3);

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual(new[] { 50, 40, 30 }, table.ConvertAll(e => e.score).ToArray());
        Assert.AreEqual(-1, HighScoreTable.Insert(table, E(5), 3));
        Assert.IsFalse(HighScoreTable.Qualifies(table, 30, 3));
    }

    [Test]
    public void Insert_EqualScore_KeepsOlderEntryFirst()
    {
        var table = new List<HighScoreEntry> { E(10, "old") };
        HighScoreTable.Insert(table, E(10, "new"));
        Assert.AreEqual("old", table[0].name);
        Assert.AreEqual("new", table[1].name);
    }

    [Test]
    public void ZeroOrNegativeScores_DoNotQualify()
    {
        var table = new List<HighScoreEntry>();
        Assert.AreEqual(-1, HighScoreTable.Insert(table, E(0)));
        Assert.AreEqual(0, table.Count);
        Assert.AreEqual(0, HighScoreTable.Best(table));
    }
}
