# Accounts and cloud save

Optional username and password sign-in and a cloud save, for Beta's [Cloud save and optional sign-in](../plan.md#milestone-cloud-save-and-optional-sign-in) milestone. The rules are in [design-doc.md](../design-doc.md#accounts-and-cloud-save-decided-2026-12-14-not-built-yet). Nothing player-facing is built yet; this file holds the Pass 1 spike results.

## Web saves across uploads

**The problem (reproduced).** On WebGL, PlayerPrefs, and with them the sign-in session token, live in `/idbfs/<MD5 of the page address without the file name>/PlayerPrefs`. itch.io serves every upload from a new address, so each update would give every web player an empty save and a new anonymous player. Confirmed on a local server by loading one build from two folders: two storage folders, two players.

**The fix.**

- `Assets/Plugins/WebGL/KeepWebSave.jspre` wraps `FS.mkdir`. When Unity creates the folder for a new address, it copies the newest earlier `PlayerPrefs` into it. This has to be JavaScript: a C# copy at `SubsystemRegistration` was tried and is too late, Unity has already read its (empty) PlayerPrefs.
- `Scripts/Common/WebSaveMarker.cs` writes `opoint8182.save` (`time|dev or release|folder`) into the save folder at every launch. Only folders with this marker are copied from, because every itch.io game shares one browser origin. A save copied from the other kind of build is dropped, so a test save never reaches a release build.

**Checked (Development Builds).** On a local server (2026-12-14) the same player ID, display name and PlayerPrefs carried across two new addresses in a row. On itch.io (developer, 2026-12-15) the same build uploaded twice to the draft page kept the same player ID.

**Limits.**

- Not yet tried in a release (minified) build (Pass 6).
- Saves from builds older than this have no marker and are not carried. No public player has one.
- It does nothing for cleared browser data, private windows, or a move to another site (a different origin). The account is what covers those.
- It relies on Unity creating a folder named with 32 hex characters under `/idbfs`. Check again after a Unity upgrade.

## Cloud Save

- `com.unity.services.cloudsave` **3.4.2** compiles and builds for WebGL on Unity 6000.6.3f1.
- **Writes were first refused in `dev`** (HTTP 403, "Access has been restricted", error code 56: a project access policy; the SDK reports the reason as `KeyLimitExceeded`, which is misleading). The cause was a statement on the dashboard, not in the repo, left from an earlier spike: `spike_deny_player_cloud_save_writes` (Deny, Write, Player, `urn:ugs:cloud-save:*`). It could not be deleted from the dashboard, so the developer added an Allow statement and writes work. A direct player write to the leaderboards is still refused (checked afterwards). The attempt counter does not depend on the rule, since the scripts keep it in private custom data, which players cannot write. Check that `production` lets players write their own cloud save (Pass 6).
- **The write lock works from the client:** a save with an old lock is refused with a conflict (`CloudSaveConflictException`).

## Username and password

From Unity's documentation and the installed `com.unity.services.authentication` 3.8.0. **Run** (developer, 2026-12-14 and 15): an account created and data saved in a phone browser, signed in from a desktop browser (same data) and from an Android development build (same player ID), and a refused password fell back to the same anonymous player.

- Username 3 to 20 characters (letters, digits, `.` `-` `_` `@`, case ignored); password 8 to 30 with a lowercase letter, an uppercase letter, a digit and a symbol.
- `AddUsernamePasswordAsync` adds them to the signed-in anonymous player. They cannot be removed again.
- `SignInWithUsernamePasswordAsync` needs the signed-out state. `SignOut()` without clearing credentials keeps the anonymous session token, so a refused password can fall back to the same anonymous player.
- No password reset in the client; only an Admin API call.
- Deleting an account does not delete its Cloud Save data or board entries.
- The provider has to be enabled per project (Project Settings > Services > Authentication, or the dashboard).

## Spike panel (throwaway)

`Scripts/Account/CloudSpikeOverlay.cs`, development builds only: type `cloud_on` into the Profile name field. It shows the environment, player ID, save folder and what happened to the web save, and has CREATE, SIGN IN, SIGN OUT, SAVE, LOAD and STALE SAVE. The password is masked and never logged. Delete it (with the `cloud_on` command and `PerfOverlay.PanelRoot`) in Pass 3.

## Spike checks (Pass 1)

| Check | Where | Expected | Result |
|---|---|---|---|
| Lift the Cloud Save write rule | Dashboard, `dev`, Access Control | SAVE succeeds | Done, with an Allow statement |
| SAVE, LOAD, STALE SAVE | Editor | Stale save refused with a conflict | Passed |
| Enable Username/Password | `dev` | | Done |
| CREATE on an anonymous player | Phone browser | "same player: True" | Account created |
| SIGN IN from a second device | Desktop browser | Same data as the first | Passed |
| SIGN IN from the Android build | Android | Same player ID as the web | Passed |
| Wrong password | Either | Falls back, "same player as before: True" | Passed |
| Typing in both fields with the phone keyboard | Phone browser and Android | Text arrives, password masked | Passed. Android: the keyboard did not open at first because the phone's secure keyboard for passwords was on; with it off the keyboard opens and the password is masked. Pass 4's form should expect this (a hint is optional) |
| Upload the same build twice | itch.io draft | Same player ID, "save copied from ..." | Passed (same player ID) |

## Local save snapshot (Pass 2)

`Scripts/Account/LocalSave.cs` and `SaveSnapshot.cs`. No UI and nothing calls them yet: Pass 3 does.

- **`LocalSave.Export()`** reads the progress on the device into a `SaveSnapshot`; **`Import(snapshot)`** replaces it (never merges: the player picks one save); **`ClearProgress()`** returns the device to a new player; **`ClearAccountCaches()`** drops what was remembered for the previous player. `Import` and `ClearProgress` both call it, because both end with a different player on the device.
- **What a snapshot holds:** `version`, the lifetime stats (`StatsTotals`, which includes the lifetime coin total), `coinBalance`, the earned badges (`BadgeEntry`: id, tiers, whether a hidden one was opened), the picked badges (`hasPickedBadges` false while the set is still derived), `displayName` and `equippedPlane` (the id the player chose, empty for the catalog default). Settings and practice time are not in it.
- **Each store owns its own keys.** `PlayerStats`, `CoinWallet`, `BadgeService`, `BadgePicks`, `UiProfileState` and `PlaneSelection` each got a capture and restore (or `Restore*`) method; `LocalSave` never writes a pref of its own except removing the last-week marker.
- **Format and versions:** JSON through `JsonUtility`, so fields are public and a field added later reads as its default from an older save. `LocalSave.FORMAT_VERSION` (now 1) is raised only for a change an older build could not read. `Import` refuses a newer version (`ImportResult.TooNew`) and an empty, missing or version-less one (`Invalid`), and changes nothing in either case.
- **Clean-up on import:** negative numbers and a NaN become 0, unknown badge ids are dropped, badge tiers are clamped to the badge's tier count, an invalid or too short name is replaced by a generated one, an unknown plane means the default. Importing queues no unlock announcement. A restored name is marked not yet synced, so the next menu visit pushes it to the player's service name.
- **Distances and times are `double` in the snapshot.** `JsonUtility` writes a `float` with about seven digits, which would nudge the value on every trip; a float widened to a double comes back exactly (checked).
- **`SaveSnapshot.IsEmpty`:** no run flown, no coins held or earned and no badge. A fresh anonymous player is empty (its generated name and default plane do not count). Pass 3 uses it to skip the pick-a-save screen when one side has nothing.
- **Account-bound caches cleared by `ClearAccountCaches()`:** the stored weekly and all-time bests and rank (`LeaderboardService.ClearStoredBests`), the last-week results marker (`lb_last_shown_version`), the leaderboard's live and archived board reads and name tag (`LeaderboardService.ClearAccountCaches`; the weekly version info is the same for everyone and stays) and the server's attempt count and run ticket (`DailyPlay.ClearServerState`). Practice time and "don't ask again today" are per device and stay. The `PlayerPrefs` name sync state (`profile.name_synced`, tag) is cleared by the name store itself.
- **Not covered here:** the Unity player name on the service (set again by the name sync), the run in progress (an account change happens from the menu, never mid-run), and the badge-evaluation `Evaluate()` call (after an import it finds nothing new when the stats match the badges).

### Check

`Tools > Account > Run Local Save Round-Trip Check` (`LocalSaveMenu.RunRoundTripCheck()`, also callable from `unity command eval_file`) builds a known state across all six stores, clears, imports and compares the JSON; then checks a second import replaces rather than merges, that a newer, empty or garbage snapshot is refused with nothing changed, and that odd values are cleaned. It puts the original progress back when it ends (the stored leaderboard bests are not put back; a missing best costs one redundant submit). `Tools > Account > Log Local Save` prints the current snapshot.

| Check | Where | Expect | Result |
|---|---|---|---|
| Round trip over all six stores, replace-not-merge, refused and cleaned input | Editor | `[LocalSave] round-trip check: PASS` | Passed (2026-12-15) |
| A float with no short decimal form (12345.678, 0.1, 987654.3) comes back exactly | Editor | Identical values | Passed |
| Compiles with no errors or warnings | Editor | 0 / 0 | Passed |

## For later passes

- Pass 3 calls `LocalSave.ClearAccountCaches()` (or `Import`, `ClearProgress`) whenever the signed-in player changes: create (same player ID, so nothing to clear), sign in to another account, sign out. Create-account keeps the same player, so it needs no clear.
- Pass 3 deletes the spike panel (`CloudSpikeOverlay`, the `cloud_on` command, `PerfOverlay.PanelRoot` if nothing else uses it).
- The snapshot has no "changed at" or revision field. Pass 3 decides how to tell "both devices changed" from "one changed" (a revision stored beside the save, or comparing against the last synced snapshot's JSON, which is stable since an export is canonical).
