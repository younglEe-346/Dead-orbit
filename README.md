<p align="center">
  <img src="docs/images/banner.png" alt="Dead Orbit" width="100%">
</p>

<p align="center">
  <b>A virtual reality survival horror game for Meta Quest 2 and Quest 3.</b><br>
  You wake up alone on a dying space station. Bring it back to life with your own hands, and get home before the thing in the dark finds you.
</p>

<p align="center">
  <img alt="Unity" src="https://img.shields.io/badge/Unity-6000.3-000000?logo=unity&logoColor=white">
  <img alt="Render pipeline" src="https://img.shields.io/badge/URP-17.3-4c8bf5">
  <img alt="XR Interaction Toolkit" src="https://img.shields.io/badge/XR%20Interaction%20Toolkit-3.3.2-56d8f2">
  <img alt="OpenXR" src="https://img.shields.io/badge/OpenXR-1.19-7a5cff">
  <img alt="Platform" src="https://img.shields.io/badge/Platform-Meta%20Quest%202%20%7C%203-1c1e21">
  <img alt="Version" src="https://img.shields.io/badge/version-0.19.0-ffc23d">
</p>

---

## About

**Dead Orbit** is a single-player VR horror game built in Unity as a university virtual reality project. It was designed to work for everyone, including people who have never played a video game:

- **Scared**: a creature that only moves when you are not looking at it.
- **Not lost**: a voice guide, a direction arrow and simple icons instead of walls of text.
- **Not sick**: comfort options, a stable frame rate and no forced camera motion.

| | | |
|:-:|:-:|:-:|
| ![Corridor](docs/images/corridor.png) | ![Medbay](docs/images/medbay.png) | ![Cupola](docs/images/cupola.png) |
| Power corridor | Medbay | Cupola |

## Gameplay

You restore the station one system at a time. Every task is done physically, with your hands:

1. **Grab the flashlight** and find your way through the dark.
2. **Insert power cells** to bring the lights back.
3. **Replace the CO₂ filter** before the air runs out.
4. **Turn the valve** to stop the leak in the medbay and heal with the medkit.
5. **Plug in the fuses** to open the sealed robotics hatch.
6. **Crank the antenna** in the comms room to call for help.
7. **Run the launch sequence** (switches and lever) and escape in the capsule.

Meanwhile, something else is on board. It freezes when you look at it, and moves when you don't.

## Features

- **Hand-based interactions**: grabbing, sockets, buttons, levers, valves and cranks with the XR Interaction Toolkit (`XRGrabInteractable`, `XRSocketInteractor`, `XRSimpleInteractable`).
- **Look-aware creature**: `Stalker.cs` is a state machine (Dormant, Hidden, Hunting) that checks whether the player is watching it.
- **Guide without a script**: `Guide.cs` reads the flags in `GameState.cs` and always points to the first unfinished task, so skipping or resetting a step never breaks progress.
- **Wrist screen**: CO₂ level, flashlight battery and current goal on a suit gauntlet, on the left wrist, and a holographic station map on the right.
- **Info panels** that stay hidden until you walk up to them.
- **Procedural sound**: ambience and effects are generated in code (`DeadOrbitAudio.cs`) and cached as `AudioClip`s; the voice lines are recorded separately.
- **Mood lighting with no realtime lights**: baked lightmaps and light probes are swapped between red, neutral and black states (`Mood.cs`).
- **Comfort and performance for standalone VR**: every game starts in comfort mode (immersive is opt-in from the pause menu), thumbstick walking with snap turning, a comfort vignette while moving, 72 Hz target, fixed foveated rendering, emissive materials instead of extra lights.
- **Pause menu, tutorial and presenter controls** for demos.

## Tech stack

| Area | Tools |
|---|---|
| Engine | Unity 6000.3.28f1, Universal Render Pipeline 17.3.0 |
| XR | XR Interaction Toolkit 3.3.2, OpenXR 1.19.0, Meta XR SDK 209.0.0 |
| Target | Android, Meta Quest 2 and Quest 3 |
| Language | C# |
| Content | Blender (station layout), Hyper3D Rodin (generated 3D props), Python (presentation tooling) |

## Getting started

### Requirements

- Unity **6000.3.28f1** with the **Android Build Support** module (OpenJDK, Android SDK and NDK)
- A Meta Quest 2 or Quest 3 in **developer mode**
- `adb` (Android Platform Tools) to install builds

### Open the project

```bash
git clone https://github.com/younglEe-346/Dead-Orbit.git
```

1. Open the folder with Unity Hub (the first import rebuilds the `Library` folder and takes a few minutes).
2. Open the scene `Assets/Scenes/DeadOrbit.unity`.
3. Press **Play** with a headset connected through Quest Link, or use the XR Device Simulator.

### Build and install on a Quest

1. **File → Build Profiles → Android**, then **Switch Platform**.
2. Check that `DeadOrbit` is the first scene in the list and click **Build**.
3. Install the APK on the headset:

```bash
adb install -r DeadOrbit.apk
```

## Controls

| Action | Input |
|---|---|
| Walk | Left thumbstick |
| Snap turn (30°) | Right thumbstick left / right |
| Grab | Grip (side) button |
| Use / press | Trigger |
| Pause menu (resume, checkpoint, restart, comfort mode) | Left menu button |
| Back to last checkpoint | Hold both thumbsticks in for 1.5 s |

## Project structure

```
Assets/
├── DeadOrbit/
│   ├── Scripts/      Gameplay: GameState, Guide, Stalker, puzzles, audio, HUD
│   ├── Editor/       Builders that generate and wire the station from code
│   ├── Models/       Station props, creature and suit models
│   ├── Materials/    Shaders/ Textures/ Audio/ Resources/
├── Scenes/           DeadOrbit.unity (the game)
Presentation/         Project defense slides and the scripts that build them
Tools/                Blender, voice and asset helper scripts
docs/images/          Screenshots used in this README
```

## Key scripts

| Script | Role |
|---|---|
| `GameState.cs` | Single source of truth for the station's progress flags |
| `Guide.cs` | Picks the next objective and drives the voice, arrow and icon |
| `Stalker.cs` | Creature AI that reacts to the player's gaze |
| `DeadOrbitAudio.cs` | Procedural sound generation |
| `Mood.cs` | Swaps baked lighting states |
| `WristHud.cs` | Wrist screen with CO₂, battery and goal |
| `StickLocomotion.cs`, `Comfort.cs` | Movement and comfort options |

## Credits

- Developed by **Soulaimane Lbah** as a virtual reality university project (2026–2027).
- 3D props and creature generated with Hyper3D Rodin, then rigged and adjusted.
- Earth imagery: NASA Visible Earth (Blue Marble), public domain.
- Presentation icons: [Lucide](https://lucide.dev) (ISC licence).
- Unity XR Interaction Toolkit samples and TextMesh Pro, under their Unity licences.

## Licence

This project is coursework. All rights reserved unless stated otherwise. Third-party assets remain under their own licences.
