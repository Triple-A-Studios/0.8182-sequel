# Backlog and Alpha close-out (Pass 5d)

Scope in [plan.md](../plan.md#milestone-backlog-and-alpha-close-out). The release-build list this builds on is in [leaderboard.md](leaderboard.md#device-checks-daily-play-structure-pass-9c).

## Builds read before the checks (2026-12-08)

Rebuilt by the developer after a version typo (`0..4.0`) in the first set. Read from the files in `Builds/` (not run):

| Build | Found |
|---|---|
| Release APK | `0.4.0`, package `com.TripleAStudios.Opoint8182sequel`, not debuggable, arm64, signature verifies and is not the Android debug key, version code 1 |
| Development APK | `0.4.0`, `.dev` package, debuggable |
| WebGL | `0.4.0`, Brotli with decompression fallback (`.unityweb` files) |

The Editor's deployment environment is back on `dev`. After a WebGL build: `git checkout -- Data/Plugins/lib_burst_generated.wasm`.

## Targets

The public release is on hold (see [plan.md](../plan.md#milestone-backlog-and-alpha-close-out)), so this run is private and keeps `production` clean.

- **A**: the **development APK** on the phone (`dev` environment, `.dev` package, perf overlay). Does the whole checklist.
- **A-R**: the **release APK**, a short check only: install beside the `.dev` app, cold start, no overlay, the log says `production`. It runs no ranked game, so no test score reaches `production`.
- **W-D / W-P**: the itch.io draft page in a desktop and the phone browser. The web build is a release build (`production`), so a ranked run there writes to the production boards. Either skip ranked play (6) on the web, or rebuild WebGL as a development build, or delete the test entries from `production` afterwards.

Each target is its own player with 3 ranked attempts a day.

Where the checklist says `production` for A, read `dev` (log line and dashboard).

## Checklist

### 1. Start-up and server (A, A-R, W-D, W-P)
1. The log says `Unity Gaming Services environment: dev` (A) or `production` (A-R, web) (`adb logcat -s Unity`, or the browser console).
2. Cold start with no saved data: loading screen, then the menu with 3 attempts. No stuck state.
3. No errors in the log or console, and no CORS errors in the browsers.
4. Portrait page (W-P): the rotate prompt shows and the menu waits for landscape.

### 2. Menu, credits and wording (A, W-D, W-P)
1. Tagline reads "CRASH INTO BUILDINGS (not irl tho)"; loading quips are readable, the long ones on two lines.
2. Credits: version `v0.4.0`; **all five chips open the right page** (itch.io, Instagram, YouTube, X, SUPPORT THE DEV).
3. Shop, Achievements, badge popups and the empty leaderboard cards: nothing cut off or overlapping.
4. Rename yourself: the keyboard does not cover the field, and the name survives a restart.

### 3. Controls (A, W-P)
1. A resting joystick shows in the joystick side's corner; small thumb movements inside the dead zone do not steer.
2. Hold stick and BOOST together, lift in either order, several times: neither sticks, and BOOST never turns into the joystick.
3. Pause: INVERT STEERING works and applies to the run in progress.

### 4. A run (A, W-D, W-P)
1. Hit buildings slam into the ground; several in a row cause no visible stutter.
2. A mistimed Tough hit that **ends** the run leaves that building standing under the burning plane. One you survive slams it.
3. HUD banners fit and read: "THIS AINT A CAR!" (low) and "DONT RUN AWAY – DESCEND!" (high).
4. Sound plays; (A) vibration on crashes. W-D: keyboard controls work.

### 5. Game Over, badges and saving (A, W-D, W-P)
1. Five cards: DISTANCE, FLATTENED, EARNED, BEST COMBO, PERFECT STREAK. The score counts up the combo and streak bonuses.
2. Tap to skip: other taps only skip; a button that has already risen works at once.
3. Badge toast uses the new names; the first runs unlock fewer badges than before.
4. Close the app (reload the page) and reopen: coins, stats, badges, picks and name are kept.

### 6. Ranked play (A, W-D, W-P)
1. Attempt popup reads correctly; each ranked run spends one attempt.
2. Game Over shows the rank; the player is on `weekly_scores` and `alltime_scores` in the dashboard of the environment the build uses, once, with the best score.
3. After the third run PLAY is refused and practice is offered. A practice run writes nothing.
4. Tapping the attempts chip and the practice clock chip says what is left and when it resets.

### 7. Share (A, W-D, W-P)
1. From Game Over, the leaderboard and the Profile: A opens the share sheet **with the game link in the text**; the browsers download the image.
2. The link opens the game page.

### 8. Offline (A, W-P)
1. Airplane mode at the menu: PLAY shows the unreachable state with nothing spent, practice works, a retry shows it is trying (about 1 s).
2. Airplane mode just before a ranked run ends: Game Over shows the score and a neutral line, nothing hangs.

### 9. itch.io page (W-D, W-P)
1. The embed is 960 x 600 with the fullscreen button on, and mobile friendly in landscape.
2. The page loads with no decompression error.

### 10. Frame rate (A)
Release builds have no overlay. On the development APK, `perf_on` in the Profile name field, fly past 3,000 m: compare with about 50 fps ([3d-art-closeout.md](3d-art-closeout.md#device-results)).

## Before making the page public (on hold)

Not until Beta's cloud save milestone has landed.

1. Delete your test entries from `weekly_scores` and `alltime_scores` in `production` (the all-time board never resets).
2. Fill in the itch.io generative AI disclosure.
3. Set the page to public.

## Report back

Device and browsers; each failed item by number; the frame rate reading.

**Pass line:** nothing broken or unreadable on any target, ranked scores reach both boards of the environment the build uses, saved data survives a restart, and no clear frame-rate drop.

## Device results

- **2026-12-14, builds 0.4.0 (reported by the developer):** all 10 sections pass, so the pass line is met. Frame rate: a stable 50 fps on the development APK; no hiccups on the release builds apart from the known stutter on the first explosion in WebGL (#40). The developer reset the `production` leaderboards afterwards.
