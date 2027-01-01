# Plan

The roadmap only: phases and milestones as headings, passes and sub-passes as nested bullets, one line each. Status, commits and every detail live in the milestone tables in [progress.md](progress.md) (live status in [current-state.md](current-state.md)).

## Phase: Prototype

### Milestone: Core loop, bare minimum
Validate that flying and crashing feels good before anything else is built.

- **Pass 1** — Plane movement and joystick steering
- **Pass 2** — One crashable building with weak-point detection
- **Pass 3** — Fuel system (drain, crash-precision refuel, run ends at zero)
- **Pass 4** — Minimal UI (fuel gauge)

### Milestone: Building types + scoring
Completes the core resource loop (fuel + health + score); Prototype is done here.

- **Pass 1** — Tough building type
- **Pass 2** — Boost mechanic
- **Pass 3** — Health resource
- **Pass 4** — Score

## Phase: MVP

### Milestone: Obstacles, combos, recovery
Two-tier obstacles, combo chain scoring and health pickups.

- **Pass 1** — Large obstacle buildings
- **Pass 2** — Small hazards (birds)
- **Pass 3** — Combo chain scoring
- **Pass 4** — Health pickups and the restore interface

### Milestone: Core systems refactor
Event-driven foundation for spawning: no hand-wired source arrays, an overseeing `GameManager` and `PlayerManager`.

- **Pass 1** — `CombatEvents` bus and `ICrashSource`
- **Pass 2** — Uniform penalty wiring and the mistimed tough-hit fix
- **Pass 3** — Per-resource damage tuning
- **Pass 4** — `GameManager`
- **Pass 5** — `PlayerManager`

### Milestone: Movement & fail-state rework
Cosmetic pitch, simpler crash quality, altitude bounds and a first Game Over screen.

- **Pass 1** — Pitch cosmetic, velocity-based vertical movement
- **Pass 2** — Crash-quality formula rework
- **Pass 3** — Minimal Game Over screen
- **Pass 4** — Altitude bounds
- **Pass 5** — Crash-stutter physics fix
- **Pass 6** — Debug-inspector refresh fix

### Milestone: Difficulty ramp
Density and toughness grow over a run.

- **Pass 1** — Procedural spawner
- **Pass 2** — Difficulty ramp curves
- **Pass 3** — Missing-building combo penalty

### Milestone: Feel polish
Closes MVP: lateral bounds, health HUD, touch controls, main menu, game flow, spawn rework and camera juice.

- **Pass 1** — Lateral run bounds
- **Pass 2** — Health HUD element
- **Pass 3** — Android touch HUD
- **Pass 4** — Main menu scene UI
- **Pass 5** — Game flow (Bootstrap, MainMenu, Prototype)
- **Pass 6** — Spawn algorithm rework (staggered plateaus, chunk spawning)
- **Pass 7** — Camera effects and juice

## Phase: Alpha

### Milestone: MVP bug fix + backlog + engine upgrade
Android bugs found testing the MVP build, the Unity 6.6 upgrade and two QoL items.

- **Pass 1** — Unity 6.6 upgrade
- **Pass 2** — Android bug fixes
  - **2a** — Game Over screen not appearing via Bootstrap
  - **2b** — Menu button press effect
  - **2c** — `UIDocument` to `PanelRenderer` migration
  - **2d** — Unrecoverable plane spin
- **Pass 3** — Touch UI QoL (2400x1080 reference, floating joystick)
- **Pass 4** — Low-altitude warning
- **Pass 5** — Heal building type

### Milestone: Live leaderboard
Unity Leaderboards (UGS) with anonymous sign-in: submit a run's score and show the top scores.

- **Pass 1** — Backend research
- **Pass 2** — UGS spike
- **Pass 3** — `LeaderboardService`, score submit, Game Over rank
- **Pass 4** — Menu Top-10 panel and offline/error states

### Milestone: UI/art pass
The developer's UI mockup (`Docs/Mockups/`) as UI Toolkit UI, placeholder data where the system is a later milestone.

- **Pass 1** — Mockup review (gap analysis)
- **Pass 2** — UI foundation (fonts, theme, components, screen router)
- **Pass 3** — Main menu and its popups
- **Pass 4** — Merged HUD panel and pause popup visuals
  - **4a** — Score, fuel, health, combo, HUD gallery
  - **4b** — Touch controls into the HUD
  - **4c** — Bounds warnings
  - **4d** — Low-fuel / low-health states, damage overlay
  - **4e** — Impact popups
  - **4f** — Pause popup and resume countdown
  - **4g** — Close-out docs
- **Pass 5** — Game Over screen
  - **5a** — Shell, `RunEndCause`, HUD run-end state
  - **5b** — Rank chip states
  - **5c** — Entry cascade, attempt-driven buttons
- **Pass 6** — Settings, Leaderboard and Profile screens
  - **6a** — Settings
  - **6b** — Leaderboard
  - **6c** — Profile
- **Pass 7** — Shop, Credits, Loading, Last week's results
  - **7a** — Shop and Credits
  - **7b** — Loading screen and rotate gate
  - **7c** — Last week's results shell
- **Pass 8** — UI hardening
  - **8a** — Toast, safe area, touch targets, aspect sweep
  - **8b** — Device pass (Android and WebGL)
  - **8c** — Docs close-out

### Milestone: Pause, settings & audio
Functional pause, persisted settings applied in play, sound effects (no music, by design) and haptics.

- **Pass 1** — Settings store
- **Pass 2** — Functional pause
  - **2a** — Core pause
  - **2b** — QUIT TO MENU stub and practice branching
- **Pass 3** — Auto-pause on focus loss and portrait prompt
- **Pass 4** — Audio system
  - **4a** — Foundation
  - **4b** — Gameplay SFX
- **Pass 5** — Haptics and screen shake
- **Pass 6** — Joystick settings and invert steering
- **Pass 7** — Hardening, device checks and close-out
  - **7a** — Editor hardening sweep
  - **7b** — Device checks
  - **7c** — Docs and milestone close

### Milestone: 3D art pass
*(completed 2026-12-01; pass table in [progress.md](progress.md#milestone-3d-art-pass--completed))*
Replace the primitive 3D with final art and fill every 3D slot the UI left empty. Art comes from imported asset packs (swapped in per system, with material, scale and mobile/WebGL budget fixups). Branch `alpha-ms14/3d-art`. Passes are scoped incrementally, one system at a time; no backlog items folded in (2026-11-05).

- **Pass 1** — Plane (pack model on a selectable-plane foundation for the Beta shop; collider, pivot and flight numbers unchanged so flight and crash feel are the same). Device performance check (Android and WebGL) is deferred until after the obstacles and pickups pass, so one device round covers the new art together.
- **Pass 2** — Buildings (Normal, Tough, Heal; scoped 2026-11-06, landed 2026-11-13)
  - One pack model (Mellow Fox Building 4, decimated to about 25k triangles) shared by the three types, no spawner change; the type reads by a runtime tint of one material slot (`BuildingTint`: Normal light grey, Tough yellow, Heal green; red now belongs to `Obstacle_Large`). Spare decimated models stay for a later variety pass.
  - The 6 x 6 x 8 footprint was a placeholder: the buildings are about 25 high, the trigger box is 6 x 20 x 8 (the mesh is bigger on purpose: ledges, windows and antennas must not collide), the weak point is at height 10 on the -Z face with hit radius 2, as a flat red disc. Varied weak-point heights per building come in a later pass.
  - Android / WebGL performance check deferred with Pass 1 (shadows on buildings are still on, about 43k vertices and 5 draw calls each).
- **Pass 3** — Obstacles and pickups (scoped 2026-11-13, landed 2026-11-17; one pass, three sub-parts, verified once in the Editor, then the Android / WebGL performance check for Passes 1 to 3 together)
  - **3a Obstacle** — `Obstacle_Large` reuses the decimated building models (spare Building 2 / 3 / 13 / 15, or 4) with `BuildingTint` red, same visual offset trick as the building prefabs. Solid collider grows from 6 x 8 x 6 to 6 x 20 x 8 like the buildings, no weak point; `ObstacleBuilding` damage logic (`OnCollisionEnter`; the prefab sets `m_hitDamage` 10000, so it is an instant kill) unchanged. No pack to import. Done in the prefab (Building 4 model, same offset and scale as the building prefabs, `BuildingTint` red on the body slot) and playtested in the Editor (2026-11-17): spawner placement with the taller collider and the red reading against the buildings are fine. `Mat_Obstacle_Large` is no longer used by the prefab. The spare models (2 / 3 / 13 / 15) can replace Building 4 here once scaled.
  - **3b Bird** — `Bird_Small` gets a low-poly bird pack model (developer imports, ideally with a flap animation; static is acceptable). `BirdHazard` flips the bird to face its patrol direction on each turn; the 10 damage stays. Wired (2026-11-17): the pack's `01BirdPrefab` (Models/Birds, 171 vertices, one skinned mesh, looping `Fly` clip, faces +Z) is nested under `Visual` at scale 10 (about 1.6 wide), Animator culling `CullUpdateTransforms`; `BirdHazard.m_visual` turns `Visual` to +/-90 degrees on each patrol turn; the trigger moved from 1 x 1 x 1.5 to 1.5 x 1 x 1.5 to match the bird's silhouette once it faces along X. Playtested in the Editor.
  - **3c Health pickup** — `HealthPickup` gets a pack model (heart / medkit / wrench style, developer imports) with a small spin and bob script on its `Visual`; trigger box and +25 restore unchanged. It must read clearly against sky and the green Heal building. Wired (2026-11-17): the developer's `HealthPickupVisual` (Models/Misc, a green cross, 136 vertices) nested under `Visual` at scale 0.75 (1.5 wide, matching the trigger); new `PickupMotion` (spin 120 degrees per second, bob 0.3 at 0.8 Hz, random phase) on the root drives `Visual`. Playtested in the Editor.
  - Rules carried from Passes 1 and 2: no pack colliders or Rigidbodies on the visuals, gameplay colliders stay on the roots, few draw calls and low vertices (Mobile / WebGL), materials converted to URP Lit.
  - Out of scope: new obstacle types, spawner or difficulty changes, hit / collect VFX and sounds (the VFX pass), varied weak-point heights.
- **Pass 4** — Environment and lighting (scoped 2026-11-17, 4a to 4c landed 2026-11-23, playtested in the Editor; 4e dressing scoped 2026-11-23 and landed 2026-11-24, playtested in the Editor)
  - Starting point: default Unity skybox, one white directional light (intensity 2, soft shadows), fog off, and one `Ground` plane (about 100 x 100, at the origin) that nothing moves, so as far as the scene and scripts show the run leaves it behind after roughly 55 units. The developer imports a sky and ground pack first.
  - **4a Ground that never ends** — pack city-block / road tiles recycled along Z ahead of the plane by a small new component (reads the plane position, moves tiles from behind to the front, same idea as the spawner's culling). Visual only, no colliders: the `Ground` mesh collider and the altitude `HitTheDeck` logic stay the gameplay floor. Tiles must cover the playable width and the view to the horizon.
  - **4b Sky and sun** — pack skybox (or gradient) for a bright cartoon day; light colour, angle and shadow strength, ambient and shadow distance tuned; both URP asset pairs checked (the mobile one keeps one shadow cascade).
  - **4c Fog and pop-in** — light distance fog matched to the horizon so spawned buildings, obstacles, birds and pickups (spawned 100 ahead) do not pop in.
  - **4d Menu** — `MainMenu` and the Bootstrap loading flow checked against the new skybox and lighting (lighting is per scene); dev galleries untouched.
  - Built (2026-11-23): the developer imported the QMS Cartoon Skybox (`Sky0008_Day`) and the SimplePoly City pack, with `Prefabs/Misc/Ground.prefab` (a 300 x 60 strip of 45 road and lot pieces, 4,190 triangles, one material) and `Prefabs/Misc/City.prefab` (a hand-built 300 x 260 city: 702 renderers, 140k triangles, 44 materials, buildings up to 25 high). **4a** `Tools > World > Build Ground Tile` merges `Ground.prefab` into one mesh (`Prefabs/World/GroundTile.prefab`, one draw call, no shadow casting); `GroundTiler` (`Scripts/World`) keeps 8 tiles (2 behind, 5 ahead) at a 56.6 pitch so the kerbs of neighbours overlap, and a fog-coloured `GroundSkirt` quad that follows the plane hides the skybox below the horizon. The old 100 x 100 `Ground` (mesh collider included) is gone from `Prototype.unity`. **4b** the skybox material is set on `Prototype.unity`, ambient from the skybox, sun warm white at intensity 1.0 with shadow strength 0.8 (was white at 2). **4c** linear fog, start 80, end 250, colour (0.45, 0.80, 0.98) = the sky's horizon. **4d** the game scene is the active scene in the real flow (`BootstrapLoader`), so its skybox and fog apply; `MainMenu` run on its own keeps its own settings, not changed. Checked 2026-11-23 in Play from `Bootstrap`: every menu-side screen (loading cover, last-week results, `MainMenu`) draws the opaque `.screen-bg` over the camera, so the new world is not visible behind the menu and nothing changed; the `plane-slot` is still a captioned placeholder. The world will show through the menu only once the menu 3D slot (the plane on a rooftop, a later pass) exists, and that pass should check its backdrop against the new sky and fog. No code change. Details: [world-environment.md](technical-design/world-environment.md).
  - Decisions: the City prefab is not used as is (too heavy to recycle, and tall decorative buildings in the lane would look crashable); the hard floor `AltitudeSystem.m_groundHardY` moves from -1 to 0.5 so a run ends when the plane touches the visible ground (the only gameplay change in the pass).
  - **4e Side dressing** (scoped 2026-11-23; after 4d) — the ground is plain roads and grey lots, so the sides get trees, bushes, low props and low buildings taken from the `City.prefab` pieces (`Prefabs/Misc`), baked by an Editor tool (a new `Tools > World` menu item, next to Build Ground Tile) into merged meshes, never as 700 loose renderers.
    - Placement: only outside the flight lane. The plane's hard lateral bound is x 16 (`LateralSystem`), buildings spawn within x +/-10 and are about 7 wide, so nothing decorative closer than |x| 24 (the tool refuses to place a piece inside it). Pieces stand on the ground tile's grey lots (the 10 `Road Concrete Tile` pieces, whose positions the tool reads), seeded so a rebuild gives the same result.
    - Piece palette: houses, shops and other low buildings up to about 12 high (no `Sky_*` high-rises, stadium or factory: they read as crashable and are taller than the lane's buildings), `Natures_*` (trees, bushes, rocks) and small `Props_*` (street lights, bus stops, signs, cones). A small material subset (about 8 of the 44) so a tile stays near 8 to 10 draw calls.
    - Variants: 2 or 3 dressed tile variants of the same footprint as `GroundTile.prefab`; `GroundTiler` picks a variant per tile index (a hash, so the order looks random and a recycled tile is re-dressed), switching a child on and off, no instantiate during the run. The base ground mesh and the 56.6 pitch stay as they are.
    - Budget (to be confirmed on the Android / WebGL check): at most about 10 draw calls and 6k triangles per dressed tile, no shadow casting on dressing, shadow receive only. The tool logs the triangles, vertices and materials of each variant.
    - Out of scope: anything inside the lane, animated props, traffic, people, street lighting at night, a second skyline layer.
    - Built (2026-11-24): `Tools > World > Build Ground Dressing` (`GroundDressingBuilder`; `Build Ground Tile` now ends by running it, because it rewrites the tile prefab). Every pack piece has its own 512 px texture, so the 16 palette pieces (10 low buildings 6.5 to 11.6 high: Bakery, Fast Food, Coffee Shop, Gift Shop, Pizza, Chicken Shop, Books Shop, Music Store, Super Market, House 01; trees, bush, rock, street light) are packed into one 512 px atlas (128 px each, compressed) and every variant is one mesh with one material. The 8 grey lots of the tile with |x| >= 34 (nothing within 24 of the centre line) get one building each (turned a quarter at random) and 1 to 3 trees, bushes, rocks or lights; seeded. 3 variants, 3.7k, 3.7k and 4.6k triangles (7.5k to 9.2k vertices). They are inactive children of `GroundTile.prefab` next to a `GroundTileView`; `GroundTiler` activates one per tile from a hash of the tile index each time a tile is placed. Cost: one extra draw call per tile, 8 in all, no shadow casting. Details: [world-environment.md](technical-design/world-environment.md).
  - Budgets: SRP Batcher, few shared materials, low-triangle tiles that receive shadows but do not cast them. Out of scope: crash / smoke / wear VFX and pickup sparkle (a later VFX pass), menu 3D slots and takeoff, weather or a day/night cycle, any gameplay or spawn change. The Android / WebGL performance check covers Passes 1 to 4 together.
- **Pass 5** — Device performance check for Passes 1 to 4 (scoped 2026-11-24; 5a, 5b and 5c landed 2026-11-24; 5d and 5e run by the developer 2026-11-28; no optimisation in this milestone)
  - Why: the art passes added buildings of about 43k vertices and 5 draw calls each (shadows on), the Airbus plane, animated birds, 16 draw calls of ground and dressing, a skybox, fog and a shadowed sun; none of it has run on a phone. Targets: the developer's Android phone (a development APK) and WebGL in the phone browser, both on the `Mobile` quality tier (HDR on, render scale 0.8, 1 shadow cascade at 1024, distance 50, no soft shadows, SRP Batcher on, MSAA off). Target frame rate: a steady 60.
  - **5a Frame rate setup** — no `Application.targetFrameRate` is set anywhere, so Android runs at its default (30). Set it for Android only (`UNITY_ANDROID`): 60, with a switch to try 61 and with Optimized Frame Pacing (Player Settings > Android) on and off, since vsync is 0 on both quality tiers and a software limiter at exactly 60 can fight the display's vblank. WebGL is left at -1 (the browser's `requestAnimationFrame` paces it; a set value switches it to a timer loop). The final value is whatever measures smoothest on the phone, not an assumption.
    - Done 2026-11-24: `Scripts/Common/FrameRateSetup` sets 60 on Android before the first scene (development builds read a `PlayerPrefs` override for the 61 trial, to be wired into the overlay); Optimized Frame Pacing is currently off and is for the developer to toggle in the experiment.
  - **5b Perf overlay (development builds only)** — a small UI Toolkit overlay (shared `PanelSettings`, rules in [ui.md](technical-design/ui.md)), compiled in only for development builds and opened by a hidden command typed into the Profile name field: fps (1 s average), average and worst frame ms over the last 5 s, hitch counts (over 33 ms and over 50 ms), draw calls, SetPass calls and triangles (`ProfilerRecorder`, where the platform gives them), total and GC memory. At the end of a run it logs a summary (min / average / 1 % low fps, hitches, worst frame, memory change). Works on Android and in WebGL without a cable; the Unity Profiler over USB stays available for Android when a number looks wrong.
  - **5c Editor baseline (Claude)** — before the device round, the same counters on the `Mobile` tier in the Editor at run start and at full spawn density (`UnityStats`: batches, SetPass, triangles, shadow casters), so the phone numbers have a reference.
    - Done 2026-11-24, results in [performance.md](technical-design/performance.md): `Mobile` tier, 87 to 113 draw calls, 28 SetPass, 200k to 303k triangles, 414k to 626k vertices at full density; buildings and obstacles (25.8k triangles, 42.8k vertices, 5 draw calls each, also drawn in the shadow pass) are most of it.
  - **5d Builds (developer)** — a development Android APK and a WebGL development build (Brotli, no decompression fallback, as for the itch.io draft page; restore `lib_burst_generated.wasm` afterwards); record the WebGL build size and the cold start to the menu on both.
  - **5e Protocol (developer)** — per target: cold start to the menu; 3 practice runs of at least 2 minutes flown to a distance past 3,000 (the difficulty ramp is at full density by then), crashes included; 5 Game Over to RETRY cycles (load hitch, memory growth); 10 minutes of continuous play for thermal throttling. Practice runs need no server. Overlay summaries are copied into the results table.
  - 5b built 2026-11-24 (not yet seen on a phone): `Scripts/Perf/PerfOverlay` and `PerfSampler`, `UI/Dev/PerfOverlay.uxml / .uss`, a `PerfOverlay` child of the `Bootstrap` object (sorting order 101, above the launch panel, survives every scene load). Opened with F9 (Editor) or the hidden `perf_on` command typed into the Profile name field (three fingers is the Android screenshot gesture, so the first version was replaced 2026-11-25); `cap_60`, `cap_61`, `cap_30`, `cap_free` and `cap_reset` set the frame-rate cap the same way (`Scripts/Perf/DevCommands`). Once open it stays open across scenes until hidden or the app closes. Shows fps (last second), average and worst frame ms (last 300 frames), run hitch counts (over 33 / 50 / 100 ms) and stalls (frames over 2 s, ignored), draw calls / SetPass / triangles / vertices (`ProfilerRecorder`), total and GC memory, the cap and the display refresh rate, a CAP button that cycles 60, 61, 30 and -1 through `FrameRateSetup.SetDevOverride`, RESET and HIDE. Only frames of a run being flown count (not paused, not in a menu); each run's summary (average fps, 1 % low, worst ms, hitches, memory change, cap) is logged as `[Perf] run end` and kept on screen for the last 4 runs. Off in release builds. Checked in the Editor: overlay, gesture-free toggle, run summary. The render counters read empty in the Editor and need a check on the device; the overlay says so when they do.
  - 5d / 5e done (2026-11-28, [performance.md](technical-design/performance.md#results)): Android misses the 60 fps line (49.4 average; steady at a 30 cap), WebGL meets its average but has frames over 100 ms, memory is flat on both. The 61 cap trial changed nothing (the target stays 60); Optimized Frame Pacing was not tried. Developer verdict: playable; more play testers will report feel only. Optimisation is deferred to Beta or Full Launch (backlog #40); a possible HUD score bug seen in the screenshots is backlog #41.
  - Pass criteria (proposed, to confirm after the Editor baseline): at the 60 cap an average of at least 55 fps and a 1 % low of at least 45 on the phone, at least 50 average in the phone browser; no hitch over 100 ms outside scene loads; memory flat across retries; no visible slowdown in the 10 minute run.
  - Output: a results table in `Docs/technical-design/performance.md` (new: budgets, how to measure, results) and a ranked list of levers with the expected gain of each. Known candidates, all decided from the data and scoped as their own pass if needed: no shadow casting on buildings and obstacles, shadow distance 50 to about 30, HDR off on the `Mobile` asset, render scale 0.8 to 0.7, building triangles 25k to about 10k with the decimation tool and 5 material slots to 1 through an atlas (the method of the ground dressing), fewer ground tiles and a shorter fog end, dressing off on weak phones, bird animation cost.
  - Out of scope: any optimisation, the crash / smoke / wear VFX, other platforms, long-term telemetry.

- **Pass 6** — Crash and run-end VFX (scoped, built and playtested in the Editor 2026-11-28; Android / WebGL not checked; details in [vfx.md](technical-design/vfx.md))
  - Why: there are no effects yet; a destroyed building just vanishes. The developer imports a cartoon VFX pack first. Pack needs: Built-in Particle System (not VFX Graph, which needs compute shaders that WebGL 2 does not have), materials that work in URP, light on overdraw (soft full-screen smoke is the expensive part on a phone).
  - **Building crash burst** — debris and dust where a building is destroyed (Normal, Tough including a mistimed hit, Heal), bigger for a better crash quality. Driven from the existing crash / restore events; no physics debris, no colliders.
  - **Run-end blast** — an explosion at the plane for the endings that stop it (out of fuel, wrecked, hit the deck). Flew too high and out of bounds keep flying away with no blast (design doc, fail states).
  - **Wreck fire** (added 2026-11-28) — after the blast the plane stays on fire until the next run or the menu.
  - Prefabs picked by the developer: `CFXR Explosion 1 Variant` (burst; its smoke lifetime shortened so it does not fill the screen), `CFXR3 Hit Fire B (Air) Variant` (blast), `CFXR2 Firewall A Variant` (fire).
  - **Game Over pause** — about 1 s (unscaled time) between a blast and the Game Over screen. The final score, stats and badges are still fixed the moment the run ends.
  - **Heal vignette** — a fading green screen edge, like the red ground-warning vignette (HUD UI Toolkit, [ui.md](technical-design/ui.md)), when health is restored by either a `HealthPickup` or a Heal building (both raise `CombatEvents.Restored`). A Heal building hit that restores nothing (weak point missed, amount 0) shows no vignette.
  - Budgets (the phone already misses 60 fps): effects pooled, nothing instantiated during a run, low particle caps, few shared materials, no effect lights or shadows. Check with the perf overlay on Android and WebGL; proposed line: no clear drop from the Pass 5 numbers and no new frames over 100 ms from an effect.
  - Out of scope: plane wear smoke, pickup particle effects, bird and obstacle hit effects (deferred until after optimisation, backlog #42), new sounds, backlog #41, any gameplay or scoring change.

- **Pass 7** — Menu 3D backdrop and takeoff (scoped, built and playtested in the Editor 2026-11-28; Android / WebGL not checked; details in [menu-stage.md](technical-design/menu-stage.md))
  - Why: the main menu still draws a flat background with a captioned `plane-slot` placeholder, and PLAY cuts straight into flying. The mockup (S02, takeoff transition in [mockup-instructions.md](Mockups/mockup-instructions.md)) shows the equipped plane on a rooftop.
  - **3D backdrop** — the **main menu screen only** drops its opaque `.screen-bg`, so the 3D world fills it: the equipped plane (`PlaneVisualHost.Spawn`, [planes.md](technical-design/planes.md)) on a rooftop with an idle bob and light dust puffs, the city and sky behind, framed by a menu camera. `plane-slot` and its dev caption are deleted. Every other menu screen, the loading cover and the last-week results screen stay opaque. The title, tiles and buttons must still read against the bright sky (a light scrim if needed). `MainMenu` run on its own has no game scene behind it and still has to be usable.
  - **Rooftop** — built from art already in the project (building and city packs, a plain flat roof and a few props if needed); nothing new imported. Visual only, no colliders, same low draw call and vertex rules as the other art passes. It must not be seen or hit during a run.
  - **Takeoff** — from the menu's PLAY only, about 1.5 s, skippable with a tap: the menu UI slides off its nearest edges (about 0.25 s, staggered), the plane pulls back like a pull-back toy, squashes and launches, the camera swings in behind it and the HUD drops in. Placeholder wind-up and launch sounds from `Tools/generate_placeholder_sfx.py`.
  - **No gameplay change** — the run begins when the takeoff ends, from the same start position and speed as today: controls, fuel drain, spawning, distance and stats all start then, and nothing during the takeoff can end the run. The attempt is still spent when PLAY is accepted, before the takeoff. RETRY, restart and PRACTICE from Game Over start flying at once, with no takeoff.
  - Checks: the menu now renders the 3D scene, so compare frame rate and heat on Android and WebGL with the perf overlay (together with the Pass 6 effects, not yet checked on a device).
  - Out of scope: the Profile portrait and thumbnails, Shop thumbnails, loading key art and the share card (a later pass); other planes or a plane picker; menu music; backlog items (#43 and #41 stay in the backlog).

- **Pass 8** — Profile art and key art (scoped, built and playtested in the Editor 2026-11-28; follow-ups the same day: the 3D stage shows behind every menu screen, solid rank rows, HIGH SCORE tile and small-print plates, a hand-held drift on the menu camera, and the menu tile reads RANKS; stills and portrait in [planes.md](technical-design/planes.md#stills-and-the-profile-portrait))
  - Why: the last 3D slots are still empty boxes with dev captions (Profile portrait and thumbnails, Shop cards, loading key art), and Profile still names a plane and a crash effect that do not exist.
  - **Profile portrait** — a live slow turntable of the equipped plane (`PlaneVisualHost.Spawn`, [planes.md](technical-design/planes.md)): a small off-screen rig with its own camera into a transparent render texture, rendering only while the Profile screen is open, released when it closes. It follows a change of equipped plane. The dev caption goes.
  - **Names** (developer, 2026-11-28): the plane's display name is **Bonk 747** (a play on Boeing; its saved `Id` and asset name stay as they are) and the crash effect is **Classic Boom**. The display name is changed already.
  - **Plane thumbnails** — an Editor tool renders a still of each plane in the catalog into `PlaneDefinition.Thumbnail`. Used by the Profile's EQUIPPED PLANE card (with the plane's real name), the Shop's equipped card, and the share card.
  - **Shop** — the equipped card shows the real plane (name, a short line, thumbnail, EQUIPPED). The other plane cards become teasers: a mystery silhouette marked as coming in Beta, with no made-up names, prices or BUY buttons. The Beta tabs are unchanged.
  - **Crash FX card** — shows the real crash effect as **Classic Boom** with a still picture of the burst.
  - **Loading key art** — a still of the game's own plane crashing through a skyline, staged and rendered by an Editor tool into one texture, replacing the studio logo in the loading slot and the dev caption. Compressed, with the WebGL download size checked. The portrait rotate prompt still works.
  - **Share card** — the Profile image shows the plane still in the portrait slot and the thumbnails (an off-screen panel has no camera behind it, [share.md](technical-design/share.md)).
  - Placeholder registry and the 3D slots list in [ui.md](technical-design/ui.md) updated; no dev captions left on any screen.
  - Out of scope: new planes, buying or equipping from the Shop, currency (the coin amounts and the ID line stay placeholders), more crash effects or a picker, backlog items (#43 and #41 stay in the backlog), the device checks for Passes 6 to 8.

- **Pass 9** — Hardening, device checks and milestone close (scoped 2026-11-28; Editor sweep 2026-11-28, device checks passed and the milestone closed 2026-12-01; results and checklist in [3d-art-closeout.md](technical-design/3d-art-closeout.md); no new art or features, no backlog items folded in)
  - **Editor hardening sweep (Claude)** — from `Bootstrap`: every menu screen over the 3D stage, Practice and (when attempts are available) competitive PLAY, the takeoff with a skip, focus loss and a portrait screen, every run-end cause including hit the deck and flying off, a Tough building, both heal sources, pause / restart / quit with effects on screen, and many opens of the Profile and many retries with an eye on memory and leftover render textures. Menu framing at 16:10, 4:3 and a wide phone shape. The dev galleries, `MainMenu` and `Prototype` on their own. No new errors or warnings from the game's own code; development-only commands and the perf overlay inert in a release build. List unused imported assets (spare effect variant, the effects pack's demo folder) for the developer to decide on. Fix what is found; anything bigger than a hardening fix becomes a backlog row.
  - **Device checks (developer)** — Android APK and WebGL build, covering Passes 6 to 8, which have not run on a device: effects (including any stutter on the first explosion), the 3D menu and takeoff (frame rate, heat), the Profile turntable, loading key art, Share on both, the portrait prompt, and menu text readability on the phone. `perf_on` readings in a run and on the menu, compared with the Pass 5 numbers ([performance.md](technical-design/performance.md)). Note the WebGL build size and the load time. Claude writes the checklist before the builds.
  - **Pass line** — nothing broken or unreadable on either target, and no clear frame-rate drop in a run against Pass 5. Performance shortfalls go to backlog #40 (optimisation stays deferred) unless they make the game unplayable.
  - **Close** — results recorded, `CLAUDE.md`'s project summary brought up to date, the milestone's pass table frozen into [progress.md](progress.md), `plan.md` and `current-state.md` updated. Merging the branch into `main` is the developer's call, asked at close.
  - Out of scope: optimisation (#40), #41, #42, #43, building variety and varied weak point heights (noted in Pass 2, not done in this milestone).

No further passes are planned: Pass 9 closes the milestone.

### Milestone: Daily play structure
A real return to the menu, weekly + all-time boards, 3 attempts a day plus capped practice, server-validated scores and opt-in share. Branch `alpha-ms12/daily-play-structure`.

- **Pass 1** — Real return to the main menu
  - **1a** — Core return-to-menu flow
  - **1b** — Loading-screen cover and hardening
- **Pass 2** — Weekly + all-time boards: dashboard config and SDK spike
- **Pass 3** — `LeaderboardService` rework
  - **3a** — Service data layer
  - **3b** — Submit path
  - **3c** — Wiring and close-out
- **Pass 4** — Archived weeks and Last week's results
  - **4a** — Service archive reads
  - **4b** — Leaderboard screen archived weeks
  - **4c** — Last week's results flow
  - **4d** — Close-out docs
- **Pass 5** — Daily attempts and practice core
  - **5a** — `DailyPlay` service
  - **5b** — Menu
  - **5c** — In run (HUD line, restart confirm, RETRY)
  - **5d** — Close-out docs
- **Pass 6** — Game Over made real
  - **6a** — Rows, notes and rank status from real attempts
  - **6b** — PRACTICE start and the LEADERBOARD deep link
  - **6c** — Close-out docs
- **Pass 7** — Cloud Code validation and server-time enforcement
  - **7a** — Spike in a separate `dev` environment: package, minimal scripts, Cloud Save lock, board writes from a script, revoking client writes
  - **7b** — Server scripts: `StartRun`, `SubmitScore`, `GetDailyState`, `DevSetState`
  - **7c** — Client server layer: `DailyServer`, server clock, server-held attempts in `DailyPlay`
  - **7d** — Menu and run starts: offline state, async PLAY, restart / RETRY through `StartRun`
  - **7e** — Ticketed score submit and the Game Over messages
  - **7f** — Close-out docs
- **Pass 8** — Share to socials (opt-in)
  - **8a** — Share card rendering (score card and rank card to a PNG)
  - **8b** — Android share sheet
  - **8c** — WebGL download
  - **8d** — Wiring: `ShareService` and the three SHARE buttons
  - **8e** — Close-out docs
- **Pass 9** — Hardening, device checks and close-out
  - **9a** — Editor hardening sweep (and the cold-start retry, #37)
  - **9b** — Server go-live preparation (environment by build type)
  - **9c** — Device checks and the score bound (#36)
  - **9d** — Docs refresh and milestone close

### Milestone: Player profile & run stats
Display name and rename, persisted lifetime stats, per-run stats feeding Game Over, NEW BEST detection and badges. Branch `alpha-ms13/player-profile-and-run-stats`.

- **Pass 1** — Local stats store (lifetime stats persisted)
- **Pass 2** — Per-run stats and NEW BEST on Game Over (replaces `GameOverPlaceholderData`)
- **Pass 3** — Profile screen real stats (replaces `ProfilePlaceholderData`)
- **Pass 4** — Display name persistence and moderation
- **Pass 5** — Badges (11 tiered badges, a hidden one, tap popup, Game Over toast, hidden-badge pip)
- **Pass 6** — Badge UI changes: an Achievements screen, picked badges on the Profile ([plan in badges.md](technical-design/badges.md#pass-6-plan-badge-ui-changes))
  - **6a** — Plan the new badge UI
  - **6b** — Badge picks store (picked set, default, persistence)
  - **6c** — Profile badge card (picked tiles, bigger tiles, two-line ellipsis, chevron header)
  - **6d** — Achievements screen (route, list, rows, pips, popup)
  - **6e** — Pick mode
  - **6f** — Hardening, share card, galleries, docs
- **Pass 7** — Hardening, device checks and close-out
  - **7a** — Editor hardening sweep (edge cases of stats, name, badges, Achievements)
  - **7b** — Device checks (Android and WebGL)
  - **7c** — Docs and milestone close

### Milestone: Coin economy
*(completed 2026-12-04; pass table in [progress.md](progress.md#milestone-coin-economy--completed))* Earn, save and show real coins; the shop and unlocks stay in Beta. Branch `alpha-ms15/coin-economy`. Rules in [design-doc.md](design-doc.md#coins-decided-2026-12-01-landed-2026-12-04).

- **In scope:** coins from perfect crashes (Normal and Tough) and from separately spawned coin pickups; on-device balance and lifetime total; real amounts in place of the placeholders, fed into `RunStats.Coins` (the COIN STASH badge, and with it ALL STAR).
- **Backlog folded in:** #41 (score counting after the run ends, fixed first), #48 (pickup and bird heights) and #49 (health pickup collider), so both kinds of pickup are set up together.
- **Out of scope:** a coin building, coins adding to score, the shop and unlocks, server-saved coins. The attempt and practice caps stay un-monetized.
- **Pass 1** — The #41 post-run scoring fix and coin earning (tunable payouts, balance and lifetime total saved)
- **Pass 2** — Coins on screen (crash popup, Game Over, share image, menu, Profile, Shop)
- **Pass 3** — Coin pickups and pickup tuning (#48, #49)
- **Pass 4** — Hardening, device checks and milestone close

### Milestone: Backlog and Alpha close-out
*(scoped 2026-12-04, all five passes)* Works through the open backlog items worth doing before Beta and closes the Alpha phase: docs refresh, device checks on Android and WebGL, and a go/no-go for starting Beta. Branch `alpha-ms16/backlog-and-closeout`.

- **Backlog folded in:** #32 to #36, #38, #39, #44 to #47, #51 to #55.
- **Out of scope:** #19 to #21 (spawning design; if any is taken in after all, it lands before Pass 4 because it moves scores), #23, #24, #40 (performance, deferred), #42 (waits on #40), #43, #50.
- **Pass 1** — Scoring: end-of-run score bonus, stricter perfect streak and Game Over cards (#55), x10 combo cap (#53), tap to skip Game Over (#54), and how distance is shown (#38). Rules in [design-doc.md](design-doc.md#end-of-run-score-bonus-decided-2026-12-01-built-2026-12-04)
- **Pass 2** — Bugs, touch and menu feedback: doubled loading screen (#44), BOOST press turning into the joystick (#45), joystick dead zone (#46) then joystick feel (#47), always-visible joystick (#33), invert steering in the pause popup (#32), attempts / practice chip tap info (#34), minimum visible duration for network checks (#35)
- **Pass 3** — Building collapse: a destroyed building falls or sinks instead of vanishing (#52)
- **Pass 4** — Tuning from real runs made after Pass 1: badge tiers (#39) and the server score bound (#36)
- **Pass 5** — Release and close-out: real links, credits and share link, release against `production` after a check for old test scores (#51), docs refresh, Android and WebGL checks, go/no-go for Beta
  - **2026-12-14:** milestone closed, device checks passed, no public release. The Alpha stays a closed testing build and `production` is not used until Beta's [Cloud save and optional sign-in](#milestone-cloud-save-and-optional-sign-in) lands.
  - **5a Credits, links and share text** — coded 2026-12-06: `CreditsContent` filled in (studio name, itch.io / Instagram / YouTube / X, thanks, the two biggest art packs plus the Unity Asset Store, the music line dropped because the game has no music), SUPPORT THE DEV opens the game page, and the game page is on every share text (`ShareCardData.GAME_URL`).
  - **5b Production server** (developer, dashboard and Deployment window) — the go-live checklist in [leaderboard.md](technical-design/leaderboard.md#environments-and-go-live-daily-play-structure-pass-9b), and clear old test scores from both `production` boards first (the all-time board never resets, and scores from before the x10 cap and the end-of-run bonus do not compare).
  - **5c Release builds** (developer) — a release Android APK (package id, signing, version code) and a release WebGL build (compression for the itch.io page), both with Development Build off so they use `production`; and the itch.io page's generative AI disclosure form (the developer's answers).
  - **5d Device checks** (developer) — the release-build list in [leaderboard.md](technical-design/leaderboard.md#device-checks-daily-play-structure-pass-9c) plus what this milestone changed: the score bonus and Game Over cards, tap to skip, the touch fixes and resting joystick on WebGL too, the building collapse (frame rate with buildings still falling), the retuned badges. The checklist is in [backlog-closeout.md](technical-design/backlog-closeout.md).
  - **5e Docs refresh and go/no-go** — a docs sweep (`CLAUDE.md`'s "only partly scoped" line, `plan.md`, `current-state.md`, `design-doc.md`, the freeze of this milestone's table in `progress.md`), then the go/no-go for starting Beta.

## Phase: Beta

### Milestone: Shop, currency, economy
*(2026-12-01: earning and saving coins moved to Alpha, see [Coin economy](#milestone-coin-economy); the shop and unlocks stay here.)* Unlockable planes, crash effects and skins funded by the in-game currency; the attempt and practice caps stay un-monetized. To decide here: server-saved coins, and whether balances earned before the shop carry over.

### Milestone: Cloud save and optional sign-in
*(scoped 2026-12-14; comes before any public release)* An optional account and cloud save, so progress survives a wiped browser and follows the player between web and Android. Why: a web player's coins and progress sit in the browser with the anonymous player, so a WebGL update could lose them and they could never move to the paid app. Branch `beta-ms17/cloud-save-and-sign-in`. No backlog items folded in. Rules in [design-doc.md](design-doc.md#accounts-and-cloud-save-decided-2026-12-14-not-built-yet).

- **Pass 1** — Spike in `dev`: web storage across two itch.io uploads (and the fix if it is lost), Username/Password on an anonymous player and a second device, Cloud Save package and write lock in WebGL, masked text fields on a phone browser; results in `technical-design/cloud-save.md`
- **Pass 2** — Local save snapshot: one versioned export / import / clear over the synced data, and clearing of the account-bound caches (stored board bests, last-week version, name sync, server attempt state)
- **Pass 3** — Account and sync service: create, sign in, sign out, upload and download, write lock, offline retry, conflict detection
- **Pass 4** — Account UI: ACCOUNT card on the Profile, create and sign-in forms, the pick-a-save screen
- **Pass 5** — Delete account (save data too; leaderboard entries are anonymised, a script cannot remove them) and the privacy policy
- **Pass 6** — Hardening, release checks and close: web and Android cross-device checks, progress survives a new upload, the go-live steps below

Before the page goes public (Pass 6; making it public is the developer's call): deploy the current scripts and policy to `production`, enable the Username/Password provider there, clear test entries from both boards, fill in the itch.io generative AI disclosure if it is not done, check that the privacy policy link opens, and repeat the release-build checks.

### Milestone: How to Play tutorial
*(completed 2026-12-30; pass table in [progress.md](progress.md#milestone-how-to-play-tutorial--completed))* A playable guided run replacing the menu's placeholder entry, offered once on a new player's first PLAY, with a taunting version for players who skipped it. **Done when** a new player can learn every core mechanic by flying it, on Android and WebGL, and it changes no saved progress, attempt or practice time. Branch `beta-ms18/how-to-play-tutorial`. No backlog items folded in (#56 to #58 stay open). Rules in [design-doc.md](design-doc.md#how-to-play-tutorial-decided-2026-12-23-built-2026-12-30).

- **Pass 1** — Tutorial run mode: HOW TO PLAY starts a tutorial run and leaving it returns to the menu; nothing is spent, recorded, submitted or banked (`DailyPlay.RunCountsAsAttempt` is true for every mode but practice today, so it has to change), the menu keeps its COMPETITIVE / PRACTICE tab, and fuel, health, ground, ceiling and side bounds cannot end the run
- **Pass 2** — Lessons: a step sequence with scripted spawning in place of the random spawner, success detection per step, and a missed step repeating
- **Pass 3** — Guide UI: the prompt panel, highlights on the HUD controls, touch and keyboard wording, and a way out at any time (the finish popup landed in Pass 2)
- **Pass 4** — First-PLAY offer and the taunt: the one-time offer, the skipped and finished flags, the HOW TO PLAY popup (filler line) and the second set of guide text
- **Pass 5** — Hardening, Android and WebGL device checks, and milestone close

Out of scope: new mechanics or art, a rewards payout, a written rules screen, tutorial text in other languages.

### Milestone: Release readiness
*(completed 2027-01-01; pass table in [progress.md](progress.md#milestone-release-readiness--completed))* Fixes the known bug and the rough edges found in play before any public release, without going live. **Done when** the backlog items below pass on Android and WebGL. Branch `beta-ms19/release-readiness`. **Backlog folded in:** #57, #58, #61 to #63, #67 to #70.

- **Pass 1** — Save-pick bug (#63)
- **Pass 2** — Pause popup: sensitivity and joystick size sliders, two-column layout (#67)
- **Pass 3** — Buildings rise from the ground (#68) and bird flocks in place of the single bird (#69)
- **Pass 4** — Text: the developer's How to Play lines (#61), the password warning (#57) and keyboard hint (#58). Added by the developer with the lines (2027-01-01): teasing miss tags, the 9th-miss send-back and two hidden tutorial badges, and backlog #62 (every replay teases)
- **Pass 4c** — Sign-in reminder popup (#70, developer request 2027-01-01)
- **Pass 5** — Hardening, Android and WebGL device checks, and milestone close ([release-readiness.md](technical-design/release-readiness.md))

Out of scope: the itch.io go-live and anything on the `production` server (#60), account options in Settings (#56), the How to Play extras (#64 to #66).

### Milestone: Android paid build
*(not yet scoped)* Android APK sold as a paid app, WebGL stays free; the paid build unlocks extra cosmetics only, no gameplay, attempt or leaderboard difference. See design-doc section 11.

### Milestone: Easter eggs
*(not yet scoped)* Secrets hidden in the game that the player finds by playing, each unlocking a hidden badge (the hidden-badge system lands in Player profile & run stats Pass 5, so an egg only needs to call it).

## Phase: Full Launch

### Milestone: Polish pass
Polished, complete version of everything above.

- Hidden badge unlock animation (until then a pip on the badge tile and the menu's PROFILE chip is the cue; see [badges.md](technical-design/badges.md))
