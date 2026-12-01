# Score System

`ScoreSystem.cs` (`Assets/_Project/Scripts/Score/ScoreSystem.cs`), namespace `Opoint8182.Score`. Sibling component on the `Plane` prefab root alongside [FuelSystem](fuel-system.md) and [HealthSystem](health-system.md) — same location convention as the other two player-resource systems, even though score doesn't touch physics or end the run, so it skips their `[RequireComponent(PlaneController/Rigidbody)]` and run-ended guard entirely.

## Formula (Milestone 3 Pass 3)

Each crash scores the building's own `ScoreValue` (see [building-crash-system.md](building-crash-system.md#scoring-milestone-3-pass-3)) plus a quality-scaled bonus up to another full `ScoreValue` on a perfect weak-point hit, all multiplied by the current combo multiplier:

```
bonus      = round(quality * scoreValue)
crashScore = (scoreValue + bonus) * multiplier
newScore   = currentScore + crashScore
```

A body hit (`quality = 0`, per the crash-quality formula's "no partial-credit zone off the weak point") scores just the base `scoreValue`. Subscribes to [`CombatEvents.Crashed`](common.md#combatevents-milestone-core-systems-refactor-pass-1) (`Action<ICrashSource, float, bool>` — source, quality, `countsForCombo`) — not a per-instance `Building.Crashed` event or a hand-wired array; see "Multiple sources" below.

## Fixed once the run ends (Coin economy Pass 1)

`ScoreSystem` ignores `Crashed`, `DamageDealt` and `EntityCulled` once `GameManager.IsRunActive` is false, so the HUD score always matches the recorded and submitted one (backlog #41). This matters inside a single hit, not only for a plane flying off: a mistimed tough hit raises `DamageDealt` **before** `Crashed`, so when that damage kills the plane, `EndRun` has already taken its snapshot by the time the crash arrives, and it used to add the building's base score (times the multiplier) to the HUD. The combo window still ticks down after the end, which changes no score. A game scene without a `GameManager` scores as before.

## Combo multiplier

A stepping multiplier, not a flat per-crash bonus:

- **Chain count.** Every crash where `countsForCombo` is true increments `m_chainCrashCount` and refreshes a countdown timer to `m_comboWindow` (default 3s).
- **Combo streak (Player profile & run stats Pass 2).** `ComboStreak` (public getter, `ComboStreakChanged` event) counts the crashes that fed the combo in a row, with no cap: +1 for every crash with `countsForCombo`, back to 0 on a **hazard hit** (any `DamageDealt`: obstacle, bird, or a mistimed tough hit) or a **missed building** (a normal or tough building culled behind the plane). Both reset it whether or not the combo timer is running (unlike the timer penalties, which are no-ops with no combo). The combo window **lapsing does not reset it**: that only steps the multiplier down and resets the chain count, so a quiet stretch with nothing to crash does not cost the streak. A mistimed tough hit does not feed the streak (`countsForCombo` false) and breaks it (it deals damage, same rule as any hazard), although the building still counts as flattened. `HealBuilding` raises no `Crashed`, so it never feeds the combo or the streak; if it ever does, it counts like any other. The run's best streak is the BEST COMBO stat ([player-stats.md](player-stats.md)); the multiplier is capped, the streak is not.
- **Tiers.** `m_comboStepSizes` (`{1, 2, 3}` as serialized on `Plane.prefab`, which is what the game uses, so x4 takes 6 chained crashes; the `{3, 5, 8}` in the code is only the default for a new component) is how many chained crashes are needed to advance from the current multiplier to the next — indexed by `multiplier - 1`, so tiers can require different counts as the multiplier climbs. Crossing the current tier's threshold increments the multiplier and resets the chain count toward the next tier. The multiplier is hard-capped at `1 + m_comboStepSizes.Length` — once the list is exhausted, further crashes keep scoring at the max multiplier but stop climbing.
- **Timeout steps down one tier at a time, doesn't reset straight to x1.** If the window lapses with no new crash, the multiplier drops by one tier (chain count resets to 0) and, if it's still above x1, the countdown restarts for another full `m_comboWindow` — so an idle player decays x4 → x3 → x2 → x1 one tier per window rather than dropping once and parking at 0. `Update()` ticks the timer down every frame via a shared `Tick`/step-down path.
- **Hazards eat the timer, don't step it down directly.** Subscribes to `CombatEvents.DamageDealt` (`Action<IDamageDealer, float>`) — any hit (`ObstacleBuilding`/`BirdHazard`/mistimed tough-building) subtracts `m_hazardTimerPenalty` (default 1.5s) from the remaining combo timer through the same `Tick` path, guarded so it's a no-op when no combo is currently running (`ComboTimer.Value <= 0f`). Can trigger an immediate step-down if it crosses zero rather than just silently going negative.
- **Missing a building also eats the timer (Difficulty ramp, Pass 3).** Subscribes to [`SpawnEvents.EntityCulled`](spawning.md#difficulty-ramp-pass-2) (`Action<SpawnedEntity>`) — fires only when `SpawnManager` despawns an instance for falling behind the plane unhit, never for a hit-destroy, so "an unhit building was culled" is already the exact signal needed. `HandleEntityCulled` filters to `SpawnKind.BuildingNormal`/`BuildingTough` only (missing an `ObstacleLarge`/`BirdSmall`/`HealthPickup` is the intended, non-punished outcome — obstacles are "avoid, not crash" by design) and subtracts `m_missedBuildingTimerPenalty` (default 1.5s, a separate tunable from `m_hazardTimerPenalty` — missing a building and getting hit by a hazard are different mistakes, may want different weight later) through the same guarded `Tick` path. Also fires a `Debug.LogWarning` for in-editor confirmation during tuning. This resolves backlog #7 (`progress.md`), which had been blocked on a spawner existing to know "a building existed and wasn't hit."

`MultiplierValue` (`ObservableInt`, same lazy-construction idiom as `Score`) exposes the current tier, and `ComboTimerValue` (`ObservableFloat`, raw seconds remaining) + `ComboTimerFraction` (computed, same shape as `FuelSystem.FuelFraction`) expose the countdown — both for the HUD's combo sticker ([`HudPresenter`](ui.md#gameplay-hud)). The countdown is pushed every frame via `Tick`, same as the multiplier/chain-count logic it's part of.

## `PointsAwarded` event (UI/art pass, 4e)

`public event Action<int, ICrashSource, bool> PointsAwarded` is raised from `HandleCrashed` right after the score changes: the points added (base + quality bonus, times the multiplier at that moment, i.e. exactly what `Score` grew by), the crashed `ICrashSource` (its `WorldPosition` is the impact point; the event passed only that point before Coin economy Pass 2, and the HUD also needs the source to show what it paid, see [coins.md](coins.md#where-coins-show-pass-2)), and `perfect` (`quality >= 1`). It fires for every crash, including a mistimed tough building (base score, `countsForCombo` false). It carries no scoring logic: the HUD (`HudPresenter`) turns it into a floating `+N` popup at the impact point. Score and combo maths are unchanged.

## Multiple sources, not a single hardcoded reference

`ScoreSystem` has no per-source array (`m_buildings`, `m_hazardBehaviours`, etc.) — every building/hazard/obstacle raises into the static [`CombatEvents`](common.md#combatevents-milestone-core-systems-refactor-pass-1) bus and `ScoreSystem` subscribes once, regardless of how many instances exist or whether they're hand-placed or spawned at runtime. This is what let Pass 1's `SpawnManager` (see [spawning.md](spawning.md)) start `Instantiate`-ing buildings/hazards with zero changes needed here — the "static/global event, no per-instance registration" design the "Core systems refactor" milestone introduced was built with exactly this future use in mind.

## Value storage — `ObservableInt`

`TripleA.Utils.Observables.Primaries.ObservableInt` — same package, same shape as `ObservableFloat`/`ObservableBool`. Both `Score` and `Multiplier` are lazily constructed for the same Awake-ordering reason as `FuelSystem.Fuel`/`HealthSystem.Health`.

## UI

The score number, combo sticker and impact popups are driven by [`HudPresenter`](ui.md#gameplay-hud) (UI/art pass, Pass 4), which replaced the old `ScoreUI`: it subscribes to `ScoreValue`, `MultiplierValue`, `ComboTimerValue` and `PointsAwarded` and pushes plain values into `HudView`.
