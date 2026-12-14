# Running Worker

An endless runner built with Unity 6, used as the game client for
[Liveforge](https://github.com/DonProblema/liveforge), my live-services backend.
It started as a [Unity Junior Programmer](https://learn.unity.com/pathway/junior-programmer) prototype
and is being rebuilt into a small, production-minded game.

![Running Worker](Running-Worker.jpg)

## Controls

| Action  | Keyboard        | Gamepad      | Touch        |
| ------- | --------------- | ------------ | ------------ |
| Jump    | Space / Up      | South button | Tap          |
| Restart | R               | Start        | Restart button |

## Architecture

```
Assets/
├── Input/RunningWorker.inputactions   Input System actions (Gameplay map)
├── Scripts/                           RunningWorker assembly
│   ├── Core/        GameSession, GameState: engine-agnostic run rules (unit tested)
│   ├── Game/        GameManager: owns the session, wires the player, restarts the scene
│   ├── Player/      PlayerController (physics + input), PlayerFeedback (animation, FX, audio)
│   ├── World/       ScrollLeft, RepeatBackground, ObstacleSpawner
│   └── UI/          GameHud: panels per state and live score
└── Tests/EditMode/  NUnit tests for the core rules
```

- **State lives in one place.** `GameSession` holds the run state (`Menu → Playing → GameOver`) and the score,
  and raises events. Components react to it instead of polling each other or using `GameObject.Find`.
- **Logic is split from presentation.** `PlayerController` only raises `Jumped`, `Landed`, `Crashed` and
  `Collected`; `PlayerFeedback` turns them into animation, particles and sound.
- **Per-body gravity.** The player's heavier gravity is applied to its own rigidbody, so `Physics.gravity`
  is never mutated and does not need resetting between runs.
- **Input System.** Keyboard, gamepad and touch share the same actions, ready for WebGL and mobile.

## Running it

1. Install Unity **6000.7** (Unity 6.7 LTS) with Web Build Support.
2. Open the project and the `Assets/Scenes/Prototype 3` scene, then press Play.
3. Run the tests from **Window → General → Test Runner → EditMode**.

## Roadmap

1. ~~Technical foundation: game states, Input System, tests~~
2. Gameplay: lives, distance score, difficulty curve, pause, audio and HUD polish
3. Liveforge integration: guest sign-in, signed matches, live leaderboard, daily reward, store
4. Publishing: WebGL build, CI with GameCI, playable link
5. Art: replace course assets with CC0 assets

## Assets used

Third-party assets, their sources and licenses: [THIRD_PARTY_ASSETS.md](THIRD_PARTY_ASSETS.md).

## Author

[@DonProblema](https://github.com/DonProblema)
