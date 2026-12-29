# How to Play tutorial

The playable tutorial of Beta's [How to Play tutorial](../plan.md#milestone-how-to-play-tutorial) milestone. The rules are in [design-doc.md](../design-doc.md#how-to-play-tutorial-decided-2026-12-23-not-built-yet). Only the run mode (Pass 1) exists so far: a tutorial is an endless run over the normal random spawner until Pass 2 adds the lessons.

## Run mode (Pass 1)

- **`RunMode.Tutorial`** (`DailyPlay`). `BeginRun` never refuses it, needs no server and spends nothing. `RunCountsAsAttempt` is true only for `Competitive` and `None` (a scene opened on its own). `LastMode` skips the tutorial, so the menu comes back on the tab it was on.
- **Start:** the menu's HOW TO PLAY row calls `MainMenuController.OnHowToPlayClicked`, then the same `LaunchRun` (rooftop takeoff) as PLAY. It works on a locked tab and offline.
- **`GameManager.IsTutorialRun`** is the mode, or the Inspector's `Is Tutorial Run` for the `Prototype` scene opened on its own (set before Play).
- **Leave:** RESTART RUN and QUIT TO MENU in the pause popup go straight through, like practice. The HUD tag reads TUTORIAL.

## It cannot be lost

`PlayerManager.HandleRunStarted` adds `Scripts/Tutorial/TutorialGuard.cs` to the plane. The scene reloads for every run, so nothing is put back.

| Way to lose | What the guard does |
|---|---|
| Fuel, health | `MinFraction` (0.3) on `FuelSystem` / `HealthSystem`: they never go lower. 0 in every other run |
| Ground, ceiling, sides | `PlaneController.FlightLimits`: a box half a unit inside the warning lines, so the warnings do not show either |
| Large obstacle | Its colliders are switched off once hit. It is solid, and a surviving plane would push against it for good |

## Nothing is recorded

Stats, coins, badges and the score submit all hang off `GameManager.EndRun` (`RunEnded`), which a tutorial never reaches. If one ever does, `EndRun` logs a warning and returns to the menu before recording anything.

Coins and score still show on the HUD during the tutorial although they are not kept; what to show is a Pass 3 decision.
