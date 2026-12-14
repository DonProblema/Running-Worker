using System;
using System.Collections.Generic;
using NUnit.Framework;
using RunningWorker.Core;

namespace RunningWorker.Tests
{
    public sealed class SkinSelectionTests
    {
        private static readonly SkinInfo[] Skins =
        {
            new SkinInfo("worker", 0),
            new SkinInfo("skater", 1000),
            new SkinInfo("adventurer", 3000),
        };

        [Test]
        public void NoSavedSkin_StartsOnTheFirst()
        {
            var selection = new SkinSelection(Skins, 0, null);

            Assert.That(selection.Active, Is.Zero);
            Assert.That(selection.Browsed, Is.Zero);
        }

        [Test]
        public void SavedUnlockedSkin_IsRestored()
        {
            var selection = new SkinSelection(Skins, 1500, "skater");

            Assert.That(selection.ActiveSkin.Id, Is.EqualTo("skater"));
        }

        [TestCase("adventurer", 1500)]
        [TestCase("removed-skin", 9999)]
        public void SavedSkinThatIsLockedOrUnknown_FallsBackToTheFirst(string savedId, int bestScore)
        {
            var selection = new SkinSelection(Skins, bestScore, savedId);

            Assert.That(selection.Active, Is.Zero);
        }

        [Test]
        public void IsUnlocked_ComparesTheBestScoreWithTheRequirement()
        {
            var selection = new SkinSelection(Skins, 1000, null);

            Assert.That(selection.IsUnlocked(0), Is.True);
            Assert.That(selection.IsUnlocked(1), Is.True);
            Assert.That(selection.IsUnlocked(2), Is.False);
        }

        [Test]
        public void Browsing_ToAnUnlockedSkin_MakesItActive()
        {
            var selection = new SkinSelection(Skins, 1000, null);
            var changes = new List<string>();
            selection.ActiveChanged += skin => changes.Add(skin.Id);

            selection.Next();

            Assert.That(selection.ActiveSkin.Id, Is.EqualTo("skater"));
            Assert.That(changes, Is.EqualTo(new[] { "skater" }));
        }

        [Test]
        public void Browsing_ToALockedSkin_PreviewsItButKeepsTheActiveOne()
        {
            var selection = new SkinSelection(Skins, 1000, "skater");

            selection.Next();

            Assert.That(selection.BrowsedSkin.Id, Is.EqualTo("adventurer"));
            Assert.That(selection.IsBrowsedUnlocked, Is.False);
            Assert.That(selection.ActiveSkin.Id, Is.EqualTo("skater"));
        }

        [Test]
        public void Browsing_WrapsAroundBothWays()
        {
            var selection = new SkinSelection(Skins, 0, null);

            selection.Previous();
            Assert.That(selection.Browsed, Is.EqualTo(2));

            selection.Next();
            Assert.That(selection.Browsed, Is.Zero);
        }

        [Test]
        public void Commit_ReturnsThePickerToTheActiveSkin()
        {
            var selection = new SkinSelection(Skins, 0, null);
            selection.Next();

            selection.Commit();

            Assert.That(selection.Browsed, Is.EqualTo(selection.Active));
        }

        [Test]
        public void Constructor_RejectsInvalidCatalogs()
        {
            Assert.Throws<ArgumentException>(() => new SkinSelection(Array.Empty<SkinInfo>(), 0, null));
            Assert.Throws<ArgumentException>(() => new SkinSelection(new[] { new SkinInfo("locked", 10) }, 0, null));
            Assert.Throws<ArgumentException>(() => new SkinSelection(new[] { new SkinInfo("a", 0), new SkinInfo("a", 0) }, 0, null));
            Assert.Throws<ArgumentException>(() => new SkinInfo("", 0));
        }
    }
}
