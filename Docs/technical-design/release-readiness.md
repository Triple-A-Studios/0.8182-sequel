# Release readiness

Beta milestone, branch `beta-ms19/release-readiness` ([plan.md](../plan.md#milestone-release-readiness)). It ends ready but not live: nothing here touches itch.io or the `production` server (backlog #60).

## Hardening (Pass 5)

- The sign-in reminder now stops as soon as an account is created or signed in to (`AccountService.RememberAccount`). Before, it stopped only when the menu next saw the account, so signing out straight away on the Account screen left it running.
- The sync planner and rules check (`Tools > Account`) passes, the #63 cases included.

## Device checks (Pass 5)

Release builds (Development Build off) on Android and WebGL. The passes were checked one by one; this is the check of the whole milestone in release builds.

**Before building:** set `m_releaseEnvironmentName` on the Bootstrap scene object to `dev` for these checks, and put `production` back afterwards (never committed). There are no dev commands in a release build, so the checks need a player with no progress:

- **Web:** a private window.
- **Android:** the Package Name is unchanged, so a release build installs over the development one and keeps its data. Uninstall first (progress that is not in an account is lost), or build under another Package Name.

**After building:** `git checkout -- Data/Plugins/lib_burst_generated.wasm`.

In this order, because an account ends the reminder:

1. The game starts and reaches the menu; attempts show. On web, no console errors, and a portrait page shows the rotate prompt. A fresh app asks "played before?": say no.
2. PLAY: the tutorial is offered. SKIP.
3. HOW TO PLAY: the popup, the NOT SO SMART toast and the teasing lines. Miss nine times: back to the menu with YOU NEED HELP FROM GOD and CERTIFIED GENIUS (#61, #62).
4. Finish three runs: the sign-in reminder shows on the menu, once (#70). In these runs, buildings rise from the ground and birds come in flocks (#68, #69).
5. Pause: the sensitivity and joystick size sliders act on the next touch and are kept after a restart (#67).
6. CREATE ACCOUNT (a throwaway name): the warning, the I UNDERSTAND tick, the keyboard hint and SHOW (#57, #58).
7. Finish two or three runs, close and reopen: no save pick, no reminder (#63, #70).
8. Sign in to that account on the other platform: the progress comes across, and runs there bring no save pick (#63).
9. A competitive run's score reaches the board; the share image works; Android vibrates.

### Results

| Check | Android | WebGL |
|---|---|---|
| 1 to 9 | Passed (2027-01-01) | Passed (2027-01-01) |
