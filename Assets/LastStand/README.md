# LAST STAND

Playable survival-horror FPS. Build the scene with **Last Stand > Build Playable Scene**.

## Flow
START drops you into a playable moonlit jungle road. Walk to the mansion, press E at the
grand wooden door, wait for the slow creak, then walk through the entrance. The approach
clock resets when the warehouse fight begins. SKIP jumps straight to the fight.

## Controls
- WASD move, Shift sprint, C / Ctrl crouch
- Mouse look, left click fire, right click aim, R reload, G grenade
- F toggle the handheld torch
- E open the mansion door
- Esc or P pause; the square HUD button also pauses
- Mobile: left joystick, drag to look, FIRE / AIM / RUN / CROUCH / R / G / OPEN DOOR
- Settings: FULLSCREEN toggle (saved between runs)

## Swapping in realistic assets
Select `SYSTEMS/AssetSwapSlots` and drop in your FBX/GLB prefabs, textures and audio.
Four infected slots are supported: regular, fast/thin, heavy/bulky and female.
Approach slots cover stone, mud, moss, wind, door creak and thunder.
Each slot expects a humanoid root with a capsule collider. If you supply a humanoid Animator Controller,
the procedural placeholder motion is disabled automatically.

All existing models, textures and sounds are deliberately placeholder slots. Replace them with
photoreal scanned or hand-authored assets for the final look; no cartoon shading is used.

## Waves
1. 3 slow infected
2. 5 faster infected
3. 10 aggressive mixed infected

Survive all three waves for SURVIVOR. Death shows GAME OVER with stats and restart.
