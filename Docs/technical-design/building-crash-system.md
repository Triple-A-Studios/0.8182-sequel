# Building & Crash System

`Building.cs` (`Assets/_Project/Scripts/Building/Building.cs`) and `WeakPoint.cs` (`Assets/_Project/Scripts/Building/WeakPoint.cs`), namespace `Opoint8182.Building`.

## Collider / marker split

The building has one `BoxCollider` — a trigger (`m_IsTrigger: 1`, Pass 5) rather than a solid collider — plus a plain `WeakPoint` marker component (no collider of its own) on a child object. `Building.OnTriggerEnter` compares the closest point on the plane's own `CapsuleCollider` to the marker's world position (`other.ClosestPoint(m_weakPoint.Position)`) against a tunable `hitRadius`.

This is a *replacement* of the building's one collider, not a second, inset trigger collider stacked on top of a still-solid main collider (an idea earlier passes considered and rejected) — that idea was dropped because Unity doesn't guarantee ordering between a solid collision and an overlapping trigger event in the same physics step, and an inset trigger risked becoming a hole the plane could clip through. Pass 5 sidesteps that hazard entirely by not having two colliders to order in the first place: the single existing `BoxCollider` just stops being solid.

Hierarchy is flexible — nesting the weak point under a `Visual` wrapper (matching `Plane.prefab`'s physics/visual split) works fine, since both the distance check and the alignment check operate on world-space `transform.position`/`transform.forward`, independent of hierarchy depth.

## Trigger-based detection (Pass 5)

**Resolved bug:** the plane visibly stopped for one frame on crash before `Destroy` ran (`Docs/progress.md` backlog). Cause: with a solid `BoxCollider` on `Building` and no `Rigidbody` on it, PhysX resolved the collision response (clamping the plane's dynamic `Rigidbody` velocity against the static building) *before* dispatching `OnCollisionEnter` that same physics tick — and `Destroy` doesn't pull the collider out of the physics world until end of frame, so that tick's stop was already baked in. `PlaneController.FixedUpdate` unconditionally overwrites velocity from input every tick with no momentum carried over, so the very next tick snapped velocity back — the stutter was exactly that one-tick gap.

Fix: `Building`'s `BoxCollider` is now a trigger. Trigger overlaps skip collision resolution entirely, so PhysX never applies a stopping impulse to the plane on contact — there's nothing left to cause the stutter. `Building.OnTriggerEnter(Collider other)` replaces `OnCollisionEnter(Collision collision)`, with two substitutions for data a `Collision` provided that a `Collider` doesn't:

- **Impact velocity:** `other.attachedRigidbody.linearVelocity` replaces `collision.relativeVelocity`. The building has no `Rigidbody` (static as far as PhysX is concerned), so its velocity is always zero — `relativeVelocity = velocityPlane − velocityBuilding` collapses to exactly the plane's own velocity, so this is an exact equivalent, not an approximation. It also reads the plane's live, un-clamped, input-driven velocity, since there's no resolution step to worry about pre/post-impact anymore.
- **Contact point** (for the weak-point distance check): `other.ClosestPoint(m_weakPoint.Position)` replaces `collision.GetContact(0).point` — the closest point on the plane's `CapsuleCollider` surface to the weak point, standing in for "how close did the plane's body get."

This doesn't apply to [`ObstacleBuilding`](obstacle-system.md) — it never calls `Destroy`, so there's no destroy-timing race for it, and its solid collider is intentional (the plane should feel a real physical obstruction from it).

## Crash-quality formula

```
impactVelocity = plane.attachedRigidbody.linearVelocity
speed01        = Mathf.Clamp01(impactVelocity.magnitude / referenceMaxSpeed)
quality        = hitWeakPoint ? speed01 : 0f
```

`referenceMaxSpeed` (tunable per building) is the speed at/above which quality maxes out — set above the plane's default cruise speed since no boost exists yet in Milestone 1. A hit at/above `referenceMaxSpeed` scores 1.0 ("perfect crash"). A hit on the building's body outside `hitRadius` is still a valid, physical crash but scores `0` — the design doc ([Docs/design-doc.md](../design-doc.md)) only defines the quality metric "into" the weak point; no partial-credit zone is invented for a body hit.

**Pass 2 (Movement & fail-state rework) dropped the angle-alignment term** (`dot(impactVelocity, -weakPoint.OutwardNormal)`) that used to multiply into `speed01`. Cause: Pass 1 made pitch purely cosmetic (see [movement.md](movement.md)), so the visual angle a player aims with no longer reliably matches the real impact velocity direction, making angle-precision unreadable by feel. Quality is now speed-only, gated on hitting the weak point radius at all — `WeakPoint.OutwardNormal` was removed as dead code along with it.

## Seam for later passes

`Building` fires `public event Action<float, int> Crashed` — crash quality plus the building's own `m_scoreValue` (see [Scoring](#scoring-milestone-3-pass-3) below) — immediately before destroying itself (`Destroy(gameObject)`, no VFX — deferred to the Feel Polish milestone). A `Debug.Log` surfaces the quality result too (historical - fuel/score both consume it directly now). The `_lastCrashQuality`/`_lastHitWeakPoint` Alchemy `[ShowInInspector]` debug fields this section used to mention were removed in Pass 6 (Movement & fail-state rework) — see [current-state.md](../current-state.md) — the project no longer uses Alchemy's `[ShowInInspector]`/`[ReadOnly]` for debug-only variables; the Inspector's own Debug mode covers that need instead.

## Building types (Milestone 2 Pass 1)

`BuildingType.cs` (`Assets/_Project/Scripts/Building/BuildingType.cs`) defines `Normal`/`Tough`. `Building.m_buildingType` picks the variant; `Tough` additionally needs `m_toughBreakSpeed` cleared by the impact velocity's magnitude before it will break at all — checked unconditionally (both weak-point and body hits), before the quality/refuel calculation runs. Below the threshold, `OnTriggerEnter` deals `m_toughHitDamage`, raises `Crashed` with `quality: 0f` and `countsForCombo: false`, and destroys the building anyway — a mistimed tough hit was reworked in Pass 3 to always break the building with base score rather than let it survive (see [Damage dealing](#damage-dealing-milestone-2-pass-3) below). Every branch of `Building.OnTriggerEnter` destroys the building; there is no surviving-building case. (Pass 5, Movement & fail-state rework, also dropped the physical bounce this section used to describe — the collider is a trigger now, so there's no solid-collider response left even for the instant before `Destroy` takes effect; see [Trigger-based detection](#trigger-based-detection-pass-5) above.)

Boost (Milestone 2 Pass 2) raises the plane's real speed via `PlaneController.SpeedMultiplier` rather than exposing a dedicated "is boosting" flag — the gate here is a plain impact-speed threshold, reusing the same impact velocity the crash-quality formula already computes. Boosting is simply the practical way to clear `m_toughBreakSpeed`; no rework was needed here when that pass landed.

`Building_Tough.prefab` (`Assets/_Project/Prefabs/Buildings/`) duplicates `Building_Normal.prefab` with `m_buildingType: Tough` and a distinct placeholder material (`Mat_Building_Tough.mat`, dark red tint) — no new art asset, just a different `_BaseColor`. One instance is manually placed in `Prototype.unity` alongside `Building_Normal`.

**Resolved (Milestone 3 Pass 1):** [`FuelSystem`](fuel-system.md) and [`HealthSystem`](health-system.md) previously each hardcoded a single source reference (a Milestone-1 scaffold constraint), so only `Building_Tough` ever refueled/damaged the plane and `Building_Normal` had no subscribers. Both systems now take arrays and subscribe to every entry, mirroring [`ScoreSystem`](score-system.md)'s pre-existing `Bldng[] m_buildings` pattern — see fuel-system.md's "Multi-source wiring" section.

## Heal building (Alpha "MVP bug fix" milestone, Pass 5)

`HealBuilding.cs` (`Assets/_Project/Scripts/Building/HealBuilding.cs`), prefab `Building_Heal.prefab` (duplicate of `Building_Normal` with a green material). Backlog #15. Implements [`IRestorer`](common.md), **not** `ICrashSource`/`IDamageDealer` — so it never fires `CombatEvents.RaiseCrashed`, meaning no refuel, no score, no combo contribution.

`OnTriggerEnter` repeats `Building`'s trigger-based weak-point test and speed-only quality (`hitWeakPoint ? Clamp01(speed / m_referenceMaxSpeed) : 0`), then fires `CombatEvents.RaiseRestored(this, quality * m_maxRestoreAmount)` (default 35, equal to a Tough mistimed hit's damage) and destroys itself. A weak-point miss heals zero (developer decision). `PlayerManager.HandleRestored` → `HealthSystem.Heal` (clamps to max) consumes it unchanged. The ~10 lines of weak-point/quality math are duplicated from `Building` rather than extracted. Spawned via `SpawnKind.BuildingHeal`; [`ScoreSystem`](score-system.md)'s missed-building filter only matches `BuildingNormal`/`BuildingTough`, so an unhit heal building doesn't penalize the combo timer.

## Damage dealing (Milestone 2 Pass 3)

`Building` implements [`IDamageDealer`](common.md) (`Assets/_Project/Scripts/Common/IDamageDealer.cs`): a `Damage` property backed by its own `m_toughHitDamage` tunable, and `public event Action<float> DamageDealt`, fired with that value from the same `!canBreak` branch described above, right before the early `return`. A mistimed tough-building hit is a distinct outcome from `Crashed` (broke, refuel), so it gets its own event rather than overloading `Crashed` with a zero/negative quality value.

Damage tuning lives here, on the source, rather than on whatever receives it — [`HealthSystem`](health-system.md) is the only current subscriber, but it has no idea the damage came from a building specifically; it just reacts to `IDamageDealer.DamageDealt`. A future damage source (large obstacle buildings, hazards) only needs to implement the interface — no changes needed on the receiving end.

## Scoring (Milestone 3 Pass 3)

`m_scoreValue` (default `10` on `Building_Normal`, `20` on `Building_Tough`) is a plain per-instance tunable, same "lives on the source" treatment as `m_toughHitDamage`/`m_referenceMaxSpeed` — exposed as `public int ScoreValue`. It's carried on `Crashed` alongside `quality` rather than requiring [`ScoreSystem`](score-system.md) to look it up separately, since a shared `Action<float, int>` subscriber (one handler for every building in an array, see `ScoreSystem.m_buildings`) has no other way to know which specific instance fired without per-instance closures. [`FuelSystem`](fuel-system.md) also had to widen its `HandleCrashed` signature to match even though it only uses `quality` — flagged as exactly the kind of coupling the planned "Core systems refactor" milestone exists to remove.

## Collapse (Backlog and Alpha close-out Pass 3, backlog #52)

A hit building slams into the ground instead of vanishing. `Building.OnTriggerEnter` (both branches) and `HealBuilding.OnTriggerEnter` call `BuildingCollapse.Begin(gameObject)` where they used to call `Destroy`; the "destroys itself" wording above now means this. `Begin` takes the building out of play in the same call: all its colliders are disabled (it cannot be hit twice) and its `SpawnedEntity` is released, so the spawner drops it without an `EntityCulled` (it never counts as missed, see [spawning.md](spawning.md)). It then adds a `BuildingCollapse` that moves the model with scaled time (pause and hit-stop hold it) and destroys the object at the end. The combat events are raised before it starts to move, so listeners still read the weak point where it was hit. No prefab changes.

**Exception, the hit that ends the run:** when a mistimed tough hit empties health (or fuel), the building is left as it is, standing with its collider on, so the stopped, burning plane stays against it instead of hanging in mid air. `Building` asks `PlayerManager.IsRunEnded` after raising `DamageDealt`, which has ended the run by then if it is going to.

Numbers are in `Resources/BuildingCollapseTuning` (`Tools > Building Collapse > Select Tuning`; changes apply at once, in Play too), as tuned by the developer: 28 units down in 1 s, fast off the mark, with a 0.35 sideways judder that fades out. Pass 3 also built a sideways topple to compare; the developer kept the slam and the topple was removed.

Why the start has to be quick: the plane flies straight on at 25 (40 boosting) and the camera trails 10 behind, so whatever is still above the flight line is flown through about 0.4 s (0.25 s) after the hit.

## Rise on spawn (Release readiness Pass 3, backlog #68)

A new building comes up out of the ground instead of appearing: the slam the other way round. `SpawnManager.Spawn` calls `BuildingRise.Begin(instance)` for the three building kinds and the large obstacle, random and tutorial spawns alike. `Begin` sinks the object by `Depth` at once and `Update` raises it back, fast out of the ground and settling, with the same judder as the slam; the component removes itself when the building is in place. Scaled time, so pause holds it. The building is in play the whole time, colliders on: at 100 ahead it is standing long before the plane arrives (1 s is 25 units, 40 boosting). `BuildingCollapse.Begin` removes a rise that is still running.

`BuildingCollapseTuning` holds `m_riseSeconds` (1); `Depth` (28, the models are 25.3 tall) and `Shake` are shared with the slam. In the tutorial the first-time briefing panel waits for the rise to finish ([tutorial.md](tutorial.md#guide-ui-pass-3)).

## Building art (3D art pass, Pass 2)

The cube placeholders are replaced by one pack model shared by all three types. The collider, the weak point and the crash code did not change in kind; the numbers below did. The placeholder colours above (`Mat_Building_Tough` dark red, the green heal material) are superseded by the tint, and red now belongs to `Obstacle_Large`.

- **Model:** Mellow Fox "Versatile Building Kit" Building 4, decimated to about 25,000 triangles (the pack's models are 100k-370k, too heavy for Android / WebGL; 8,000 tears holes in the facade) with [Tools/decimate_building_mesh.py](../../Tools/decimate_building_mesh.py) into `Assets/_Project/Art/Models/Buildings/Decimated` (Buildings 2, 3, 13 and 15 are decimated there too, spare for a later variety pass). The pack has no textures: flat material colours, five material slots, so a building is 5 draw calls and about 43k vertices.
- **Hierarchy (all three prefabs):** root (`Building` or `HealBuilding`, one trigger `BoxCollider`), `Visual` at the origin, the model child offset and scaled so its base is at the root (ground) and it is centred in the box, and the `Weakpoint` marker. Colliders on the model were removed: a solid collider brings back the Pass 5 one-frame stop.
- **Collider:** 6 x 20 x 8, centre y 10 (base on the ground). The mesh is bigger than the box on purpose (ledges, windows, antennas and the top floors must not collide), so a plane flying in the top ~5 units passes through the roof without crashing.
- **Weak point:** centre of the -Z face (z -4), height 10, red-orange disc (2 across, 0.2 thick; Tough 1.5), `m_hitRadius` 2 (was 1.5). Later passes vary the height per building so the player steers up and down as well as sideways; the hit test only reads the marker's world position, so that needs no code change.
- **Weak point art (developer, 2026-11-28):** the flat disc is replaced by a bullseye, `Prefabs/Misc/WeakpointVisual.prefab` (`Models/Misc/Meshes/Weakpoint.fbx`, 92 triangles, `Mat_Weakpoint`, `Tex_Weakpoint_base`, Max Size 256 since Coin economy Pass 3), used by the three building prefabs. No collider on it. The `WeakPoint` component now comes from this prefab, with `m_hitRadius` **1.7** on all three buildings (was 2; this replaces the disc sizes and radius in the line above). The health pickup's visual prefab moved to `Prefabs/Misc/HealthPickupVisual.prefab`.
- **Type cue:** [BuildingTint](../../Assets/_Project/Scripts/Building/BuildingTint.cs) tints material slot 4 (`Mat_Building4_body`): Normal light grey, Tough orange (made more orange than the earlier yellow in Coin economy Pass 3, so it does not read like a coin), Heal green, set in the Inspector. At run time the slot gets a tinted copy made once per colour and shared by every building (no per-building material, the SRP Batcher still batches); in the Editor a `MaterialPropertyBlock` previews the colour and nothing is saved into the prefab or material. The material slot order must be the same on all three prefabs.
- **Open for the device check:** shadow casting is still on for buildings, and the vertex count may need cutting (smoothing angle, fewer triangles, fewer material slots).
