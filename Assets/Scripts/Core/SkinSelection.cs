using System;
using System.Collections.Generic;

namespace RunningWorker.Core
{
    /// <summary>What the selection logic needs to know about a skin.</summary>
    public readonly struct SkinInfo
    {
        public SkinInfo(string id, int requiredBestScore)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A skin needs an id.", nameof(id));
            }

            Id = id;
            RequiredBestScore = Math.Max(0, requiredBestScore);
        }

        public string Id { get; }

        /// <summary>Best score needed to unlock the skin; 0 means always available.</summary>
        public int RequiredBestScore { get; }
    }

    /// <summary>
    /// Browsing and choosing skins. The player can browse every skin, including locked ones as a preview,
    /// but only an unlocked skin becomes the <see cref="Active"/> one, which is what is saved and played.
    /// </summary>
    public sealed class SkinSelection
    {
        private readonly IReadOnlyList<SkinInfo> skins;
        private readonly int bestScore;

        /// <param name="skins">Skins in display order; the first one must be unlocked from the start.</param>
        /// <param name="bestScore">The player's best score, which unlocks skins.</param>
        /// <param name="savedId">The id saved last time, if any. Ignored if unknown or locked.</param>
        public SkinSelection(IReadOnlyList<SkinInfo> skins, int bestScore, string savedId)
        {
            if (skins == null || skins.Count == 0)
            {
                throw new ArgumentException("At least one skin is required.", nameof(skins));
            }

            if (skins[0].RequiredBestScore > 0)
            {
                throw new ArgumentException("The first skin must be unlocked from the start.", nameof(skins));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SkinInfo skin in skins)
            {
                if (!ids.Add(skin.Id))
                {
                    throw new ArgumentException($"Duplicate skin id '{skin.Id}'.", nameof(skins));
                }
            }

            this.skins = skins;
            this.bestScore = Math.Max(0, bestScore);

            int saved = IndexOf(savedId);
            Active = saved >= 0 && IsUnlocked(saved) ? saved : 0;
            Browsed = Active;
        }

        /// <summary>Index of the skin that is played and saved.</summary>
        public int Active { get; private set; }

        /// <summary>Index of the skin shown in the picker; it may be locked.</summary>
        public int Browsed { get; private set; }

        public int Count => skins.Count;

        public SkinInfo ActiveSkin => skins[Active];

        public SkinInfo BrowsedSkin => skins[Browsed];

        public bool IsBrowsedUnlocked => IsUnlocked(Browsed);

        /// <summary>Raised when <see cref="Active"/> changes, with the new active skin.</summary>
        public event Action<SkinInfo> ActiveChanged;

        public bool IsUnlocked(int index) => bestScore >= skins[index].RequiredBestScore;

        public void Next() => Browse((Browsed + 1) % skins.Count);

        public void Previous() => Browse((Browsed - 1 + skins.Count) % skins.Count);

        /// <summary>Stops browsing: the picker goes back to the active skin.</summary>
        public void Commit() => Browsed = Active;

        private void Browse(int index)
        {
            Browsed = index;
            if (IsUnlocked(index) && index != Active)
            {
                Active = index;
                ActiveChanged?.Invoke(skins[index]);
            }
        }

        private int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return -1;
            }

            for (int i = 0; i < skins.Count; i++)
            {
                if (skins[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
