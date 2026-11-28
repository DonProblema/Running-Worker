using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using UnityEngine;

public class XMLManager : MonoBehaviour
{
    public static XMLManager instance;
    public Leaderboard leaderboard = new Leaderboard();

    private string DirectoryPath => Path.Combine(Application.persistentDataPath, "HighScores");
    private string FilePath => Path.Combine(DirectoryPath, "highscores.xml");

    /// <summary>
    /// Returns the existing manager or creates one. The scene does not need
    /// to contain an XMLManager object; it survives scene reloads.
    /// </summary>
    public static XMLManager GetOrCreate()
    {
        if (instance == null)
        {
            instance = FindObjectOfType<XMLManager>();
        }
        if (instance == null)
        {
            instance = new GameObject("XMLManager").AddComponent<XMLManager>();
        }
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        if (!System.IO.Directory.Exists(DirectoryPath))
        {
            System.IO.Directory.CreateDirectory(DirectoryPath);
        }
    }

    public void SaveScores(List<HighScoreEntry> scoresToSave)
    {
        leaderboard.list = scoresToSave ?? new List<HighScoreEntry>();
        try
        {
            var serializer = new XmlSerializer(typeof(Leaderboard));
            // "using" guarantees the file handle is released even on errors
            // (before, an exception left the file locked).
            using (var stream = new FileStream(FilePath, FileMode.Create))
            {
                serializer.Serialize(stream, leaderboard);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not save high scores: " + e.Message);
        }
    }

    public List<HighScoreEntry> LoadScores()
    {
        if (leaderboard == null)
        {
            leaderboard = new Leaderboard();
        }

        if (File.Exists(FilePath))
        {
            try
            {
                var serializer = new XmlSerializer(typeof(Leaderboard));
                using (var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read))
                {
                    leaderboard = serializer.Deserialize(stream) as Leaderboard ?? new Leaderboard();
                }
            }
            catch (Exception e)
            {
                // A corrupted/edited file must not crash the game.
                Debug.LogWarning("Could not load high scores, starting empty: " + e.Message);
                leaderboard = new Leaderboard();
            }
        }

        return leaderboard.list;
    }

    [Serializable]
    public class Leaderboard
    {
        public List<HighScoreEntry> list = new List<HighScoreEntry>();
    }
}
