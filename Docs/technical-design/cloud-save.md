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

## For later passes

- `LeaderboardService` keeps local bests that decide whether a score is sent. Clear them when the account changes.
