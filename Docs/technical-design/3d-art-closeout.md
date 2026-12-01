# 3D art pass close-out (Pass 9)

Scope in [plan.md](../plan.md#milestone-3d-art-pass).

## Editor hardening sweep (2026-11-28)
Play mode, mostly driven from script (buildings placed, damage and positions set), from `Bootstrap` unless said.

| Checked | Result |
|---|---|
| Every menu screen; Practice takeoff with a skip | No errors or warnings |
| Run endings: out of fuel, wrecked, hit the deck | Game Over after 1.0 s, plane on fire |
| Run endings: flew too high, out of bounds | Game Over at once, no fire |
| Tough building: mistimed and boosted; Heal building; health pickup | 35 damage when mistimed, none when boosted; health restored by both heals |
| Pause and resume with effects on screen; pause right after a run ends | Works; pause is refused once the run has ended |
| Restart or quit to menu during the 1 s blast delay (only reachable from script) | **Found:** a PrimeTween error. **Fixed:** `GameOverUI` stops the delay in `OnDisable` |
| Quit to menu from pause mid-effect | Works |
| Focus lost during the takeoff | Harmless, the run starts |
| Portrait during the takeoff | The run starts paused behind the rotate prompt |
| 14 retries, 25 rounds of Profile / Achievements / Shop, 4 menu-to-run trips | Object, material, texture, render texture, mesh and particle system counts unchanged, one effect pool, no leftover portrait textures; allocated memory 1684 to 1690 MB (Editor) |
| Menu screens at 1280 x 800, 1200 x 900, 2400 x 1080 | Lay out cleanly. **Found:** the Shop tagline was cut off at 4:3. **Fixed:** it wraps to two lines |
| The five dev galleries, `MainMenu` and `Prototype` alone | No errors (`Prototype` logs the game's own "missed building" warning) |
| Release safety (code read, no release build made) | Dev commands, perf overlay and frame-rate override are behind `Debug.isDebugBuild`; Editor tools are in `Scripts/Editor` or guarded |
| Cloud Code Deploy on Play error seen earlier that day | Did not recur |

The imported effects pack logs "Mesh object at version 9" warnings for some of its meshes when they load (re-saving those assets in the Editor is what the message asks for). Not from the game's code, left as is.

**Not covered:** competitive PLAY (no attempts left), real taps and touch, sound by ear, a release build.

## Unused imported files
Not referenced by the three build scenes or `Resources`, so they do not ship; they only cost repository and import time.

| Candidate | Note |
|---|---|
| `Prefabs/VFX/CFXR Explosion Smoke 2 Solo (HDR) Variant` | Safe to delete |
| `Art/VFX/Cartoon FX Remaster/Demo Assets` and its demo scene | Probably safe, not tested. Its scripts are their own assemblies and may be compiled into builds even though unused |
| Skybox pack `Scenes`, `Scripts`, unused materials and textures | Probably safe, not tested |
| Unused building (54.6 MB), city, plane and bird pack files | **Keep** unless sure: the builders read the city pack, and the spare buildings were kept for a later variety pass |

## Device checklist (Passes 6 to 8)
**Builds:** Android Development Build and WebGL Development Build (Brotli, as before). Afterwards `git checkout -- Data/Plugins/lib_burst_generated.wasm`. Use Practice (30 minutes a day per device). Open the overlay with `perf_on` in the Profile name field.

Do each on **Android** and on **WebGL in the phone browser**.

1. **Loading:** the key art shows, sharp and not stretched. WebGL: note the build folder size, and the load time for a first visit and a reload. In a browser held in portrait, the rotate prompt appears.
2. **Main menu:** rooftop, plane, drifting camera. Title, chips and buttons readable in your hand. Note the overlay's FPS after 30 s on the menu, and whether the phone warms up if left there 3 minutes.
3. **Every menu screen** (Settings, Ranks, Profile, Achievements, Shop, Credits): text readable over the 3D scene, taps land, scrolling works.
4. **Profile:** the plane turns smoothly, shows a clear background (no black or white box) and is not cut off during a full turn (15 s). Note the FPS here. Leave and come back several times.
5. **Share:** from Profile (plane and both small pictures present, no white squares), from Ranks and from Game Over.
6. **Takeoff:** PLAY, watch it once; then tap to skip. Sounds play. The camera does not jump when you get control. RETRY has no takeoff. If you have attempts, one competitive PLAY through the confirm popup.
7. **Runs:** 3 practice runs, at least one past 3,000 m. Watch for a stutter on the **first** explosion. Check the bullseyes read well, the heal vignette, the blast, fire and 1 s pause, and both flying-off endings.
8. **Interruptions:** background the app during the takeoff and during a run; rotate a browser to portrait during a run.
9. **Screen Shake at 0** in Settings: the menu camera holds still.

**Report back:** device and browser; each run's overlay summary (screenshot); menu and Profile FPS; WebGL size and load times; heat; anything broken or hard to read.

**Compare with Pass 5** ([performance.md](performance.md#results)): Android at the 60 cap averaged 49.4 fps (1 % low 25.6 to 29.9); WebGL averaged 52.1 fps (1 % low 13.3 to 22.3). **Pass line:** nothing broken or unreadable, and no clear drop in a run.

## Device results
- **2026-11-30, first builds (0.3.2):** the developer saw no particle effects on the Android APK, WebGL on Android or WebGL on PC; the loading key art and the rest looked right. The rest of the checklist was not run. Cause and fix: [vfx.md](vfx.md#soft-particles-must-stay-off). **Needs new builds** to confirm, then the full checklist.
- **2026-12-01, builds 0.3.3 (realme 8s 5G):** the developer ran the whole checklist on the Android APK and in WebGL (Brave on the same phone, 4 other tabs): **all 9 checks pass**, effects included. WebGL stutters the first time the crash burst and the wreck fire play (expected); Android does not.
- **Frame rates, read by eye** (overlay captures were not taken, so there are no run summaries to set against Pass 5): Android menu steady at 60, Profile about 52 to 54, gameplay about 50 and smooth, as before. WebGL menu 60 (the screen's refresh rate), Profile about 35, gameplay not noted. Load times not noted.
- **Pass line:** met on what was reported: nothing broken or unreadable, and Android gameplay feels as in Pass 5 (49.4 average then). WebGL gameplay was not compared. The Profile and first-use readings are in backlog #40.
- **Build size** (development builds, measured from `Builds/`): the APK went from 56.6 MB (0.3.1, before Pass 6) to 57.3 MB; the WebGL folder from 131.8 MB to 132.5 MB (uncompressed). The 0.3.3 WebGL zip is 36.2 MB.
- Bugs and requests raised after the check: backlog #44 to #52.
- **Also seen in that WebGL build's console, not investigated:** `Shader 'Hidden/Universal Render Pipeline/Edge Adaptive Spatial Upsampling' is not supported or has been stripped from the build (in 'Blit FSR Upscaling'). PostProcessing render passes will not execute.` Compare the look of a build with the Editor for missing post-processing.
