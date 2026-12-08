# Simple Platformer

This is my 2D mobile platform game made in Unity 6. I started it for my midterm and continued working on it for Assignment 8–9.

## About the game

The player runs, jumps, collects coins, and avoids spikes and enemies. You need to collect all coins to open the portal. There are two normal levels and a final boss level. In the store the game is called **Pixel Portal Run**.

## Screens and controls

- **Main Menu:** level select, Music/SFX volume, reset progress, language (ҚАЗ/РУС/ENG), privacy policy, Quit.
- **Game HUD:** coins, HP, joystick, Jump and Pause. The boss level also uses Fire.
- **Pause Menu:** Resume, Restart and Main Menu.
- **Mobile controls:** on-screen joystick and buttons.

## Levels

- `MainMenu` — start screen.
- `Level1` — coins, platforms and spikes.
- `Level2` — coins, a moving platform and an enemy.
- `BossLevel` — fight the boss.
- `WinScreen` — shown after winning.

## How to open the project

1. Open the project folder in Unity Hub.
2. Use Unity Editor **6000.6.5f1** (Unity 6).
3. Open `Assets/Scenes/MainMenu.unity`.
4. Press Play to start the game.

The project uses Unity Input System and TextMesh Pro. Do not upload the Unity `Library` folder to GitHub.

## Assignment 8–9

For this assignment, I added a mobile main menu, Pause / Resume / Restart / Main Menu controls, and UI layout changes. I tested the Level1 HUD in Device Simulator on a 16:9 phone, a phone with a notch, and a 4:3 tablet. I also used GitHub commits and a feature branch with a merged pull request.

The Game Design Document (GDD), UI screenshots and demo video are submitted in Canvas.

## Next steps

I want to improve the enemy, add simple saving, and polish the sounds and effects. I am keeping the game small and easy to play.

## Sounds and music

All sounds and both music tracks are **own work**. They are generated from simple waves (square, triangle, noise) by `Tools/make_sounds.py` in this repository. No sounds from the internet. Run `python3 Tools/make_sounds.py` to make them again.

| File | What | Source, license |
|---|---|---|
| `Jump.wav` | player jump, rising blip | own work (Tools/make_sounds.py) |
| `Hurt.wav` | player takes damage | own work |
| `EnemyHit1-3.wav` | enemy / boss is hit, 3 versions | own work |
| `CoinPickup.wav` | coin pickup, two-note chime | own work |
| `Shoot.wav` | player shot | own work |
| `WindUp.wav` | enemy wind-up before an attack | own work |
| `Death.wav` | player death | own work |
| `Click.wav` | UI button click | own work |
| `Win.wav` | level complete | own work |
| `Lose.wav` | player died / time is up | own work |
| `MenuMusic.wav` | menu music, calm loop, 84 BPM | own work |
| `LevelMusic.wav` | level music, faster loop, 140 BPM | own work |

## Assignment 12 — Sound Pass

- `AudioManager` (Assets/Resources) plays every sound through the `GameMix` mixer: groups Master, Music (child Tracks), SFX, UI.
- Menu and level music switch with a 1 s crossfade; Retry does not restart the music.
- Music and SFX sliders in the main menu, in decibels (Log10 × 20), saved in `save.json`.
- Pause: the Paused snapshot makes the music quieter and muffled (Lowpass 800 Hz).
- Variation: random pitch 0.92–1.08 on effects, 3 versions of the hit sound.

## Assignment 13 — Juice Pass

- Render pipeline: URP with the 2D Renderer. Global Volume in Level1, Level2 and BossLevel: Bloom, Color Adjustments, Vignette.
- Particles on 7 events: enemy/boss hit, enemy death, player death, coin, heart, landing dust, level complete (`Assets/Effects`).
- Shader Graph: `Dissolve` (material `EnemyDissolve`) burns enemies and the boss on death.
- Screen shake and 0.05 s hit stop (time always comes back, pause is safe).
- The FPS label at the top of the screen is a button: FX ON / OFF for before/after.

## Assignment 14–15 — Release Sprint

- **Ads (Google AdMob, test units only):** consent (UMP) first; banner only in menus; interstitial only between levels, at most once per 3 minutes; rewarded "+1 life" on the death screen, given only when the ad is watched to the end.
- **Privacy policy:** https://yelnurstt.github.io/SimplePlatformer/privacy.html (Privacy button in the main menu).
- **Performance:** object pooling for bullets and particle effects (`Pool`), counter "pool: new · reused" under the FPS label.
- **Languages:** Қазақша, Русский, English (buttons in the top-right corner of the menu); the choice is saved.
- **Store page:** `docs/store/` — icon 512×512, feature graphic 1024×500, texts in three languages (https://yelnurstt.github.io/SimplePlatformer/store/).
- **Polish:** Level 1 and the boss level are now side-scrolling runs, new ground art and decorations, portal pull-in animation, magic flash when shooting, restyled main menu.
- **Tools:** `Tools/make_levels.py`, `Tools/make_art.py`, `Tools/make_store_art.py` (own art and level layouts).

