# Space Shooter

A 2D arcade shoot 'em up built with Unity 6, playable in the browser (WebGL).

**[Play now](https://felixdoura.github.io/space-shooter)** · Part of [felixdoura.github.io](https://felixdoura.github.io)

## Gameplay

- Six handcrafted waves that loop with rising difficulty, ending in a boss fight against the Pirate King
- Seven enemy types: straight flyers, sine-wave wingmen, aimed shooters, zigzag fighters, heavy gunships, asteroids and the boss
- Weapon upgrades (single → double → triple → spread) and extra ships dropped by enemies
- Kill streaks build a score multiplier (up to x8); getting hit resets it and downgrades your weapon
- Local high score

## Controls

| Key | Action |
| --- | --- |
| WASD / Arrow keys | Move |
| Space / Left click | Shoot |
| P / Esc | Pause |
| Enter | Start / Restart |

## Architecture

```
Assets/Scripts/
├── Core/      GameManager (state machine), ScoreManager, ObjectPool + PooledObject,
│              AudioManager (procedural SFX), ScreenBounds, IDamageable/Team
├── Player/    PlayerController (movement, banking sprites, lives, i-frames)
├── Weapons/   WeaponController (fire modes), Bullet (team-based damage)
├── Enemies/   Enemy (movement patterns, aimed/spread shooting, drops),
│              WaveManager + WaveData (ScriptableObject waves)
├── Pickups/   PowerUp
├── UI/        UIManager (menu, HUD, boss bar, pause, game over)
├── VFX/       SpriteAnimator, AutoDespawn, CameraShake, StarfieldScroller (parallax)
└── Editor/    SpaceShooterSetup (one-click project setup and WebGL build)
```

Key decisions:

- **Object pooling** for every bullet, enemy, effect and pickup: no instantiation during gameplay.
- **Team-based damage** through the `IDamageable` interface instead of tags, so bullets, enemies and the player stay decoupled.
- **Waves as ScriptableObjects** (`Assets/Waves`): enemy groups, counts, timing and spawn patterns are tuned in the Inspector.
- **Event-driven UI**: managers expose UnityEvents and the UI only listens.
- **Procedural audio**: sound effects are synthesized at startup, so the build ships with no audio files.
- **Editor tooling**: `Space Shooter → 1. Setup game` rebuilds sprite import settings, prefabs, waves, scene and UI from code; `Space Shooter → 2. Build WebGL` produces a GitHub Pages ready build.

## Local setup

1. Open the project with Unity 6 (6000.0 LTS) and the WebGL Build Support module.
2. Run `Space Shooter → 1. Setup game` once (only needed if prefabs or the scene are missing).
3. Open `Assets/Scenes/Main.unity` and press Play.

## Credits

Pixel art from a free space shooter asset pack. Code by Felix Doura.
