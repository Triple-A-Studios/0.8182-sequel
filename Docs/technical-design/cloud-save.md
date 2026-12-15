# Accounts and cloud save

Optional username and password sign-in and a cloud save, for Beta's [Cloud save and optional sign-in](../plan.md#milestone-cloud-save-and-optional-sign-in) milestone. The rules are in [design-doc.md](../design-doc.md#accounts-and-cloud-save-decided-2026-12-14-not-built-yet). Nothing player-facing is built yet (the account screens are Pass 4); this file holds the Pass 1 spike results, the local save snapshot (Pass 2) and the account and sync service (Pass 3).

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

## Dev panel (until Pass 4)

`Scripts/Account/AccountDevPanel.cs` (the Pass 1 spike panel, rewritten in Pass 3 to sit on the real `AccountService`), development builds only: type `cloud_on` into the Profile name field. It shows the environment, player ID, account, whether this device has synced before, the last sync outcome, a summary of this device's progress (and of both saves while a conflict is pending), the web-save marker and when the save was first written. Buttons: CREATE, SIGN IN, SIGN OUT, SYNC NOW, KEEP DEVICE, KEEP CLOUD, +100 COINS (a progress change, to watch the automatic upload) and CLOSE. The password is masked and never logged. The real account screens (Pass 4) replace it, then it is deleted together with the `cloud_on` command (`PerfOverlay.PanelRoot` stays if anything else uses it).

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

`Scripts/Account/LocalSave.cs` and `SaveSnapshot.cs`. No UI. `AccountService` (Pass 3, below) is the caller: it imports on a download, clears on a sign-out and clears the caches whenever the signed-in player changes.

- **`LocalSave.Export()`** reads the progress on the device into a `SaveSnapshot`; **`Import(snapshot)`** replaces it (never merges: the player picks one save); **`ClearProgress()`** returns the device to a new player; **`ClearAccountCaches()`** drops what was remembered for the previous player. `Import` and `ClearProgress` both call it, because both end with a different player on the device.
- **What a snapshot holds:** `version`, the lifetime stats (`StatsTotals`, which includes the lifetime coin total), `coinBalance`, the earned badges (`BadgeEntry`: id, tiers, whether a hidden one was opened), the picked badges (`hasPickedBadges` false while the set is still derived), `displayName` and `equippedPlane` (the id the player chose, empty for the catalog default). Settings and practice time are not in it.
- **Each store owns its own keys.** `PlayerStats`, `CoinWallet`, `BadgeService`, `BadgePicks`, `UiProfileState` and `PlaneSelection` each got a capture and restore (or `Restore*`) method; `LocalSave` never writes a pref of its own except removing the last-week marker.
- **Format and versions:** JSON through `JsonUtility`, so fields are public and a field added later reads as its default from an older save. `LocalSave.FORMAT_VERSION` (now 1) is raised only for a change an older build could not read. `Import` refuses a newer version (`ImportResult.TooNew`) and an empty, missing or version-less one (`Invalid`), and changes nothing in either case.
- **Clean-up on import:** negative numbers and a NaN become 0, unknown badge ids are dropped, badge tiers are clamped to the badge's tier count, an invalid or too short name is replaced by a generated one, an unknown plane means the default. Importing queues no unlock announcement. A restored name is marked not yet synced, so the next menu visit pushes it to the player's service name.
- **Distances and times are `double` in the snapshot.** `JsonUtility` writes a `float` with about seven digits, which would nudge the value on every trip; a float widened to a double comes back exactly (checked).
- **`SaveSnapshot.IsEmpty`:** no run flown, no coins held or earned and no badge. A fresh anonymous player is empty (its generated name and default plane do not count). Pass 3 uses it to skip the pick-a-save screen when one side has nothing.
- **Account-bound caches cleared by `ClearAccountCaches()`:** the stored weekly and all-time bests and rank (`LeaderboardService.ClearStoredBests`), the last-week results marker (`lb_last_shown_version`), the leaderboard's live and archived board reads and name tag (`LeaderboardService.ClearAccountCaches`; the weekly version info is the same for everyone and stays) and the server's attempt count and run ticket (`DailyPlay.ClearServerState`). Practice time and "don't ask again today" are per device and stay. The name sync state (`profile.name_synced` and the tag) is cleared too (`UiProfileState.ForgetSyncState`), since the new player's service name is not this device's.
- **Not covered here:** the Unity player name on the service (set again by the name sync), the run in progress (an account change happens from the menu, never mid-run), and the badge-evaluation `Evaluate()` call (after an import it finds nothing new when the stats match the badges).

### Check

`Tools > Account > Run Local Save Round-Trip Check` (`LocalSaveMenu.RunRoundTripCheck()`, also callable from `unity command eval_file`) builds a known state across all six stores, clears, imports and compares the JSON; then checks a second import replaces rather than merges, that a newer, empty or garbage snapshot is refused with nothing changed, and that odd values are cleaned. It puts the original progress back when it ends (the stored leaderboard bests are not put back; a missing best costs one redundant submit). `Tools > Account > Log Local Save` prints the current snapshot.

| Check | Where | Expect | Result |
|---|---|---|---|
| Round trip over all six stores, replace-not-merge, refused and cleaned input | Editor | `[LocalSave] round-trip check: PASS` | Passed (2026-12-15) |
| A float with no short decimal form (12345.678, 0.1, 987654.3) comes back exactly | Editor | Identical values | Passed |
| Compiles with no errors or warnings | Editor | 0 / 0 | Passed |

## Account and sync service (Pass 3)

`Scripts/Account/AccountService.cs` (static, no scene object), `SyncPlanner.cs` and `AccountRules.cs`. No UI of its own: Pass 4 puts screens on it.

### State

Three local prefs (device-only, cleared by sign out): `account.has` (signed in to an account), `account.name` (its username, shown back to the player only) and `account.base` (the exact snapshot JSON both sides agreed on at the last sync). Whether there is an account is that flag, not a network call. The cloud save is one Cloud Save item, key `progress`, in the player's Default data (the snapshot JSON), written with its write lock. `AccountService.Changed` fires on every change of account, busy state, conflict or sync outcome, for the UI.

### Calls

| Call | What it does | Refused with |
|---|---|---|
| `CreateAsync(username, password)` | Checks `AccountRules`, adds them to the current anonymous player (same player ID, nothing to clear), then syncs: the progress is uploaded. | `Busy`, `AlreadySignedIn`, `InvalidUsername`, `InvalidPassword`, `Offline`, `UsernameUnavailable`, `TooManyRequests`, `Failed` |
| `SignInAsync(username, password)` | `SignOut()` keeping the session token, signs in with the credentials. A refused password signs the same anonymous player back in (`WrongCredentials`). On success it is a different player, so `LocalSave.ClearAccountCaches()` runs and the base is dropped, then it syncs. | as above, `WrongCredentials` |
| `SignOutAsync()` | Syncs first; only if that ended up to date, uploaded or downloaded does it clear the local progress (`LocalSave.ClearProgress`), forget the account and start a new anonymous player (`SignOut(true)`, anonymous sign-in). | `NotSignedIn`, `Offline`, `ConflictPending`, `CloudSaveTooNew`, `Failed` (nothing was signed out) |
| `SyncAsync()` | One round of the decision below. Does nothing (`Skipped`) without an account, `Conflict` while a conflict is pending, `Offline` offline. A sync asked for while busy is run again afterwards. | |
| `SyncIfStaleAsync()` | `SyncAsync` at most every 2 minutes. The main menu calls it at every visit; a download refreshes the menu's name, coins and badge pip. | |
| `ResolveConflictAsync(keepCloud)` | Reads the cloud save again, then replaces this device with it (`true`) or overwrites it with this device (`false`). | |
| `NotifyProgressChanged()` | Schedules an upload 4 s later (each call restarts the wait). The stores' change events call it; nothing while a conflict is pending or the service itself is applying a save. Losing focus sends a waiting upload at once. | |

### The sync decision (`SyncPlanner.Decide`, no I/O)

Compares three canonical JSON strings: local, cloud and the base.

| Situation | Action |
|---|---|
| Cloud has no save, or an unreadable one | Upload |
| Cloud save written by a newer build (format above ours) | Blocked: nothing is touched, `CloudSaveTooNew` |
| Local equals cloud | In sync (base brought up to date) |
| No base (this device never met this save): device empty | Download |
| No base: cloud empty (`SaveSnapshot.IsEmpty`) | Upload |
| No base: both have progress | **Conflict** |
| Base: only local differs from it | Upload |
| Base: only cloud differs from it | Download |
| Base: both differ | **Conflict** |

- **A conflict is not stored.** `PendingConflict` (both snapshots) lives in memory; after a restart the same sync finds it again. Nothing is uploaded or replaced while it is pending. The pick reads the cloud save fresh, so the pick applies to what is there now.
- **Write lock:** each sync reads the save (and its lock) and writes with that lock. A refused lock (another device wrote in between) reads again for one more round, then gives up as `Failed`. The next change retries.
- **Offline or failed uploads need no queue:** the local progress still differs from the base, so the next sync (the next change, focus loss, menu visit or sign-out) uploads it.
- **Download side effects:** `LocalSave.Import` (replace, caches cleared, name marked unsynced), then the base is set to the cloud snapshot and the display name is pushed to the service (`UiProfileState.SyncToServiceAsync`).
- **Requests:** one read and, when there is something to send, one write. An upload follows a run end by about 4 s (the stats, coins and badge events of one run coalesce into one).
- **Timeouts:** every service call races 15 s (PrimeTween's timer, since `Task.Delay` does not work on WebGL). A timed-out request is abandoned and may still finish.

### Rules (`AccountRules`)

Checked on the device first: username 3 to 20 characters (letters, digits, `.` `-` `_` `@`); password 8 to 30 with a lowercase letter, an uppercase letter, a digit and a symbol (not a letter, digit or space). The service has the last word.

### Checks

| Check | How | Result |
|---|---|---|
| Username and password rules, and 15 planner situations (the table above) | `Tools > Account > Run Planner And Rules Check` (no network) | Passed (2026-12-15) |
| Real sync against the `dev` cloud save as an anonymous player under the throwaway key `progress_check`: first upload, up to date, automatic upload after a coin change, download of the other device's change, conflict (nothing overwritten, syncs wait), keep cloud, keep device, first contact with both sides non-empty, first contact with an empty device, a newer cloud save blocks, no account skips | `Tools > Account > Start Live Sync Check (Play Mode, dev server)` from Bootstrap; poll `AccountMenu.LiveStatus` | Passed (2026-12-15). It plays the other device by writing the key directly, and puts the Editor's progress and account state back |
| Compiles with no errors | Editor | Passed |

Not covered by the Editor checks (they need a real account): create, sign in, wrong password, sign out. The refused-write-lock retry is not exercised either (the lock itself was checked in the Pass 1 spike).

### Two-device checks (open, developer, `dev`)

Use the dev panel (`cloud_on`) on two of: Editor, Android development build, web (itch.io draft). "A" and "B" are two devices.

| # | Do | Expect |
|---|---|---|
| 1 | A: fly a run or two, then CREATE with a new username and a valid password | `ok, sync Uploaded`; status shows the account and "synced before true" |
| 2 | B (fresh, empty): SIGN IN with it | `ok, sync Downloaded`; B shows A's name, runs and coins |
| 3 | B: +100 COINS, wait 5 s | last sync `Uploaded` |
| 4 | A: SYNC NOW | `Downloaded`, coins match B |
| 5 | A and B both change (+100 COINS each, with one offline or not synced in between), then sync both | The second one to sync shows a CONFLICT line with both summaries; sync does nothing until KEEP DEVICE or KEEP CLOUD; the pick ends `Uploaded` or `Downloaded` |
| 6 | C with its own progress: SIGN IN to the account | `Conflict` (both have progress); either pick works |
| 7 | SIGN IN with a wrong password | `WrongCredentials`; the player ID is the same as before |
| 8 | CREATE with a username that is taken | `UsernameUnavailable` (note the message in the log: Unity's wording for a taken name is not known yet) |
| 9 | Offline, fly a run, go online, SYNC NOW | `Uploaded` |
| 10 | SIGN OUT while offline | `Offline`, nothing cleared |
| 11 | SIGN OUT online | The progress is uploaded, then the device is empty, a new anonymous player with 3 attempts; SIGN IN again brings it back |

## For later passes

- **Pass 4:** the account card and forms (rules from `AccountRules`, the "cannot be reset" warning, a hint that Android's secure keyboard can hide the keyboard for the password field), the pick-a-save screen over `PendingConflict`, and refreshing the open screens when a save arrives (only the main menu refreshes its name, coins and pip today; the rest read the stores when built). Then delete `AccountDevPanel` and the `cloud_on` command. Map real service messages for a taken username and a wrong password to the error kinds (both come back as `InvalidParameters` today and are assumed).
- **Pass 5:** delete account.
- **Pass 6:** `production` must let a player write their own cloud save; check a minified WebGL build; compare JSON from WebGL, Android and the Editor for the same progress (the sync compares strings, so a platform that formats a number differently would show a conflict for identical progress).
- A sync costs a read before every write. If Cloud Save quotas matter, write directly with the lock held from the last sync and read only after a refusal.
- Known edge: a sign-in or account request that times out is abandoned and may still finish later.
