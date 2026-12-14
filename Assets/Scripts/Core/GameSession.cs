using System;

namespace RunningWorker.Core
{
    /// <summary>
    /// Engine-agnostic state of a single run: lifecycle, lives, distance, score, combo and difficulty.
    /// Time only advances through <see cref="Tick"/>, so the rules can be unit tested without Unity.
    /// </summary>
    public sealed class GameSession
    {
        private readonly GameRules rules;
        private int foodScore;
        private float invulnerabilityRemaining;

        public GameSession(GameRules rules = null, int bestScore = 0)
        {
            this.rules = rules ?? new GameRules();
            this.rules.Validate();

            if (bestScore < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bestScore), bestScore, "Best score must not be negative.");
            }

            BestScore = bestScore;
            Lives = this.rules.MaxLives;
        }

        public GameRules Rules => rules;

        public GameState State { get; private set; } = GameState.Menu;

        public bool IsPlaying => State == GameState.Playing;

        /// <summary>Seconds played in this run, excluding pauses.</summary>
        public float ElapsedTime { get; private set; }

        /// <summary>Meters travelled in this run.</summary>
        public float Distance { get; private set; }

        /// <summary>Progress of the difficulty ramp, from 0 (start) to 1 (hardest).</summary>
        public float Difficulty => MathUtil.Clamp01(ElapsedTime / rules.DifficultyRampSeconds);

        /// <summary>Current scroll speed in meters per second.</summary>
        public float Speed => MathUtil.Lerp(rules.StartSpeed, rules.MaxSpeed, Difficulty);

        public int Score { get; private set; }

        public int BestScore { get; private set; }

        /// <summary>Whether this run beat the previous best score.</summary>
        public bool IsNewBest { get; private set; }

        public int Lives { get; private set; }

        public int MaxLives => rules.MaxLives;

        /// <summary>Food collected in a row towards the next life. Always 0 at full lives.</summary>
        public int FoodTowardsLife { get; private set; }

        public int FoodPerLife => rules.FoodPerLife;

        /// <summary>Multiplier applied to the next food collected.</summary>
        public int ComboMultiplier { get; private set; } = 1;

        public bool IsInvulnerable => invulnerabilityRemaining > 0f;

        public event Action<GameState> StateChanged;

        public event Action<int> ScoreChanged;

        public event Action<int> LivesChanged;

        /// <summary>Raised with the points awarded when food is collected.</summary>
        public event Action<int> FoodCollected;

        /// <summary>Raised when the player touches an obstacle while a run is active.</summary>
        public event Action<HitResult> Hit;

        /// <summary>Starts a run. Only valid from the menu.</summary>
        public bool Start()
        {
            if (State != GameState.Menu)
            {
                return false;
            }

            SetState(GameState.Playing);
            return true;
        }

        public bool Pause()
        {
            if (State != GameState.Playing)
            {
                return false;
            }

            SetState(GameState.Paused);
            return true;
        }

        public bool Resume()
        {
            if (State != GameState.Paused)
            {
                return false;
            }

            SetState(GameState.Playing);
            return true;
        }

        public bool TogglePause() => Pause() || Resume();

        /// <summary>Ends the current run, even with lives left.</summary>
        public bool End()
        {
            if (State != GameState.Playing && State != GameState.Paused)
            {
                return false;
            }

            if (Score > BestScore)
            {
                BestScore = Score;
                IsNewBest = true;
            }

            SetState(GameState.GameOver);
            return true;
        }

        /// <summary>Advances the run by <paramref name="deltaTime"/> seconds. Ignored unless playing.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime < 0f || float.IsNaN(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "Delta time must not be negative.");
            }

            if (!IsPlaying || deltaTime == 0f)
            {
                return;
            }

            // Trapezoid rule: exact while the speed ramps linearly, so distance does not depend on frame rate.
            float speedBefore = Speed;
            ElapsedTime += deltaTime;
            Distance += (speedBefore + Speed) * 0.5f * deltaTime;
            invulnerabilityRemaining = Math.Max(0f, invulnerabilityRemaining - deltaTime);
            UpdateScore();
        }

        /// <summary>Scores a collected food and progresses towards an extra life.</summary>
        /// <returns>The points awarded, or 0 outside of a run.</returns>
        public int CollectFood()
        {
            if (!IsPlaying)
            {
                return 0;
            }

            int points = rules.FoodPoints * ComboMultiplier;
            foodScore += points;
            ComboMultiplier = Math.Min(ComboMultiplier + 1, rules.MaxComboMultiplier);

            if (Lives < rules.MaxLives)
            {
                FoodTowardsLife++;
                if (FoodTowardsLife >= rules.FoodPerLife)
                {
                    FoodTowardsLife = 0;
                    SetLives(Lives + 1);
                }
            }

            UpdateScore();
            FoodCollected?.Invoke(points);
            return points;
        }

        /// <summary>Registers the player touching an obstacle.</summary>
        public HitResult RegisterHit()
        {
            if (!IsPlaying || IsInvulnerable)
            {
                return HitResult.Ignored;
            }

            ComboMultiplier = 1;
            FoodTowardsLife = 0;
            SetLives(Lives - 1);

            HitResult result;
            if (Lives == 0)
            {
                result = HitResult.GameOver;
                Hit?.Invoke(result);
                End();
            }
            else
            {
                result = HitResult.LifeLost;
                invulnerabilityRemaining = rules.InvulnerabilitySeconds;
                Hit?.Invoke(result);
            }

            return result;
        }

        private void UpdateScore()
        {
            int score = (int)(Distance * rules.PointsPerMeter) + foodScore;
            if (score == Score)
            {
                return;
            }

            Score = score;
            ScoreChanged?.Invoke(score);
        }

        private void SetLives(int lives)
        {
            Lives = lives;
            LivesChanged?.Invoke(lives);
        }

        private void SetState(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
