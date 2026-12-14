using System;
using System.Collections.Generic;
using NUnit.Framework;
using RunningWorker.Core;

namespace RunningWorker.Tests
{
    public sealed class GameSessionTests
    {
        [Test]
        public void NewSession_StartsInMenuWithZeroScore()
        {
            var session = new GameSession();

            Assert.That(session.State, Is.EqualTo(GameState.Menu));
            Assert.That(session.Score, Is.Zero);
            Assert.That(session.IsPlaying, Is.False);
        }

        [Test]
        public void Start_FromMenu_EntersPlayingAndRaisesStateChanged()
        {
            var session = new GameSession();
            var states = new List<GameState>();
            session.StateChanged += states.Add;

            bool started = session.Start();

            Assert.That(started, Is.True);
            Assert.That(session.State, Is.EqualTo(GameState.Playing));
            Assert.That(states, Is.EqualTo(new[] { GameState.Playing }));
        }

        [Test]
        public void Start_WhenNotInMenu_IsRejected()
        {
            var session = new GameSession();
            session.Start();

            Assert.That(session.Start(), Is.False);

            session.End();

            Assert.That(session.Start(), Is.False);
            Assert.That(session.State, Is.EqualTo(GameState.GameOver));
        }

        [Test]
        public void AddScore_WhilePlaying_AccumulatesAndRaisesScoreChanged()
        {
            var session = new GameSession();
            var scores = new List<int>();
            session.ScoreChanged += scores.Add;
            session.Start();

            session.AddScore(1);
            session.AddScore(3);

            Assert.That(session.Score, Is.EqualTo(4));
            Assert.That(scores, Is.EqualTo(new[] { 1, 4 }));
        }

        [TestCase(GameState.Menu)]
        [TestCase(GameState.GameOver)]
        public void AddScore_OutsideOfRun_IsIgnored(GameState state)
        {
            var session = new GameSession();
            if (state == GameState.GameOver)
            {
                session.Start();
                session.AddScore(2);
                session.End();
            }

            int before = session.Score;
            session.AddScore(5);

            Assert.That(session.Score, Is.EqualTo(before));
        }

        [Test]
        public void AddScore_Zero_DoesNotRaiseScoreChanged()
        {
            var session = new GameSession();
            session.Start();
            var raised = false;
            session.ScoreChanged += _ => raised = true;

            session.AddScore(0);

            Assert.That(raised, Is.False);
        }

        [Test]
        public void AddScore_Negative_Throws()
        {
            var session = new GameSession();
            session.Start();

            Assert.Throws<ArgumentOutOfRangeException>(() => session.AddScore(-1));
        }

        [Test]
        public void End_WhilePlaying_EntersGameOverAndKeepsScore()
        {
            var session = new GameSession();
            session.Start();
            session.AddScore(7);

            bool ended = session.End();

            Assert.That(ended, Is.True);
            Assert.That(session.State, Is.EqualTo(GameState.GameOver));
            Assert.That(session.Score, Is.EqualTo(7));
        }

        [Test]
        public void End_WhenNotPlaying_IsRejectedAndRaisesNothing()
        {
            var session = new GameSession();
            var raised = false;
            session.StateChanged += _ => raised = true;

            Assert.That(session.End(), Is.False);
            Assert.That(raised, Is.False);

            session.Start();
            session.End();
            raised = false;

            Assert.That(session.End(), Is.False);
            Assert.That(raised, Is.False);
        }
    }
}
