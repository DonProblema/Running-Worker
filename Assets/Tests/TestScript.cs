using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using NUnit.Framework;

// Edit Mode tests (Window > General > Test Runner > EditMode).
public class TestScript
{
    [Test]
    public void Leaderboard_XmlRoundTrip_KeepsEntries()
    {
        var original = new XMLManager.Leaderboard
        {
            list = new List<HighScoreEntry>
            {
                new HighScoreEntry { name = "AAA", score = 12 },
                new HighScoreEntry { name = "BBB", score = 7 },
            }
        };

        string path = Path.Combine(Path.GetTempPath(), "rw_highscores_test.xml");
        try
        {
            var serializer = new XmlSerializer(typeof(XMLManager.Leaderboard));
            using (var stream = new FileStream(path, FileMode.Create))
            {
                serializer.Serialize(stream, original);
            }

            XMLManager.Leaderboard loaded;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read))
            {
                loaded = (XMLManager.Leaderboard)serializer.Deserialize(stream);
            }

            Assert.AreEqual(2, loaded.list.Count);
            Assert.AreEqual("AAA", loaded.list[0].name);
            Assert.AreEqual(12, loaded.list[0].score);
            Assert.AreEqual(7, loaded.list[1].score);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Test]
    public void Leaderboard_NewInstance_HasEmptyList()
    {
        var board = new XMLManager.Leaderboard();
        Assert.IsNotNull(board.list);
        Assert.AreEqual(0, board.list.Count);
    }
}
