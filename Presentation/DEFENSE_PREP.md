# Dead Orbit: defense preparation

Speaker notes are under each slide (use Presenter View). 22 slides in five parts. The timings in the notes add up to about 18 minutes, plus the live demo and questions. If your limit is shorter, cut the related literature, learning content and performance slides first.

## Before the day
- [ ] Headset test of the latest build (v16 has not been tested on a headset yet).
- [ ] Measure the frame rate, then update slides 15, 17 and 18. The 72 FPS result is from build 4.
- [ ] Rehearse twice out loud with a timer.
- [ ] Copy the whole `Presentation` folder and `InstallKit` to a USB stick.
- [ ] Check that the video on slide 16 plays with sound on the school PC.
- [ ] Charge the headset and controllers. Backup if anything fails: `Recordings/DeadOrbit_demo.mp4` (about 7 minutes).

- [ ] Read the abstracts of the three papers (references 1 to 3) on the References slide.
- [ ] Fill in the supervisor name on slide 1.

## Likely questions

**Did you test what the literature says?**
No. The papers support the design choices (comfort options, vignette, presence). A user study is future work.

**Why VR and not a normal game?**
The creature reacts to where your head looks, and you repair things with your own hands. Both lose most of their effect on a flat screen.

**What are your interactions?**
Grabbing (flashlight, power cells, filter, fuses), sockets that accept those objects, pressing and pulling controls (keypad, launch switches and lever), turning (valve, crank) and shooting the rivet gun.

**Which parts of XR Interaction Toolkit did you use?**
`XRGrabInteractable` for things you hold, `XRSocketInteractor` for places you put them, `XRSimpleInteractable` for buttons and handles.

**How does the game know what you should do next?**
`Guide.cs` reads the flags in `GameState.cs` (power on, leak fixed, healed and so on) and picks the first unfinished step. Nothing stores "current step", so skips and resets cannot break it.

**How does the creature work?**
`Stalker.cs` is a state machine: Dormant, Hidden, Hunting. It checks whether you are looking at it. While unseen it moves between waypoints; while seen it freezes.

**How is the sound made?**
`DeadOrbitAudio.cs` calculates the samples in code, creates an `AudioClip` from them and caches it. The voice lines are separate audio files (Windows text to speech plus a radio filter).

**How do the lights change without realtime lights?**
The lighting is baked into lightmaps. `Mood.cs` swaps the lightmaps and the light probes between red, neutral and black.

**What did you do for performance?**
Baked lighting, glowing materials instead of extra lights, fixed foveated rendering, a 72 Hz target and 22 kHz mono sound.

**What was the hardest bug?**
Pick one you can explain in your own words. Example: objects looked pink after the power came on because the light probes still held the red light.

**Did you use AI?**
Yes. Say it plainly: Claude Code helped with code, scene tooling and testing, and Hyper3D generated 3D models. Then say what was yours: decisions, testing, feedback, changes. Only say what is true.

**What would you improve?**
Test with more people who never play games, then fix what confuses them.

## Practise the code
Open these four files and explain each aloud in two minutes: `GameState.cs`, `Guide.cs`, `Stalker.cs`, `DeadOrbitAudio.cs`.
