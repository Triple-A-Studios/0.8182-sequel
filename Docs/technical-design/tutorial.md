# How to Play tutorial

The playable tutorial of Beta's [How to Play tutorial](../plan.md#milestone-how-to-play-tutorial) milestone. The rules are in [design-doc.md](../design-doc.md#how-to-play-tutorial-decided-2026-12-23-built-2026-12-30). The run mode (Pass 1), the lessons (Pass 2) and the guide UI (Pass 3) exist; the first-PLAY offer and the taunt landed in Pass 4.

## Run mode (Pass 1)

- **`RunMode.Tutorial`** (`DailyPlay`). `BeginRun` never refuses it, needs no server and spends nothing. `RunCountsAsAttempt` is true only for `Competitive` and `None` (a scene opened on its own). `LastMode` skips the tutorial, so the menu comes back on the tab it was on.
- **Start:** the menu's HOW TO PLAY row calls `MainMenuController.OnHowToPlayClicked`, then the same `LaunchRun` (rooftop takeoff) as PLAY. It works on a locked tab and offline.
- **`GameManager.IsTutorialRun`** is the mode, or the Inspector's `Is Tutorial Run` for the `Prototype` scene opened on its own (set before Play).
- **Leave:** RESTART RUN and QUIT TO MENU in the pause popup go straight through, like practice. The HUD tag reads TUTORIAL.

## Lessons (Pass 2)

`Scripts/Tutorial/TutorialDirector.cs`, added to the plane with the guard, flies `TutorialStep` in order. `SpawnManager` places nothing on its own in a tutorial (no random spawns or coins, culling only); the director places each attempt's things with `SpawnScripted`, about 100 units ahead. An attempt is judged once the plane is 10 units past the last of them, and the same lesson repeats until it passes. 1.5 s between attempts.

| Step | Placed | Passes when |
|---|---|---|
| Steer | nothing | the stick or keys were held 0.4 s each of left, right, up and down (no miss) |
| Refuel | a normal building, fuel first brought down to 50% | its weak point was hit |
| ToughBuilding | a tough building | it was broken (boost) |
| Avoid | one large obstacle, then one bird | nothing did damage |
| HealthPickup | a health pickup, health first brought down to 50% | it was collected |
| HealBuilding | a heal building, health first brought down to 50% | it healed (weak point) |
| Coins | three coins | at least two were collected |
| Combo | three normal buildings, 35 apart | all three were crashed |

After the last one a popup says the tutorial can be revisited from HOW TO PLAY; CONTINUE goes to the menu. Behind it the plane flies on, touch controls and the pause button are off, and `GameManager.IsTutorialComplete` makes `Pause` refuse (the back key and losing focus included), so nothing can replace the popup. All waits stop while paused; restarting starts from the first lesson.

`TutorialEvents` (`StepStarted(step, isRetry)`, `Finished`) is what the guide UI listens to. The heal lessons lower health with `TutorialEvents.IsSettingUp` set, so no damage feedback shows.

## Guide UI (Pass 3)

- **Lesson panel** (`HudView.ShowLesson` / `SettleLesson`): the lesson number, its name and one line on how. It first appears on the plane with the game standing still (`TutorialDirector.Brief`, `Time.timeScale` 0), after a wait of `BuildingCollapseTuning.RiseSeconds` (1 s) in which the lesson's buildings [rise from the ground](building-crash-system.md#rise-on-spawn-release-readiness-pass-3-backlog-68); every lesson but Steer waits it, and places its things that much further out so the distance left after the panel is unchanged (Release readiness Pass 3). A repeat does neither. A touch, click or key (Escape aside, and not in the first 0.4 s), or 5 s with none, sends it to the bottom and starts the game again; 5 s later it fades. A missed lesson shows it at the bottom straight away, with TRY AGAIN and no freeze. A pause holds the count. Any touch counts, the pause and exit buttons included.
- **Wording** follows `Application.isMobilePlatform`: joystick and BOOST on touch, WASD / arrows and SHIFT otherwise. Strings are in `HudPlaceholderData`.
- **Rings** pulse round the joystick at rest (steering lesson) and BOOST (tough building), on touch only, for the whole lesson. The joystick's ring hides with it while a thumb is down.
- **EXIT TUTORIAL**, under the TUTORIAL tag, goes to the menu at once. It is not focusable, so a boost key cannot press it.
- Score and coin popups show as in any run, although nothing is kept.

## Offer and taunt (Pass 4)

`TutorialProgress` keeps four flags in `PlayerPrefs` on the device, outside the cloud save (offered, skipped, watched, finished). A tutorial **teases** if the player skipped the offer or has watched it before (backlog #62): `BeginWatch`, called when the menu starts one, decides that and sets `watched`, so a restart keeps the tone it began with, while leaving and coming back counts as another watch.

| Case | What happens |
|---|---|
| First PLAY, no finished runs, never asked or finished | Popup: LEARN TO FLY starts the tutorial; SKIP marks it skipped and carries on with that PLAY. It comes before the attempt and server checks, so a new player offline gets it too. The back key closes it and it is asked again |
| HOW TO PLAY after a skip, tutorial not finished | Popup with the developer's line (in `MainMenu.uxml`) and FINE, TEACH ME |
| Any teasing tutorial (after a skip, or any replay) | Same lessons; teasing hints, miss tags and end line (`HudPlaceholderData`). The popup above is for skippers only |
| Each miss in a teasing tutorial | The retry tag is the next of eight, counted over all lessons, not per lesson. A first watch reads TRY AGAIN |
| 9th miss in a teasing tutorial | Back to the menu with the popup YOU NEED HELP FROM GOD!!, and the hidden badge CERTIFIED GENIUS. The count is per run: exiting or restarting starts it again |
| HOW TO PLAY opened from the menu, by anyone | Hidden badge NOT SO SMART, announced by a toast when the tutorial starts (backlog #62) |
| Tutorial finished once | No more offer or popup; every later watch still teases |

Quitting partway is not a skip. `Tools > Tutorial > Offer On Next PLAY` shows the offer on a device that has runs; `Tools > Tutorial > Reset` clears the flags. On a device with a Development Build, type `tut_offer` or `tut_reset` into the Profile name field.

## It cannot be lost

`PlayerManager.HandleRunStarted` adds `Scripts/Tutorial/TutorialGuard.cs` to the plane. The scene reloads for every run, so nothing is put back.

| Way to lose | What the guard does |
|---|---|
| Fuel, health | `MinFraction` (0.3) on `FuelSystem` / `HealthSystem`: they never go lower. 0 in every other run |
| Ground, ceiling, sides | `PlaneController.FlightLimits`: a box half a unit inside the warning lines, so the warnings do not show either |
| Large obstacle | Its colliders are switched off once hit. It is solid, and a surviving plane would push against it for good |

## Nothing is recorded

Stats, coins, the counted badges and the score submit all hang off `GameManager.EndRun` (`RunEnded`), which a tutorial never reaches. If one ever does, `EndRun` logs a warning and returns to the menu before recording anything. The exceptions are the two hidden badges above (Release readiness Pass 4), unlocked by id: CERTIFIED GENIUS by `TutorialDirector`, NOT SO SMART by `MainMenuController`.

Coins and score still show on the HUD during the tutorial although they are not kept; what to show is a Pass 3 decision.

## Device checks (Pass 5)

Android and WebGL Development Builds. Afterwards `git checkout -- Data/Plugins/lib_burst_generated.wasm`. Do not clear the app's data to get a new player: `tut_offer` (Profile name field) does it without losing progress.

1. `tut_offer`, then PLAY: the offer shows. LEARN TO FLY starts the tutorial.
2. All eight lessons by touch: the panel says joystick and BOOST, rings pulse on both, a touch sends the panel down, the panel is readable and clear of the controls and notch.
3. Miss a lesson on purpose: TRY AGAIN at the bottom, no freeze.
4. Pause, background the app (Android) and turn the page portrait (web) during a lesson: it resumes where it was.
5. EXIT TUTORIAL and the end popup's CONTINUE both return to the menu; a normal run afterwards plays as usual.
6. `tut_offer`, PLAY, SKIP, then HOW TO PLAY: the taunt popup and teasing lines.
7. Flight mode, `tut_offer`, PLAY: the offer shows and the tutorial runs.
8. Attempts, coins, high score and runs flown are the same before and after a tutorial.
