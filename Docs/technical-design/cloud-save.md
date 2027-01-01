# Accounts and cloud save

Optional username and password sign-in and a cloud save, for Beta's [Cloud save and optional sign-in](../plan.md#milestone-cloud-save-and-optional-sign-in) milestone. The rules are in [design-doc.md](../design-doc.md#accounts-and-cloud-save-decided-2026-12-14-not-built-yet). This file holds the Pass 1 spike results, the local save snapshot (Pass 2), the account and sync service (Pass 3), the account screens (Pass 4), delete account (Pass 5) and hardening and go-live (Pass 6).

## Web saves across uploads

**The problem (reproduced).** On WebGL, PlayerPrefs, and with them the sign-in session token, live in `/idbfs/<MD5 of the page address without the file name>/PlayerPrefs`. itch.io serves every upload from a new address, so each update would give every web player an empty save and a new anonymous player. Confirmed on a local server by loading one build from two folders: two storage folders, two players.

**The fix.**

- `Assets/Plugins/WebGL/KeepWebSave.jspre` wraps `FS.mkdir`. When Unity creates the folder for a new address, it copies the newest earlier `PlayerPrefs` into it. This has to be JavaScript: a C# copy at `SubsystemRegistration` was tried and is too late, Unity has already read its (empty) PlayerPrefs.
- `Scripts/Common/WebSaveMarker.cs` writes `opoint8182.save` (`time|dev or release|folder`) into the save folder at every launch. Only folders with this marker are copied from, because every itch.io game shares one browser origin. A save copied from the other kind of build is dropped, so a test save never reaches a release build.

**Checked (Development Builds).** On a local server (2026-12-14) the same player ID, display name and PlayerPrefs carried across two new addresses in a row. On itch.io (developer, 2026-12-15) the same build uploaded twice to the draft page kept the same player ID.

**Limits.**

- Also checked in a release (minified) build on a local server (2026-12-23). The itch.io check with a release build is in [Go-live](#go-live-developer-in-this-order).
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
- **Distances and times are `double` in the snapshot.** `JsonUtility` writes a `float` with about seven digits, which would nudge the value on every trip. A float widened to a double does **not** always read back exactly either: some come back one last digit off (127 of 2000 random pairs, backlog #63), so `SaveSnapshot.FromJson` casts both back to float precision after parsing.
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

`Scripts/Account/AccountService.cs` (static, no scene object), `SyncPlanner.cs` and `AccountRules.cs`. No UI of its own: the Account screens (Pass 4, below) sit on it.

### State

Local prefs (device-only, cleared by sign out): `account.has` (signed in to an account), `account.name` (its username, shown back to the player only), `account.player` (its player ID, see [Lost sessions](#lost-sessions)) and `account.base` (the exact snapshot JSON both sides agreed on at the last sync). Whether there is an account is that flag, not a network call. The cloud save is one Cloud Save item, key `progress`, in the player's Default data (the snapshot JSON), written with its write lock. `AccountService.Changed` fires on every change of account, busy state, conflict or sync outcome, for the UI.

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

Use the Account screen (Profile > ACCOUNT) on two of: Editor, Android development build, web (itch.io draft). "A" and "B" are two devices. The Pass 3 dev panel these were first written for is gone.

| # | Do | Expect |
|---|---|---|
| 1 | A: fly a run or two, then CREATE with a new username and a valid password | Toast "ACCOUNT CREATED · PROGRESS SAVED"; the Account screen reads SIGNED IN and ALL SAVED |
| 2 | B (fresh, empty): SIGN IN with it | Toast "SIGNED IN · PROGRESS LOADED"; B shows A's name, runs and coins (menu chips and Profile too) |
| 3 | B: fly a run, wait about 5 s | A's next SYNC NOW (or menu visit) shows B's progress |
| 4 | A: SYNC NOW | "NEWER SAVE LOADED", coins match B |
| 5 | A and B both change (a run each, one offline or not synced in between), then sync both | The second one to sync opens PICK A SAVE with both saves; nothing syncs until a pick |
| 6 | C with its own progress: SIGN IN to the account | PICK A SAVE (both have progress); either pick works |
| 7 | SIGN IN with a wrong password | "Wrong username or password."; the player ID is the same as before |
| 8 | CREATE with a username that is taken | "That username can't be used. Try another one." (note the real message in the log: Unity's wording for a taken name is not known yet) |
| 9 | Offline, fly a run, go online, SYNC NOW | ALL SAVED |
| 10 | SIGN OUT while offline | "Can't sign out without a connection..."; nothing cleared |
| 11 | SIGN OUT online (confirm) | Progress uploaded, then the device is empty, a new anonymous player with 3 attempts; SIGN IN again brings it back |

## Account UI (Pass 4)

`Scripts/UI/Account/` (`AccountScreen`, `PickSaveScreen`), `UI/Account.uxml` + `.uss`, `UI/PickSave.uxml` + `.uss`, the ACCOUNT card in `Profile.uxml`, two popups in `MainMenu.uxml` (`popup-confirm`, `popup-carryover`) and the wiring in `MainMenuController`. Look and layout rules: [ui.md](ui.md#account-and-pick-a-save-cloud-save-pass-4).

- **Decision (2026-12-15): accounts stay open on web and Android.** Gating them behind the paid app was considered and dropped: a save is a few KB, the web is where a save is most fragile (cleared storage, new uploads), and a paid-only backup reads as holding the player's data hostage. The paid app's pull is the carry-over below, not a lock.
- **Entry points.** Profile > ACCOUNT card (one big button: "Save your progress online" signed out, the username signed in, a coral pip while two saves wait) opens the Account screen. The menu's Profile chip shows its pip for a pending conflict too.
- **Account screen, signed out.** A CREATE / SIGN IN tab bar, USERNAME and PASSWORD fields (password masked, a SHOW / HIDE button), one submit button. On the right: CREATE shows the rules as a checklist that ticks as the player types (the button stays disabled until they all hold); SIGN IN shows what will happen. The "NO PASSWORD RESET" box sits in the form, right above the button, on both tabs; on CREATE it carries an I UNDERSTAND tick and the button waits for it too (Release readiness Pass 4b, backlog #57; unticked each time the screen opens). The form card is tighter than other cards so that it still fits a 1029 px tall panel with the box and an error line. A hint on the right, on Android ("Keyboard not showing? Press SHOW, or turn off your phone's secure keyboard.", the Pass 1 finding and backlog #58) and on the web ("Tap a field to bring up the keyboard. None for the password? Press SHOW."). Enter in the username goes to the password, Enter in the password submits. While a phone keyboard is up the whole screen slides so the focused field sits above it (the Profile rename's method).
- **Account screen, signed in.** The username (private, with a note that it is not the display name), how the save stands (ALL SAVED / SYNCING / OFFLINE · SAVES WHEN YOU'RE BACK / COULDN'T SAVE · TRY SYNC NOW / SAVED GAME NEEDS A NEWER VERSION / TWO SAVES DIFFER · PICK ONE), SYNC NOW (PICK A SAVE while a conflict waits) and SIGN OUT. A side card lists what is saved in the account and what stays on each device. Delete account is the next section.
- **Results.** Every call waits at least `NetworkWait.MIN_SECONDS` before showing its answer, with a pulsing button label meanwhile. Success is a toast ("ACCOUNT CREATED · PROGRESS SAVED", "SIGNED IN · PROGRESS LOADED", "SIGNED OUT · PROGRESS IS SAFE IN YOUR ACCOUNT"); a refusal is one line under the button: `AccountScreen.ErrorText` has the wording for each `AccountError` (a taken username comes back as `InvalidParameters` or `AccountAlreadyLinked` and reads "can't be used", verified on devices; a wrong password did **not** come back as `InvalidParameters` (the player saw "something went wrong"), so since 2026-12-22 every answered refusal of a sign in reads as wrong credentials, except a network or service problem, 429, a ban or our own timeout; the log line `[Account] sign in failed: ... (code N)` has the service's code and text).
- **Sign out** asks first (`popup-confirm`): the progress is saved to the account, then cleared from the device. It is refused with the reason when offline, while a conflict waits or when the cloud save is from a newer build, and nothing is cleared.
- **Pick-a-save screen.** Two cards, THIS DEVICE and YOUR ACCOUNT: name, high score, runs flown, buildings down, distance, coins and badges of each, a small MORE RUNS tag on the side with more runs (a hint, not a rule) and a KEEP button under each. A KEEP asks "are you sure" (`popup-confirm`; the other save is replaced for good), then `AccountService.ResolveConflictAsync`. Back leaves the conflict pending and syncing paused (the Profile card and chip keep their pip). The screen opens by itself once per app session after a menu sync finds a conflict, and right after a sign-in that ends in one; it never opens over a screen the player moved to.
- **Refreshing what was built before a download.** `AccountService.SaveApplied` fires after any download or a pick of the cloud save; the menu then reads the chips (name, coins, pip) again and reopens the Profile, Achievements or Shop screen if it is the visible one. Leaving the Account screen back to the menu also re-reads the chips (after a sign out the coins are the new player's).
- **"Played before?" (the carry-over).** On a fresh install of the app (not the web build) with no progress and no account, the menu asks once, about a second after it shows: SIGN IN (opens the Account screen on the SIGN IN tab) or NOT NOW. `AccountPrompt` keeps the "asked" flag (`account.carry_asked`, a device pref outside the save); it is set when the question is shown and again at sign out. The other prompt is the [sign-in reminder](#sign-in-reminder-release-readiness-pass-4c).
- **Share card.** `ProfileScreen.PrepareForShare` hides the ACCOUNT card (it shows the username) and every chevron.
- **Removed:** `AccountDevPanel`, the `cloud_on` command and `PerfOverlay.PanelRoot`. The Profile's ID line now says "signed in" or "no account" for real (the id itself is still the placeholder).

### Checks (Pass 4, Editor)

| Check | Result |
|---|---|
| Compiles with no errors | Passed |
| Profile with the ACCOUNT card, signed out and signed in (and the pip while a conflict waits) | Looks right (16:10 Game view) |
| Account screen: CREATE with the rules ticking, SIGN IN tab, signed-in card | Looks right; the rules tick live; the button enables only when every rule holds |
| SYNC NOW against `dev` (as an anonymous player with the throwaway key `progress_ui_check`, removed afterwards) | Busy, then ALL SAVED |
| Pick-a-save screen with two sample saves, and the confirm popup | Looks right |
| "Played before?" popup (shown by hand; the Editor's own progress is not empty) | Looks right |
| Layout at a 1029 reference-px panel height and an 1800 px panel width (the safe area constrained in the Editor, because a fixed Game view size did not stick) | No overlap or clipping on the form, the signed-in card or the pick screen |

**Developer checks (2026-12-22): all six groups passed** (the two-device flows, the form on Android and the web, the keyboard slide, the pick-a-save screen, the "played before?" prompt on a fresh install, the layouts), **except one partial:** a wrong username or password showed "Something went wrong" instead of the wrong-credentials line. Fixed the same day by the mapping above; `Tools > Account > Run Planner And Rules Check` now also covers 12 error mappings (passes). The developer then tried a wrong password in the Editor and saw the wrong-credentials line.

## Delete account (Pass 5)

`AccountService.DeleteAccountAsync()`, the `DeleteAccountData` Cloud Code script (`Assets/_Project/CloudCode/DeleteAccountData.js`), `DailyServer.DeleteAccountDataAsync()`, a DELETE ACCOUNT button on the signed-in Account screen behind `popup-confirm`, and the privacy policy [`Docs/privacy-policy.md`](../privacy-policy.md).

**What the research found (2026-12-22): a leaderboard entry cannot be deleted from Cloud Code.** The JavaScript Leaderboards SDK (1.1 and 2.0) has no delete or reset method, and Unity documents no way to change an archived week. Unity's Admin API has `deleteLeaderboardPlayerScore` (service-account key, scope `live_ops.leaderboards.scores.delete`, rate limited to 10 requests a second and 1,000 per 30 minutes, "don't call the Admin API on a per-player basis"), but Cloud Code has no documented secrets store, so the key would have to live in the script source. Decided with the developer: **anonymise, and remove by hand on request.** Deleting an account renames the player to `DeletedPilot` first (the boards read the player's current name), then deletes everything else. The rows stay as entries of a player that no longer exists; the weekly one leaves the live board at the reset, the all-time one stays. The privacy policy says so and how to ask for a hand removal (dashboard: Leaderboards, the board's entries). The boards show "DeletedPilot" in place of a deleted account (developer's check, 2026-12-23).

**Order and what is repeatable.**

| Step | What | If it fails |
|---|---|---|
| 1 | Rename the player to `DeletedPilot` (`LeaderboardService.SetPlayerNameAsync`) | Everything stops, nothing deleted |
| 2 | Delete the player's Default Cloud Save data (`Data.Player.DeleteAllAsync`): the `progress` save | Stops; the account is intact |
| 3 | `DeleteAccountData` script: deletes the private `daily` item (attempt counter and ticket) | Logged and skipped: it holds nothing personal |
| 4 | `AuthenticationService.DeleteAccountAsync()` (the sign-in and the player; this also clears the session) | Stops; the player may try again (steps 1 to 3 repeat safely) |
| 5 | On success: forget the account, clear the account caches (`LocalSave.ClearAccountCaches`), sign in as a new anonymous player (3 new attempts) | Logged; the next launch does it |

A failure after step 1 asks the next menu visit to push the real display name back (`UiProfileState.ForgetSyncState`). Uploads are paused for the whole call. **The progress on the device stays** (an anonymous player's again). Refused while offline, busy or signed out.

**The script.** No parameters; it only ever deletes the caller's own item (`context.playerId`). It calls `DataApi.deletePrivateCustomItem(projectId, playerId, "daily")`, a name taken from the SDK's naming pattern that the docs could not confirm: if the deployed SDK names it differently it returns `{ ok: false, code: "NO_DELETE_METHOD", methods: [...] }` and logs the method list. A missing item (404) is fine. **Deploy it** (Window > Services > Deployment, reimport the scripts first, see [leaderboard.md](leaderboard.md#server-scripts-daily-play-structure-pass-7)) to `dev` now and to `production` with the rest at go-live.

**UI.** DELETE ACCOUNT (a danger button under SYNC NOW and SIGN OUT, away from them) opens "DELETE YOUR ACCOUNT?" (the account, the cloud save, nameless scores, the device keeps its progress, cannot be undone). While it runs the status reads DELETING; success is a toast, a refusal one line (`AccountScreen.DeleteErrorText`). A PRIVACY POLICY link sits on the Account screen and in Credits, both reading `AccountLinks.PRIVACY_POLICY_URL`: for now the policy file as the public repository shows it on `main` (decided 2026-12-23), so it gives a 404 until this branch is merged and pushed. **Move it to the developer's website before the full launch.**

**Known edge.** A second device still signed in to a deleted account is not told: its next sync fails (the session is gone) and it shows COULDN'T SAVE until the player signs out of it. Backlog #59.

### Checks (Pass 5)

| Check | Result |
|---|---|
| Compiles | Passed |
| Account screen with the DELETE ACCOUNT button, the confirm popup and the Credits chip (Editor, 16:9) | Looks right |
| `Tools > Account > Run Delete Account Check (Play Mode, dev server)`: deletes the Editor's anonymous test player on `dev` (a dialog asks first, and it refuses outside `dev`) and expects a clean result, no account, a different signed-in player | Passed (developer, 2026-12-23) |
| `DeleteAccountData.js` deployed to `dev` | Done (developer, 2026-12-23) |
| Delete a real account: the boards show "DeletedPilot"; offline is refused; Cancel changes nothing | Passed (developer, 2026-12-23) |
| Privacy policy reviewed, contact filled in, link set | Done (2026-12-23) |

**The developer's checks** were: deploy the script, run the menu check, delete a throwaway account that had board entries (progress stays, 3 new attempts, the old save gone from the dashboard, the deleted username refused), offline and Cancel.

## Hardening and go-live (Pass 6)

### Lost sessions

**The problem (found reading the code, not seen in play).** A device stays signed in through a cached session token. When the service no longer accepts it (the account deleted on another device is the plain case), the Authentication SDK throws the token away and the next anonymous sign-in makes a **new** player. `account.has` stayed set, so the next sync uploaded to that stranger and read ALL SAVED, and SIGN OUT then cleared the device: the progress since the session was lost had no copy in the account.

**The fix.** `account.player` holds the account's player ID (stored at create and sign in; an account from before adopts the current one). Sync, the pick of a save and delete account compare it with the signed-in player first. On a mismatch the device is signed out locally: **the progress stays**, the account caches are cleared, nothing is written to the cloud, and the player is told once (`AccountService.TakeSessionLostNotice`): a SIGNED OUT popup on the menu with SIGN IN, or a line on the Account screen if it was found there. Sign out and delete are refused with `AccountError.SessionLost`. This replaces backlog #59.

**Not covered:** an access token that expires while the game is running and cannot be refreshed shows COULDN'T SAVE until the next launch, which then finds the lost session.

### The same progress on different platforms

The open question was whether the web, Android and the Editor could write the same progress as different JSON and look like a conflict. They cannot through formatting: `SyncPlanner` parses the cloud text and the stored base and writes both again on this device, so every string it compares was written here. The planner check covers a cloud save with different spacing and number format.

**Backlog #63 (false save pick after runs, fixed in Release readiness Pass 1).** A distance or longest-run value that read back with another last digit made the cloud save look changed against the stored base, so the next run was a two-sided conflict (and the same progress on a device with no base was one too). The base was also compared as stored, so one written before a new snapshot field existed would have done the same after an update. Both are covered by the planner check.

**Rule for later content:** an older build drops a badge or plane ID it does not know when it imports, and its next upload removes it from the cloud save. Raise `LocalSave.FORMAT_VERSION` with any new badge or plane once a build without it has been released (the older build then leaves the cloud save alone).

### Checks (Pass 6)

| Check | Result |
|---|---|
| Planner, rules and error mapping, with a differently written cloud save | Passed (Editor, 2026-12-23) |
| Live sync check against `dev`, with the lost session: reported, account forgotten, progress unchanged, nothing written, sign out refused, player told once | Passed (Editor, 2026-12-23) |
| Minified (release) WebGL build | Passed (2026-12-23, local server, release build pointed at `dev` for this one build): starts with no console errors, signs in, reads the attempts from Cloud Code, and the save carried from one address to a second (`KeepWebSave.jspre` survives minification). Not exercised there: account create, sign in and the cloud save (they need a typed password) |
| `production` lets a player write their own cloud save | Open: developer |
| Accounts across web and Android on release builds | Open: developer |
| Progress survives a new itch.io upload of a release build | Open: developer |

The Editor's delete check now refuses to run while an account is signed in (it would delete that account).

### Go-live (developer, in this order)

1. Dashboard, `production`: enable the Username/Password sign-in provider.
2. Dashboard, `production`, Access Control: no statement may deny players writing their own cloud save (`urn:ugs:cloud-save:*`).
3. Deployment window, `production`: reimport the scripts, then deploy `GetDailyState`, `StartRun`, `SubmitScore`, `DeleteAccountData` and the `.ac` (never `DevSetState`).
4. Merge this branch into `main` and push, so the privacy policy link opens.
5. Release builds (Development Build unticked): web and Android. Create an account on one, sign in on the other, fly a competitive run, delete a throwaway account. Upload a second build to the itch.io draft and confirm the progress stayed.
6. Clear the test entries from both `production` boards.
7. Fill in the itch.io generative AI disclosure if it is not done. Making the page public is your call.

Steps and reasons for the leaderboard part are in [leaderboard.md](leaderboard.md#environments-and-go-live-daily-play-structure-pass-9b).

## Keep this device after a sign-in (backlog #72)

Signing in on a device with its own progress and picking THIS DEVICE used to leave the boards and the Profile disagreeing. Fixed in 0.5.4:

- **The account keeps its name.** On the first pick after signing in (no base yet), the upload carries the account's display name and the device takes it; the confirm popup says so. A later conflict between two devices already in the account keeps the picked save's name, as before.
- **The name is held until there is an agreement.** `AccountService.IsNameOnHold` (signed in, and no base or a pick waiting) stops `UiProfileState.SyncToServiceAsync`, so a menu visit cannot rename the account's rows while the pick is open.
- **The account's best is read back.** After a sync, `LeaderboardService.RefreshStoredAllTimeBestAsync` reads the player's own all-time entry (once per player per session), so the Profile's best matches the rank line without a new submit.
- **The old anonymous entry stays.** It belongs to the player left behind, and neither the game nor Cloud Code can delete a board entry (see [Delete account](#delete-account-pass-5)). It can be removed by hand in the dashboard.

## For later passes

- A sync costs a read before every write. If Cloud Save quotas matter, write directly with the lock held from the last sync and read only after a refusal.
- Known edge: a sign-in or account request that times out is abandoned and may still finish later.

## Sign-in reminder (Release readiness Pass 4c)

Backlog #70. A popup on the menu, KEEP YOUR PROGRESS, with CREATE ACCOUNT (the Account screen on the CREATE tab) and NOT NOW. Rules in `Scripts/Account/SignInReminder.cs`, the popup is `popup-signin-reminder` in `MainMenu.uxml`.

| | Rule |
|---|---|
| Who | no account on the device, and 3 finished runs (practice included; the tutorial and quit runs do not count) |
| Web | up to 3 times, at least 7 days apart |
| Android (and the Editor) | once; an update keeps the save, mainly uninstalling loses it |
| When | a moment after the menu shows, only on the menu itself with nothing over it; otherwise the next time |
| Ends | signing in or creating an account stops it on that device for good, also after a sign out or delete |

The wording names the browser on the web and the phone elsewhere. It does not say an update erases progress: a web save carries across uploads (above); what loses it is cleared browser data, a private window, another browser or device, or another site. The flags are device prefs outside the save snapshot. In a Development Build, type `remind_reset` into the Profile name field to start it over (3 finished runs are still needed).
