using System.Collections.Generic;

/// <summary>
/// Pure logic for a top-N leaderboard (sorted, highest first).
/// Persistence is done by XMLManager; this class is unit tested.
/// </summary>
public static class HighScoreTable
{
    public const int DefaultCapacity = 10;

    /// <summary>True if <paramref name="score"/> would enter the table.</summary>
    public static bool Qualifies(List<HighScoreEntry> table, int score, int capacity = DefaultCapacity)
    {
        if (score <= 0) return false;
        if (table == null || table.Count < capacity) return true;
        return score > table[table.Count - 1].score;
    }

    /// <summary>
    /// Inserts the entry keeping the list sorted (descending) and trimmed to
    /// <paramref name="capacity"/>. Returns the 0-based rank, or -1 if it did not qualify.
    /// Equal scores keep the older entry first.
    /// </summary>
    public static int Insert(List<HighScoreEntry> table, HighScoreEntry entry, int capacity = DefaultCapacity)
    {
        if (table == null || entry == null || !Qualifies(table, entry.score, capacity))
        {
            return -1;
        }

        int index = 0;
        while (index < table.Count && table[index].score >= entry.score)
        {
            index++;
        }
        table.Insert(index, entry);

        if (table.Count > capacity)
        {
            table.RemoveRange(capacity, table.Count - capacity);
        }
        return index;
    }

    public static int Best(List<HighScoreEntry> table)
    {
        return (table == null || table.Count == 0) ? 0 : table[0].score;
    }
}
