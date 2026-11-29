# LAST STAND

Playable survival-horror FPS. Build the scene with **Last Stand > Build Playable Scene**.

## Controls
- WASD move, Shift sprint, C crouch
- Mouse look, left click fire, right click aim, R reload
- F toggle the handheld torch
- Esc or P pause (on-screen PAUSE hint in the HUD)
- Settings: FULLSCREEN toggle (saved between runs)

## Swapping in realistic assets
Select `SYSTEMS/AssetSwapSlots` and drop in your FBX/GLB prefabs, textures and audio.
Four infected slots are supported: regular, fast/thin, heavy/bulky and female.
Each slot expects a humanoid root with a capsule collider. If you supply a humanoid Animator Controller,
the procedural placeholder motion is disabled automatically.

All existing models, textures and sounds are deliberately placeholder slots. Replace them with
photoreal scanned or hand-authored assets for the final look; no cartoon shading is used.

## Waves
1. 3 slow infected
2. 5 faster infected
3. 8 aggressive mixed infected

Survive all three waves for SURVIVOR. Death shows GAME OVER with stats and restart.
