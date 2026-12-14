using System;

namespace RunningWorker.Core
{
    /// <summary>
    /// Engine-agnostic state of a single run: lifecycle and score.
    /// Kept free of UnityEngine so the rules can be unit tested in isolation.
    /// </summary>
    public sealed class GameSession
    {
        public GameState State { get; private set; } = GameState.Menu;

        public int Score { get; private set; }

        public bool IsPlaying => State == GameState.Playing;

        /// <summary>Raised after <see cref="State"/> changes.</summary>
        public event Action<GameState> StateChanged;

        /// <summary>Raised after <see cref="Score"/> changes.</summary>
        public event Action<int> ScoreChanged;

        /// <summary>Starts a run. Only valid from the menu.</summary>
        /// <returns><c>true</c> if the run started.</returns>
        public bool Start()
        {
            if (State != GameState.Menu)
            {
                return false;
            }

            SetScore(0);
            SetState(GameState.Playing);
            return true;
        }

        /// <summary>Adds points to the current run. Ignored outside of a run.</summary>
        public void AddScore(int points)
        {
            if (points < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, "Points must be non-negative.");
            }

            if (!IsPlaying || points == 0)
            {
                return;
            }

            SetScore(Score + points);
        }

        /// <summary>Ends the current run. Only valid while playing.</summary>
        /// <returns><c>true</c> if the run ended.</returns>
        public bool End()
        {
            if (!IsPlaying)
            {
                return false;
            }

            SetState(GameState.GameOver);
            return true;
        }

        private void SetState(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }

        private void SetScore(int score)
        {
            if (Score == score)
            {
                return;
            }

            Score = score;
            ScoreChanged?.Invoke(score);
        }
    }
}
