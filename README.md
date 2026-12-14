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
| Pause/resume | Esc / P    | Start        | Pause button   |
| Restart      | R          | Start        | Restart button |

## How it plays

- **Lives.** You start with 3. Hitting a barrier costs one and makes you invulnerable for 1.5 s.
- **Score.** 1 point per meter run, plus 25 points per hamburger times a combo multiplier
  (up to x5) that grows with every hamburger collected and resets when you get hit.
- **Recovering lives.** 8 hamburgers in a row without getting hit restore one life, up to the maximum.
- **Difficulty.** Over two minutes the speed doubles, spawns come faster and new patterns,
  such as double barriers, unlock.
- **Best score.** Saved on the device.
- **Feel.** Random 8-bit music track per run, varied jump and crash sounds, a pickup sound whose pitch
  climbs with the combo, a chime for extra lives, and a camera shake on hits.
- **Scenery.** Each run starts in a random theme (meadow, forest, autumn, desert) and moves to a different
  one every 400 m, with layered parallax backgrounds. Obstacles and food are picked at random from a few models.
- **Skins.** Pick the runner's look in the menu. Six skins, unlocked by reaching a best score; the choice is
  saved on the device. Locked skins are previewed as a silhouette with the score that unlocks them.

All numbers are tunable in the Inspector, on the `GameManager` (`Tuning`) and the `ObstacleSpawner` (`Patterns`).

## Architecture

```
Assets/
├── Input/RunningWorker.inputactions   Input System actions (Gameplay map)
├── Scripts/                           RunningWorker assembly
│   ├── Core/        GameSession, GameRules, SpawnScheduler, SkinSelection: engine-agnostic rules (unit tested)
│   ├── Game/        GameManager (owns and ticks the session), GameTuning, best score storage
│   ├── Player/      PlayerController (physics + input), PlayerFeedback (animation, FX, audio), PlayerSkin
│   ├── Skins/       CharacterSkin and SkinCatalog assets, saved choice
│   ├── World/       ScrollLeft, RepeatBackground, ObstacleSpawner, SpawnPattern, ParallaxLayer, ThemeController
│   ├── Audio/       GameAudio: music and run event sounds
│   ├── Effects/     CameraShake: trauma-based shake on hits
│   └── UI/          GameHud (panels per state), StatsView, LivesView, ComboView, SkinPicker
├── Characters/                        Runner animator controller and material
├── Skins/                             One asset per skin, the catalog, and the skins made for this game
├── Environment/                       Theme assets, parallax layers and the ground material
├── Prefabs/                           Obstacles and food, one prefab per model
├── ThirdParty/                        CC0 assets: Kenney models, sprites and sounds; Juhani Junkala music
└── Tests/EditMode/  NUnit tests for the core rules
tools/generate_assets.py               Generates the heart sprite, sound effects, original skins and parallax layers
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
  A tap on a HUD button never also triggers a jump.
- **Skins are data.** Each skin is a `CharacterSkin` asset (texture, unlock score, optional store item for
  Liveforge). All skins share one model and one material; the texture is swapped with a property block, so
  no material copies are made. Which skins are unlocked and what the picker shows is decided by `SkinSelection`.
- **Themes are data too.** An `EnvironmentTheme` asset holds two parallax layers and a ground color.
  `ThemeRotation` (pure C#, tested) picks the next theme; `ParallaxLayer` scrolls a row of tiles slower than
  the run and cross-fades between two decks of tiles when the theme changes.
- **Small views over one big HUD script.** Each HUD view listens to the session events it needs and only
  rebuilds text when a value changes. The canvas scales with the screen (1280×720 reference).

## Running it

1. Install Unity **6000.7** (Unity 6.7 LTS) with Web Build Support.
2. Open the project and the `Assets/Scenes/Game` scene, then press Play.
3. Run the tests from **Window → General → Test Runner → EditMode**.

## Roadmap

1. ~~Technical foundation: game states, Input System, tests~~
2. Gameplay
   - ~~Core loop: lives, distance score and combo, difficulty curve, spawn patterns, pause~~
   - ~~Feel: music, sound variation, camera shake, HUD~~
3. Liveforge integration: guest sign-in, signed matches, live leaderboard, daily reward, store
4. Publishing: WebGL build, CI with GameCI, playable link
5. Art: replace course assets with CC0 assets
   - ~~Character: animated Kenney runner, skins, particles and sounds~~
   - ~~World: obstacles, food, background themes and music~~

## Assets used

Third-party assets, their sources and licenses: [THIRD_PARTY_ASSETS.md](THIRD_PARTY_ASSETS.md).

## Author

[@DonProblema](https://github.com/DonProblema)
