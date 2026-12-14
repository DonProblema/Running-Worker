# Running Worker

An endless runner built with Unity 6, used as the game client for
[Liveforge](https://github.com/DonProblema/liveforge), my live-services backend.
It started as a [Unity Junior Programmer](https://learn.unity.com/pathway/junior-programmer) prototype
and is being rebuilt into a small, production-minded game.

![Running Worker](Running-Worker.jpg)

## Controls

| Action       | Keyboard   | Gamepad      | Touch          |
| ------------ | ---------- | ------------ | -------------- |
| Jump         | Space / Up | South button | Tap            |
| Pause/resume | Esc / P    | Start        |                |
| Restart      | R          | Start        | Restart button |

## How it plays

- **Lives.** You start with 3. Hitting a barrier costs one and makes you invulnerable for 1.5 s.
- **Score.** 1 point per meter run, plus 25 points per hamburger times a combo multiplier
  (up to x5) that grows with every hamburger collected and resets when you get hit.
- **Recovering lives.** 8 hamburgers in a row without getting hit restore one life, up to the maximum.
- **Difficulty.** Over two minutes the speed doubles, spawns come faster and new patterns,
  such as double barriers, unlock.
- **Best score.** Saved on the device.

All numbers are tunable in the Inspector, on the `GameManager` (`Tuning`) and the `ObstacleSpawner` (`Patterns`).

## Architecture

```
Assets/
├── Input/RunningWorker.inputactions   Input System actions (Gameplay map)
├── Scripts/                           RunningWorker assembly
│   ├── Core/        GameSession, GameRules, SpawnScheduler: engine-agnostic rules (unit tested)
│   ├── Game/        GameManager (owns and ticks the session), GameTuning, best score storage
│   ├── Player/      PlayerController (physics + input), PlayerFeedback (animation, FX, audio)
│   ├── World/       ScrollLeft, RepeatBackground, ObstacleSpawner, SpawnPattern
│   └── UI/          GameHud: panels per state and live score
└── Tests/EditMode/  NUnit tests for the core rules
```

- **State lives in one place.** `GameSession` holds the run state (`Menu → Playing ⇄ Paused → GameOver`),
  lives, score, combo and difficulty, and raises events. Time only advances through `Tick`, so the rules are
  tested without Unity. Components react to it instead of polling each other or using `GameObject.Find`.
- **Logic is split from presentation.** `PlayerController` reports what it touches (`ObstacleHit`, `Collected`)
  and the `GameManager` asks the session what it means (life lost, ignored while invulnerable, game over).
  `PlayerFeedback` turns the results into animation, blinking, particles and sound.
- **Per-body gravity.** The player's heavier gravity is applied to its own rigidbody, so `Physics.gravity`
  is never mutated and does not need resetting between runs.
- **Input System.** Keyboard, gamepad and touch share the same actions, ready for WebGL and mobile.

## Running it

1. Install Unity **6000.7** (Unity 6.7 LTS) with Web Build Support.
2. Open the project and the `Assets/Scenes/Prototype 3` scene, then press Play.
3. Run the tests from **Window → General → Test Runner → EditMode**.

## Roadmap

1. ~~Technical foundation: game states, Input System, tests~~
2. Gameplay
   - ~~Core loop: lives, distance score and combo, difficulty curve, spawn patterns, pause~~
   - Feel: music, sound variation, camera shake, HUD
3. Liveforge integration: guest sign-in, signed matches, live leaderboard, daily reward, store
4. Publishing: WebGL build, CI with GameCI, playable link
5. Art: replace course assets with CC0 assets

## Assets used

Third-party assets, their sources and licenses: [THIRD_PARTY_ASSETS.md](THIRD_PARTY_ASSETS.md).

## Author

[@DonProblema](https://github.com/DonProblema)
