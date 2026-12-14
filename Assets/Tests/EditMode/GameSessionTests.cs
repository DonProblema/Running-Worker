using System;
using System.Collections.Generic;
using NUnit.Framework;
using RunningWorker.Core;

namespace RunningWorker.Tests
{
    public sealed class GameSessionTests
    {
        private static GameRules Rules() => new GameRules
        {
            MaxLives = 3,
            FoodPerLife = 4,
            InvulnerabilitySeconds = 1.5f,
            PointsPerMeter = 1f,
            FoodPoints = 10,
            MaxComboMultiplier = 3,
            StartSpeed = 10f,
            MaxSpeed = 30f,
            DifficultyRampSeconds = 100f,
        };

        private static GameSession Playing(GameRules rules = null, int bestScore = 0)
        {
            var session = new GameSession(rules ?? Rules(), bestScore);
            session.Start();
            return session;
        }

        [Test]
        public void NewSession_StartsInMenuWithFullLivesAndZeroScore()
        {
            var session = new GameSession(Rules());

            Assert.That(session.State, Is.EqualTo(GameState.Menu));
            Assert.That(session.Lives, Is.EqualTo(3));
            Assert.That(session.Score, Is.Zero);
            Assert.That(session.ComboMultiplier, Is.EqualTo(1));
            Assert.That(session.Speed, Is.EqualTo(10f));
        }

        [Test]
        public void Constructor_RejectsInvalidRulesAndNegativeBest()
        {
            Assert.Throws<ArgumentException>(() => new GameSession(new GameRules { MaxLives = 0 }));
            Assert.Throws<ArgumentException>(() => new GameSession(new GameRules { StartSpeed = 10f, MaxSpeed = 5f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameSession(Rules(), -1));
        }

        [Test]
        public void Start_FromMenu_EntersPlayingOnlyOnce()
        {
            var session = new GameSession(Rules());
            var states = new List<GameState>();
            session.StateChanged += states.Add;

            Assert.That(session.Start(), Is.True);
            Assert.That(session.Start(), Is.False);
            Assert.That(states, Is.EqualTo(new[] { GameState.Playing }));
        }

        [Test]
        public void PauseAndResume_ToggleBetweenPlayingAndPaused()
        {
            GameSession session = Playing();

            Assert.That(session.TogglePause(), Is.True);
            Assert.That(session.State, Is.EqualTo(GameState.Paused));
            Assert.That(session.TogglePause(), Is.True);
            Assert.That(session.State, Is.EqualTo(GameState.Playing));
        }

        [Test]
        public void Pause_OutsideOfRun_IsRejected()
        {
            var session = new GameSession(Rules());

            Assert.That(session.TogglePause(), Is.False);
            Assert.That(session.State, Is.EqualTo(GameState.Menu));
        }

        [Test]
        public void Tick_WhilePlaying_AdvancesDistanceAndScore()
        {
            GameRules rules = Rules();
            rules.MaxSpeed = rules.StartSpeed;
            GameSession session = Playing(rules);
            var scores = new List<int>();
            session.ScoreChanged += scores.Add;

            session.Tick(0.5f);
            session.Tick(0.5f);

            Assert.That(session.ElapsedTime, Is.EqualTo(1f).Within(1e-5));
            Assert.That(session.Distance, Is.EqualTo(10f).Within(1e-3));
            Assert.That(session.Score, Is.EqualTo(10));
            Assert.That(scores, Is.EqualTo(new[] { 5, 10 }));
        }

        [Test]
        public void Tick_DuringRamp_IntegratesDistanceIndependentlyOfFrameRate()
        {
            GameSession coarse = Playing();
            GameSession fine = Playing();

            coarse.Tick(10f);
            for (int i = 0; i < 600; i++)
            {
                fine.Tick(10f / 600f);
            }

            // Speed goes from 10 to 12 m/s over 10 s: 110 m.
            Assert.That(coarse.Distance, Is.EqualTo(110f).Within(1e-3));
            Assert.That(fine.Distance, Is.EqualTo(110f).Within(1e-2));
        }

        [Test]
        public void Tick_WhilePausedOrInMenu_DoesNothing()
        {
            var session = new GameSession(Rules());
            session.Tick(1f);
            session.Start();
            session.Pause();
            session.Tick(1f);

            Assert.That(session.ElapsedTime, Is.Zero);
            Assert.That(session.Distance, Is.Zero);
        }

        [Test]
        public void Tick_NegativeDelta_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Playing().Tick(-0.1f));
        }

        [Test]
        public void Speed_RampsWithDifficultyAndCapsAtMax()
        {
            GameSession session = Playing();

            session.Tick(50f);
            Assert.That(session.Difficulty, Is.EqualTo(0.5f).Within(1e-5));
            Assert.That(session.Speed, Is.EqualTo(20f).Within(1e-4));

            session.Tick(500f);
            Assert.That(session.Difficulty, Is.EqualTo(1f));
            Assert.That(session.Speed, Is.EqualTo(30f));
        }

        [Test]
        public void CollectFood_AppliesAndCapsComboMultiplier()
        {
            GameSession session = Playing();

            int[] points = { session.CollectFood(), session.CollectFood(), session.CollectFood(), session.CollectFood() };

            Assert.That(points, Is.EqualTo(new[] { 10, 20, 30, 30 }));
            Assert.That(session.Score, Is.EqualTo(90));
            Assert.That(session.ComboMultiplier, Is.EqualTo(3));
        }

        [Test]
        public void CollectFood_OutsideOfRun_AwardsNothing()
        {
            var session = new GameSession(Rules());

            Assert.That(session.CollectFood(), Is.Zero);
            Assert.That(session.Score, Is.Zero);
        }

        [Test]
        public void CollectFood_AtFullLives_DoesNotBankProgress()
        {
            GameSession session = Playing();

            session.CollectFood();
            session.CollectFood();

            Assert.That(session.FoodTowardsLife, Is.Zero);
            Assert.That(session.Lives, Is.EqualTo(3));
        }

        [Test]
        public void CollectFood_EnoughInARow_RestoresOneLife()
        {
            GameSession session = Playing();
            session.RegisterHit();
            var lives = new List<int>();
            session.LivesChanged += lives.Add;

            for (int i = 0; i < 4; i++)
            {
                session.CollectFood();
            }

            Assert.That(session.Lives, Is.EqualTo(3));
            Assert.That(session.FoodTowardsLife, Is.Zero);
            Assert.That(lives, Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void RegisterHit_LosesLifeAndResetsComboAndLifeProgress()
        {
            GameSession session = Playing();
            session.RegisterHit();
            session.Tick(2f);
            session.CollectFood();
            session.CollectFood();

            HitResult result = session.RegisterHit();

            Assert.That(result, Is.EqualTo(HitResult.LifeLost));
            Assert.That(session.Lives, Is.EqualTo(1));
            Assert.That(session.ComboMultiplier, Is.EqualTo(1));
            Assert.That(session.FoodTowardsLife, Is.Zero);
            Assert.That(session.IsInvulnerable, Is.True);
        }

        [Test]
        public void RegisterHit_WhileInvulnerable_IsIgnoredUntilItWearsOff()
        {
            GameSession session = Playing();
            session.RegisterHit();

            session.Tick(1f);
            Assert.That(session.RegisterHit(), Is.EqualTo(HitResult.Ignored));
            Assert.That(session.Lives, Is.EqualTo(2));

            session.Tick(0.5f);
            Assert.That(session.IsInvulnerable, Is.False);
            Assert.That(session.RegisterHit(), Is.EqualTo(HitResult.LifeLost));
        }

        [Test]
        public void RegisterHit_OnLastLife_EndsTheRun()
        {
            GameSession session = Playing(new GameRules { MaxLives = 1 });
            var hits = new List<HitResult>();
            session.Hit += hits.Add;

            HitResult result = session.RegisterHit();

            Assert.That(result, Is.EqualTo(HitResult.GameOver));
            Assert.That(session.State, Is.EqualTo(GameState.GameOver));
            Assert.That(session.Lives, Is.Zero);
            Assert.That(hits, Is.EqualTo(new[] { HitResult.GameOver }));
        }

        [Test]
        public void RegisterHit_OutsideOfRun_IsIgnored()
        {
            var session = new GameSession(Rules());

            Assert.That(session.RegisterHit(), Is.EqualTo(HitResult.Ignored));
            Assert.That(session.Lives, Is.EqualTo(3));
        }

        [Test]
        public void End_AboveBest_RecordsNewBest()
        {
            GameSession session = Playing(bestScore: 5);
            session.Tick(1f);

            session.End();

            Assert.That(session.BestScore, Is.EqualTo(10));
            Assert.That(session.IsNewBest, Is.True);
        }

        [Test]
        public void End_BelowBest_KeepsBest()
        {
            GameSession session = Playing(bestScore: 500);
            session.Tick(1f);

            session.End();

            Assert.That(session.BestScore, Is.EqualTo(500));
            Assert.That(session.IsNewBest, Is.False);
        }

        [Test]
        public void End_WhenNotInRun_IsRejected()
        {
            var session = new GameSession(Rules());
            Assert.That(session.End(), Is.False);

            session.Start();
            session.Pause();
            Assert.That(session.End(), Is.True);
            Assert.That(session.End(), Is.False);
        }
    }
}
