<div align="center">

# LAST STAND

**A cinematic survival-horror FPS prototype built in Unity URP.**

![LAST STAND thumbnail](docs/screenshots/thumbnail.png)

[![Download Windows Build](https://img.shields.io/badge/Download-Windows%20ZIP-brightgreen?style=for-the-badge&logo=github)](https://github.com/naimasultana553-sys/LAST_STAND/releases/latest/download/LAST_STAND-Windows-v1.1.0.zip)
[![Release Notes](https://img.shields.io/badge/View-Release%20Notes-blue?style=for-the-badge&logo=github)](https://github.com/naimasultana553-sys/LAST_STAND/releases/latest)

[Unity 6000.0.0f1] · [URP 17.0.3] · [C#] · [Windows 64-bit]

</div>

> **My first Unity project.** This repository is a learning/portfolio project and will be updated slowly as I improve the gameplay, visuals, animation and deployment.

---

## About the project

**LAST STAND** is a first-person survival-horror game set in an abandoned warehouse after a failed attempt to reach safety. The player begins on a moonlit approach road, enters an old mansion, and then fights through three escalating waves of infected.

The aim of the project was to build a complete playable game loop rather than only a visual scene: movement and camera, weapon handling, enemy AI, waves, pickups, HUD, menus, pause/settings, win/lose states and restart flow.

This is an AI-assisted learning prototype that I expanded, tested and customised into a playable portfolio project. All current models, textures and sounds are procedural placeholders generated inside Unity; they are intentionally structured so they can be replaced with polished FBX/GLB assets, scanned textures and authored audio later.

**Latest update (v1.1.0):** Adds an optional **Mansion Search** chapter after `SURVIVOR`. The original three-wave warehouse game is unchanged; choosing **CONTINUE** unlocks a darker multi-room chapter with a cellar, upper floor and garage, walk-through doors, a key/fuse/car-key hunt, infected followers and an `ESCAPED` ending.

---

## Download and play

You do not need Unity installed to play the current build.

1. Click the green **Download Windows ZIP** button above, or go to the [latest release](https://github.com/naimasultana553-sys/LAST_STAND/releases/latest).
2. Download `LAST_STAND-Windows-v1.1.0.zip`.
3. Extract the ZIP into any folder.
4. Open `LAST_STAND.exe`.
5. Click **START** and play with keyboard and mouse.

If Windows SmartScreen appears, choose **More info → Run anyway**. The build is not code-signed because this is a personal portfolio project.

---

## Gameplay

### Flow

1. **Main Menu** — click **START** to begin.
2. **Moonlit Approach** — walk up the muddy road toward the mansion.
3. **Mansion Entrance** — press **E** at the large wooden door, wait for the slow creak, then walk through. No teleport is used.
4. **Warehouse Fight** — survive three waves of infected.
5. **Results** — **SURVIVOR** or **GAME OVER**, with kills, waves and time, plus restart/title options.
6. **Optional Chapter** — on `SURVIVOR`, click **CONTINUE** to enter **Mansion Search**: clear ten infected, take the rusty cellar key, find the fuse, climb to the upper floor, take the car key, cross the garage and escape.

The original warehouse loop is untouched; the chapter is only reachable through the `CONTINUE` button.

**SKIP** on the approach HUD jumps directly into the warehouse fight.

### Waves

| Wave | Infected | Behaviour |
|---|---:|---|
| 1 | 3 | Slow shamblers to teach aiming and movement |
| 2 | 5 | Faster infected with more pressure |
| 3 | 10 | Aggressive mixed variants: regular, fast, heavy and female |

### Controls

| Input | Action |
|---|---|
| `W A S D` | Move |
| `Shift` | Sprint |
| `C` / `Ctrl` | Crouch |
| `Mouse` | Look |
| `Left Click` | Fire |
| `Right Click` | Aim |
| `R` | Reload |
| `G` | Grenade |
| `F` | Toggle handheld torch |
| `E` | Open mansion door / take chapter item / unlock chapter door / start car |
| `Esc` / `P` | Pause |
| Square HUD button | Pause |
| `SKIP` button | Skip approach |

---

## Screenshots

Screenshots are captured from the built scene and lightly colour-graded for readability in this dark horror setting.

### Title / home screen

![Home screen](docs/screenshots/01-home-screen.png)

### Warehouse combat HUD

![Warehouse combat](docs/screenshots/02-warehouse-combat.png)

### Infected variants

![Zombie variants](docs/screenshots/03-zombie-variants.png)

### Moonlit mansion approach

![Mansion approach](docs/screenshots/04-mansion-approach.png)

### Door interaction

![Mansion door](docs/screenshots/05-mansion-door.png)

### Pause panel

![Pause panel](docs/screenshots/06-pause-panel.png)

### Settings panel

![Settings panel](docs/screenshots/07-settings-panel.png)

### Survivor results panel

![Results panel](docs/screenshots/08-results-panel.png)

### Optional Mansion Search chapter

![Mansion Search chapter](docs/screenshots/09-mansion-chapter.png)

---

## Features

- First-person movement, sprint, crouch, mouse look and handheld torch
- Rifle combat with aim-down-sights, reload, grenades, ammo count and hit feedback
- Health, damage vignette, blood effects, pickups and death state
- Wave-based enemy spawner with escalating difficulty
- Four procedural infected variants with individual scale, tint, posture and gait variation
- Playable mansion approach with stone gate, forest, fog, mud road and hinged wooden door
- Optional post-win mansion chapter with foyer, cellar, ramp, upper floor, garage and walk-through doors
- Chapter objectives: 10 kills → rusty cellar key → fuse → car key → garage escape, with infected followers
- Central state machine for `Home`, `Approach`, `Playing`, `Paused`, `Victory`, `Chapter` and `Escaped`
- uGUI + TextMeshPro HUD and panel system managed by a single `UIManager`
- Main menu, settings, pause, victory and defeat panels
- Fullscreen toggle saved with `PlayerPrefs`
- Keyboard/mouse-only gameplay presentation with no floating touch buttons
- Procedural URP materials, textures, meshes and audio generated from editor scripts

---

## Technical overview

### Main systems

| Script | Responsibility |
|---|---|
| `GameManager.cs` | Game states, wave logic, spawning, pickups, win/lose flow, debug hooks |
| `PlayerController.cs` | First-person movement, camera, health, torch and crouch/sprint state |
| `WeaponController.cs` | Shooting, aiming, reload, grenades, hit detection and muzzle FX |
| `Zombie.cs` | Infected health, movement, attacks, hit reaction and visual variation |
| `HUD.cs` | Health, ammo, timer, wave, kills, objective, prompts and feedback |
| `UIManager.cs` | Menu/panel navigation, pause, settings, fullscreen and transitions |
| `ApproachEnvironment.cs` | Approach render settings, audio and mansion exit trigger |
| `MansionDoor.cs` | Door prompt, creak animation and walk-through transition |
| `MansionChapter.cs` | Optional chapter stages, objectives, pickups, followers and escape |
| `ChapterInteractable.cs` | Chapter keys, hinges, slow door creak and collision handling |
| `AudioManager.cs` | Procedural ambience, footsteps, gunshots, impacts and UI sounds |

### Asset pipeline

The entire scene can be regenerated from code:

- `LastStandBuilder.cs` builds the scene, UI, warehouse, approach, chapter rooms, lighting, navigation, waves and wiring.
- `LastStandAssetFactory.cs` generates materials, textures, meshes, prefabs and audio clips.
- `AssetSlots` is the central swap board for replacing placeholder zombies, textures and sounds with final assets.

Re-running **Last Stand > Build Playable Scene** regenerates the playable scene while preserving assigned assets in `AssetSlots`.

### Rendering

- Unity URP with baked-looking procedural materials
- Exponential-squared fog, ambient lighting, point lights, moonlight and dust particles
- Post-processing volume profiles for warehouse and approach moods
- Normal-mapped procedural textures for concrete, bark, stone, mud, slate and foliage

---

## Project structure

```text
LAST_STAND/
├─ Assets/
│  ├─ LastStand/
│  │  ├─ Editor/            # scene builder, asset factory, screenshot capture
│  │  ├─ Scripts/           # gameplay, UI, AI and environment systems
│  │  ├─ Materials/         # generated URP materials
│  │  ├─ Textures/          # generated procedural textures and normal maps
│  │  ├─ Prefabs/           # rifle, torch, pickups, particles, zombies
│  │  ├─ Audio/             # generated procedural sounds
│  │  └─ Scenes/            # LastStand.unity
│  └─ Tests/                 # PlayMode tests
├─ docs/screenshots/          # portfolio screenshots
├─ docs/tools/                # screenshot grading and thumbnail generation
└─ README.md
```

---

## Run it locally from source

For the fastest way to play, use the Windows ZIP in **Download and play** above. To run or modify the source project:

1. Install Unity **6000.0.0f1**.
2. Clone this repository.
3. Open the `LAST_STAND` folder as a project.
4. Open `Assets/LastStand/Scenes/LastStand.unity`.
5. Press Play.

If the scene needs rebuilding, use **Last Stand > Build Playable Scene**.

The Windows player can be built from **File > Build Settings > Standalone Windows 64**. Build output is ignored by Git to keep the repository lightweight.

---

## Tests

A PlayMode suite verifies the full loop:

- main menu → approach
- mansion transition
- wave/results state flow
- win/lose state handling

Run with:

```powershell
unity test . --mode PlayMode --filter LastStandFullLoopTests
```

---

## Known limitations

This is an early portfolio prototype:

- Visuals use procedural placeholder geometry and textures, not final scanned art.
- Infected have procedural placeholder motion rather than hand-authored animation.
- There is no WebGL/browser demo yet; the direct download is Windows 64-bit only.
- Audio is synthetic/placeholder rather than a final sound-design pass.
- The playable build is attached to GitHub Releases; the repository keeps source and documentation lightweight.

---

## Roadmap

Slow, steady improvements planned:

- Replace placeholder zombies with animated humanoid character assets
- Add authored horror sound design and ambient stingers
- Improve mansion interior and warehouse detail
- Add score/accuracy/best-time statistics
- Add WebGL build and hosted playable demo
- Record a short gameplay clip for LinkedIn
- Write a devlog explaining the state machine, UI architecture and asset pipeline

---
