# Opoint8182 (sequel) — Concept Doc
*(Full subtitle/name still TBD — confirmed as a sequel to the old Flappy-Bird-style plane/buildings game, keeping the "Opoint8182" name)*

Living doc: this gets updated as the concept develops. Resolved sections are recaps of what's already been decided; open items are flagged and kept minimal since this is a hobby project.

---

## 1. Core Concept & Hook — ✅ Resolved
The player flies a plane with limited fuel and deliberately crashes into buildings instead of avoiding them. Crash quality (impact speed into a visible weak point) determines how much fuel you recover — a perfect crash fully refuels. The run is endless and ends only when fuel runs out. The hook: risk/reward crash-aiming (Hill Climb Racing's tension) fused with the destruction fantasy of a demolition game, instead of pure dodge-and-survive.

## 2. Genre, Platform & Format — ✅ Resolved
- Casual endless arcade / vehicular destruction
- Mobile & web
- Unity
- Camera: third-person follow (changed from side-scroller)
- Controls: joystick steer (changed from tap-to-fly)

## 3. Core Gameplay Loop & Mechanics — ✅ Resolved
**Resolved:**
- Buildings have a visible weak point to aim for; crash precision (impact speed, gated on hitting the weak point) determines refuel amount, up to a full "perfect crash" refuel.
- Two building types: **normal** (easy, quick refuel, lower value) and **tough** (requires holding boost to break; boost drains fuel faster and makes steering harder — this is the game's built-in risk lever, rather than a fuel penalty on bad crashes).
- Combo chains for crashing through multiple buildings in quick succession.
- Difficulty ramps as the run goes on via **obstacles** — see #7 for detail.
- **Second fail state confirmed:** crashing into a tough building without enough boost/speed is punishing, not a harmless bounce — either instant death or health loss that eventually kills you. Exact behavior (instant vs. gradual) is intentionally left open to decide via playtest feel, not a gap that needs answering now.
- This introduces **health as a resource alongside fuel** — fuel is the endless-run clock (crash-refuel loop), health is the "don't botch a crash / don't hit the wrong thing" penalty.
- Obstacles come in two tiers: **large obstacle buildings** (bigger, visually distinct from crashable normal/tough buildings, higher penalty on impact) and **small hazards** like birds (lower penalty, more of a reflex/dodge challenge).
- **Altitude bounds (new fail states):** the play space has an upper and lower altitude limit. Ceiling: the player is warned first (countdown pauses while actively descending, only fully resets once back in safe bounds); if they don't descend in time (or keep climbing), the run ends — the plane keeps flying in whatever direction it was already moving (no forced launch skyward), camera stops following, Game Over screen appears. Ground: hitting it ends the run instantly, with the same cosmetic "blast" treatment as a building crash or a health-zero death, Game Over screen appears. Game Over screen: title, final score, and a Restart button that resets the run.
- **Crash-quality formula simplified (Movement & fail-state rework, Pass 2):** now speed-only, gated on hitting the weak point — the angle-into-weak-point term was dropped since pitch became purely cosmetic (Pass 1) and no longer reliably reflects real impact angle.

## 4. Player Experience, Emotion & Fantasy — ✅ Resolved
Cartoonish, over-the-top destruction — chunky debris, screen shake, silly rather than gritty. The feeling should be satisfying/comedic impact, not tense realism.

## 5. Target Audience & Market Context — *partly decided*
**Decided 2026-12-23:** players aged 13 and over (16 and over where the law requires it); not directed at younger children. Distribution is itch.io; **no Google Play release is planned**. Market context was not discussed.

## 6. Narrative, Setting & Tone — ✅ Resolved
Mechanics-first, no story required.

## 7. Progression, Difficulty & Retention — ✅ Resolved
Retention hook beyond the leaderboard = meta-progression (unlockable planes, crash effects, building skins) funded by an in-game currency earned by playing. Currency exists from the start, but the shop/unlocks are explicitly **deferred past alpha/beta/prototype**. **Changed 2026-12-01:** the coin economy was built in **Alpha** (landed 2026-12-04), before the backlog and Alpha close-out; the shop and unlocks **stay in Beta** ([Coins](#coins-decided-2026-12-01-landed-2026-12-04)).

### Coins (decided 2026-12-01, landed 2026-12-04)

- **Two sources.** A **perfect crash** on a Normal or Tough building pays coins, and Tough pays more. **Coin pickups**, collected like health pickups, are a bonus. Nothing else pays: not a non-perfect crash, a mistimed tough hit or a Heal building. There is **no coin building**: in the shared spawn table it would take picks away from the buildings that refuel the plane, a detour that gave no fuel or score would be easy to ignore in a ranked run, and gold would read too much like the yellow Tough building.
- **Starting amounts (to tune from play):** Normal 10, Tough 30, pickup 50 (ten times the first guess, since coins never add to score). The combo multiplier does not change them.
- **Tunable by design.** Income will also set what skins and other shop items cost, so the payouts and the coin pickup spawn rate are kept as editable values in one place, never fixed in code, to be adjusted after playtests. Shop prices are set in Beta, from the earning rates measured by then.
- **Spawning.** Coin pickups spawn **separately** from the weighted spawn table, so they do not push out buildings. The rate is adjustable, and a coin pickup does not overlap a building or a health pickup. Coin pickups, health pickups and birds spawn 5 to 20 high, and both pickups are caught within a 3-unit box. Coins need their own event: every `Restored` event heals the plane.
- **Which runs pay.** Practice runs too. Coins are kept when a run ends for any gameplay reason, not when it is quit or restarted.
- **Saving.** On the device for now, with the spendable balance kept separate from the lifetime total collected (which feeds the COIN STASH badge). Server saving, and whether balances earned before the shop carry over, are Beta decisions.
- **Display.** Crashes and pickups show a coin popup; there is no running coin counter on the HUD. Real totals replace the placeholders on Game Over, the menu, the Profile and the Shop. The Shop's earning text names perfect crashes and pickups (combos do not pay).
- **Assets.** A gold disc with the developer's coin texture, a little emission so it reads bright, and a placeholder sound; a collect sparkle waits with the held-back effects (backlog #42). The Tough building's tint was made more orange so it does not read like a coin.
- **Measured so far:** about 900 coins in a 3.5k run on the phone (2026-12-04). How the system is built: [coins.md](technical-design/coins.md).
- **Coins never add to score.** Crash coins would count the same skill twice, and pickup coins would add spawn luck to the leaderboard.

### End-of-run score bonus (decided 2026-12-01, built 2026-12-04)

- **Formula:** final score = crash score + best combo + best perfect streak, both as plain numbers (backlog #55). It is small by design: every crash scores at least 10 and a perfect one 20, so the bonus cannot pass about 10% of the crash score and needs no cap. A multiplier is a later option if it feels flat.
- **The perfect streak gets stricter:** it ends on a non-perfect crash (as today), **on damage, or on a missed Normal or Tough building** (new, the same as the combo streak), so hard buildings cannot be skipped to protect it. Heal buildings do not affect it. The saved best perfect streak is reset once, because it was earned under the easier rule; badges already earned stay.
- **The final score is the run's score everywhere:** the leaderboards, the high score, NEW BEST, badges, the lifetime total, sharing and practice. The HUD shows the crash score during the run.
- **Game Over presentation:** the crash score counts up, then the cards appear one by one in this order: **Distance, Flattened, Coins, Best Combo, Perfect Streak** (new). Best Combo and Perfect Streak each count onto the score, with a `+N` moving from the card to the score so a small number is still seen; a 0 card appears with no count-up. These count-ups are the breakdown (no separate breakdown line). The rank and NEW BEST! appear only once the final total is shown. The buttons still appear early, and a tap skips to the finished screen (backlog #54). The shared run image gains Perfect Streak; the Profile layout does not change. Five cards need a check on narrow screens.
- **Tap to skip (decided 2026-12-04):** a button that has finished rising works at once, even while the score is still counting; any other tap, one on a button still rising included, only skips.
- **Combo cap x10 (decided 2026-12-04):** the multiplier climbs to x10, reached after 33 chained crashes (x2 after 1, x3 after 3, x4 after 6, as before; then x5 at 9, x6 at 13, x7 at 17, x8 at 22, x9 at 27).
- **Distance (decided 2026-12-04):** shown as before: metres under 1 km, then km, for a run and for the lifetime total.
- **Order:** this lands with the x10 combo cap (backlog #53), before the public Alpha release, because old and new scores do not compare and the all-time board never resets (check `production` for old test scores). Then re-check the server's score bound (#36) and tune the badge tiers (#39).

Difficulty ramp: the run introduces **obstacles that must be avoided** rather than crashed into — hitting one costs fuel/health and gives no reward (two tiers: large obstacle buildings, small hazards like birds — see #3).

**New retention mechanic (Alpha scope):** instead of relying on dark patterns to drive daily return, the plan is a deliberately healthy-usage structure — **3 daily attempts** that can be submitted to the leaderboards (so at most **21 leaderboard attempts per week**), plus a separate practice mode with a **hard 30-minute/day cap** (exact enforcement mechanics TBD), and a **share-to-socials** feature (always opt-in) for posting a high-score or weekly-result card. Explicit design goal: build a daily habit without exploiting the player. Guardrail to hold onto: never sell a way to bypass the attempt/time caps once the Beta shop exists — that's the one move that would turn this into the dark pattern it's designed to avoid. The leaderboard structure, the weekly results flow and the UX "don'ts" this implies are in [Leaderboards & daily attempts](#leaderboards--daily-attempts-decided-2026-10-07) below.

### How to Play tutorial (decided 2026-12-23, built 2026-12-30)

- **A playable guided run** in the real game scene: a fixed sequence of short lessons with one prompt each. A missed lesson repeats; the tutorial cannot be lost.
- **Lessons, in order (working list):** steer; crash into a weak point to refuel; boost through a tough building; avoid obstacles and birds; heal (pickup and heal building); coins and combos.
- **Counts toward nothing:** no attempt or practice time spent; no score, coins, lifetime stats or badges earned (except the two hidden tutorial badges below). It can be replayed freely and works offline.
- **Offered once, on the first PLAY** of a player with no finished runs: learn to fly, or skip. Skipping carries on with the PLAY that was tapped. It is always available from the menu's HOW TO PLAY.
- **The taunt:** a player who skipped the offer and later opens HOW TO PLAY first gets a popup with one line and a button, then a version of the tutorial whose guide text teases them for thinking they were too smart for it. The lessons are the same.
- **Misses in a teasing tutorial (added 2027-01-01):** each miss shows the next of eight teasing tags; the 9th in one run sends the player back to the menu (YOU NEED HELP FROM GOD!!) with the hidden badge CERTIFIED GENIUS. Opening HOW TO PLAY from the menu earns the hidden badge NOT SO SMART, whether the first offer was skipped or accepted.
- **As built:** every watch after the first teases too, and the popup is for skippers until they finish (changed 2027-01-01, backlog #62); quitting the tutorial partway is not a skip; the skipped and finished flags stay on the device, outside the cloud save.

### Leaderboards & daily attempts (decided 2026-10-07)

**Decision:** the daily leaderboard is replaced by a **weekly leaderboard** plus an **all-time leaderboard**, both Unity Leaderboards (UGS) boards. (There is no daily board, no monthly board and no weekly-vs-monthly question any more — backlog #27 is closed by this decision.)

*Why:*
1. The 3-attempts/day hook fits a weekly board: a player who hasn't placed can come back tomorrow, and a player who has placed has to return to hold their spot. Total attempts are capped at 21 a week.
2. A daily board has a dead end: a player who placed #1 has no way to find out after it expires. Weekly resets with a small number of archives fix that with far less data — about 7x fewer archived versions per year than daily (~52 vs ~365).
3. An all-time board alone gets unreachable for new players. The weekly board keeps competition fresh; the all-time board is the long-term record.

**Boards**

| Board | Reset | Update type | Archive | IDs (proposed) |
|---|---|---|---|---|
| Weekly | Fixed weekly schedule: **Monday 00:00 UTC** (chosen and documented here; confirm in the dashboard, see open items) | Keep best (High to Low, Best Score) | **Yes**, on every reset | `weekly_scores` |
| All-time | Never | Keep best | n/a | `alltime_scores` |

The old `daily_scores` board is retired when this ships.

**Submission**
- On run end, submit to **both boards**, but only when the score beats the player's locally stored best *for that board*. The weekly best resets when the weekly version changes. The server's keep-best already ignores lower scores, so the local check exists purely to save API calls (the client-side store is soft: clearing storage only costs a redundant submit).
- Only runs that count as one of the day's 3 leaderboard attempts are submitted (a run needs the ticket its attempt was spent with). **Practice runs never submit.**
- Unused attempts do **not** bank or carry over.
- **Scores go through the server (landed, Daily play structure Pass 7).** Starting a competitive run asks the `StartRun` Cloud Code script to spend the attempt and issue a **run ticket**; the finished run's score is sent to the `SubmitScore` script with that ticket. The server rejects a missing, used or expired ticket and a score above a generous per-second bound (`MAX_SCORE_PER_SECOND` times the server's own elapsed time since the ticket, plus a slack), then writes **both boards itself** with the service token. The clients' own writes to the boards are denied by an access policy (`Deny` / `Write` / `Player` on `urn:ugs:leaderboards:*`), so the ticket path is the only way in. Reads stay open. Details and how to deploy it: [leaderboard.md](technical-design/leaderboard.md#server-scripts-daily-play-structure-pass-7). The bound was tuned from device runs in Pass 9c (about 73 points per second observed at the x4 combo cap, limit 500 per second; re-check when the cap is raised). Release builds talk to the `production` environment and the Editor and Development Builds to `dev` ([Environments](technical-design/leaderboard.md#environments-and-go-live-daily-play-structure-pass-9b)).
- **Why validate in a casual game (decided 2026-10-30).** Cloud Code cannot see gameplay, so this catches impossible scores, replays of one ticket and direct-API writes, not a plausible fake. It is kept because on a public WebGL build one browser-console line could otherwise put an absurd score at #1 on every player's board, results screen and share card (the all-time board would keep it). The bound is deliberately loose and tuned from the logged `{ score, elapsedSec }` pairs; a bad entry that still gets through is removed by hand in the dashboard. Rate limiting and call abuse are **not** reasons for it (Unity rate-limits on its side, and Cloud Code adds calls rather than removing any).
- Game Over shows the player's rank for the weekly board, taken from the `SubmitScore` reply (no extra call). A negative change shows the rank only — never a red ▼ and never "you dropped N places". The chip's status reads "THIS WEEK · N LEFT TODAY", then "THIS WEEK · DONE TODAY" after the last attempt; the weekly rank is never called locked or final, since other players can pass it until Monday.
- **No BANK IT or RETRY NOW button (decided 2026-10-28, Daily play structure Pass 6).** The mockup's BANK IT ("save the other two attempts") belonged to a daily board. With the weekly keep-best board the best score is already saved when the run ends, unused attempts never carry over, and "banked attempts" are on the don't-build list below, so Game Over has no such button. Attempts 1-2: RETRY primary with "N attempts left today". After the last attempt: LEADERBOARD primary with "new attempts in Nh" (whole hours) and PRACTICE offered as the next thing to do. Practice: RETRY.

**Daily attempts: day boundary and time source (decided 2026-10-28, landed Pass 7).** The attempt day is the **server's UTC day** (00:00 UTC, matching the weekly reset); device clocks cannot be trusted (change the clock, regain attempts). The 3 attempts live **on the server**: one Cloud Save item per player, keyed only by the authenticated player id (nothing is keyed to the device, so an optional sign-in later carries the same data), holding the day, the attempts used and the current run ticket. `StartRun` spends an attempt at run start (a kill, a quit or an abandoned run all count) in one lock-guarded write, so two quick calls cannot both pass. **Practice time stays local and soft**, counted on the server's day once the server has answered (it affects no board). **Offline policy:** while the server cannot be reached, competitive PLAY is unavailable with a neutral "CAN'T REACH THE SERVER" line (practice still works); nothing is spent without a ticket, so no score is ever lost to a failed start. A run that cannot submit at the end (offline) keeps its ticket and offers a retry.

**"You placed" results flow (the archive use)**
- On game launch, once the player is authenticated, the client fetches the weekly board's versions (see the SDK note). It compares the newest archived version's ID with the last version ID it has already shown a result for (stored locally).
- If they differ, the client queries that archived version for the player's own entry, plus the top scores and total entry count, and shows the **Last week's results** screen (mockup S11) between the splash/loading screen and the main menu, never mid-session. A player with a ranked run sees their rank, "of N pilots", their best score and an **optional** share button. A player without one sees the same layout, neutrally, with no share. Either way the new version ID is recorded so the screen shows once. A player who was away for several weeks sees only the most recent closed week.
- A fresh install (no stored version ID yet) records the newest archived ID silently and shows nothing, so a brand-new player doesn't get a "no ranked run" screen on day one. (The anonymous identity limitation applies: a reinstall looks like a new player.)
- The player can also view last week's top scores/winner from the leaderboard screen, which doubles as the entry point to past weeks.
- **Past-weeks browsing is limited to the last 4 archived weekly versions**, using the SDK's `Limit` option on the versions query. This is a client-side display limit: stored archives keep accumulating and no way to prune them has been found. The leaderboard screen (mockup S07) steps back through those 4 weeks in place, read-only, with the date range and a FINAL tag. Archived versions never change, so they can be cached for the whole session (or persisted).
- The per-leaderboard archive cap is 10,000 versions, deleted oldest-first, irrelevant at weekly cadence (~52 a year).

**Share to socials (landed, Daily play structure Pass 8).** Opt-in only, on a tap, never automatic. SHARE exports the **game's own screen as an image with its buttons dropped**, not a designed poster: the Game Over screen for a run (score, end cause, the stat chips, NEW BEST! or YOUR BEST, and the rank chip with the player's name where the remaining attempts go; a practice run is tagged PRACTICE RUN and carries no rank), the Last week's results layout for a leaderboard result (this week, an earlier week, last week, all-time: the top five on the left, the player's finish on the right), and the Profile screen (a SHARE button on Profile, added in this pass). Each comes with a one-line text and no link yet. **Platforms:** Android opens the system share sheet with the image and the text and needs **no permission** (the image is served from the app's cache; saving to the gallery was left out on purpose because it needs a storage permission on Android 8-9, and the sheet offers Save itself); WebGL **downloads the PNG** (the Web Share API is too uneven across browsers); the Editor writes the PNG to a folder. **NEW BEST! / YOUR BEST** compare a competitive run with the stored all-time best (a practice run is never a new best) and show on the real Game Over screen too. Details: [share.md](technical-design/share.md).

**Player profile and run stats (landed, Player profile & run stats milestone, 2026-11-04).** All local (`PlayerPrefs`, soft: clearing storage resets it), no account. **Stats:** the Profile's six tiles (high score, distance, buildings, best combo, runs, perfect crashes) and the Game Over chips are real; every run counts toward the totals, practice included, except the high score, which is competitive-only like the boards; a run left before it ends (quit to menu, a restart) is not recorded. **Best combo is a streak, not the capped multiplier:** buildings crashed in a row without a mistake, uncapped; a hazard hit (a mistimed tough hit included) or a missed building ends it, the combo window lapsing does not. **The player's best** (Game Over's NEW BEST / YOUR BEST and the Profile's HIGH SCORE) is the larger of the local high score and the server-confirmed all-time best. **Display name:** chosen by the player (a generated name on first launch), saved, 3-16 ASCII letters, digits, `_` or `-` (Unity Authentication refuses spaces), checked against a short client-side blocklist, and sent to Unity Authentication so the boards show it; Unity adds a `#1234` tag, shown muted beside the name. A server-side check is the later option if the boards need it. **Badges:** 11 counted badges in three tiers (bronze, silver, gold; tier 3 is the easiest) plus hidden ones, which are not counted, show only once earned and come first with a pulsing gold outline; the hidden badges so far are ALL STAR (every counted badge at least tier 3) and SKY LEGEND (every tier of every counted badge), and easter eggs will earn hidden badges through one call. An unlock is announced by one neutral toast on Game Over and, for a hidden badge, a pip on the Profile tile and the menu's PROFILE chip. The Profile shows the badges the player picked (up to 6, earned only) on the Achievements screen, which lists every badge with its tier pips and opens a tier popup. The tier thresholds are tuned from play (Backlog and Alpha close-out Pass 4) and COIN STASH counts the lifetime coins earned (since the Coin economy milestone). Systems: [player-stats.md](technical-design/player-stats.md), [profile-name.md](technical-design/profile-name.md), [badges.md](technical-design/badges.md).

**SDK notes** (verified against the installed `com.unity.services.leaderboards` **2.3.4**; method names have changed between versions, so re-check on upgrade). Live board: `AddPlayerScoreAsync`, `GetScoresAsync`, `GetPlayerScoreAsync`, `GetPlayerRangeAsync`. Archive/version calls: `GetVersionsAsync(leaderboardId, GetVersionsOptions { Limit })` returns `LeaderboardVersions` with the **live `VersionId`**, **`NextReset`** (for the reset label), `TotalArchivedVersions` and `Results` (a list of `LeaderboardVersion` with `Id`, `Start`, `End`), newest first — so one call covers the "did a week reset?" check, the reset label and the 4-week browse list. Archived entries: `GetVersionPlayerScoreAsync` (own entry; a player with no entry is expected to surface as a `LeaderboardsException` with reason `EntryNotFound` — the reason exists in the enum but this is untested, confirm in the spike), `GetVersionPlayerRangeAsync`, `GetVersionScoresAsync` (top N; the page also carries the total count used for "of N pilots · top X%"), `GetVersionScoresByPlayerIdsAsync`. Ranks are zero-based (add 1 for display).

**Call budget and polling rules.** Pricing and call allowances are unconfirmed (see open items), and the per-user call allowance is the constraint most worth designing around:
- **No polling.** No auto-refresh timers and no background fetches.
- Fetch leaderboard data only when the leaderboard screen opens, and right after a successful submission.
- Cache results client-side with a short TTL (a minute or two) and reuse the cache when the player re-enters the screen. Archived weeks are immutable, so cache them for longer.
- A manual refresh button, if one exists, gets a cooldown.
- Skip submissions that can't improve the player's best (see Submission).
- Rough estimate per session (one `GetVersionsAsync` at launch; one-time-per-week results = 2 more; viewing the weekly tab = 2 calls, the all-time tab = 2, each past week stepped to = 2 once; submissions only on a new best, at most 2 per run): **about 3 calls on a launch with nothing new, 5–10 on a typical session**, worst case on the order of a dozen. Sign-in is a separate Authentication call. At several sessions a week this is in the low hundreds of calls per user per month, which is why the rules above matter if the 500-calls-per-user figure is real.

**UX rules (design constraints).** This game deliberately avoids dark patterns. The following must **not** be built:
- Push notifications about rank changes ("someone passed you!").
- Urgency copy or countdowns designed to pressure play. A neutral "resets in X days" label is fine; styling must stay neutral (no red, pulsing or last-chance treatment).
- Streak counters, or any penalty for missing a day.
- Banked or carried-over attempts.
- Loss framing on the weekly results screen or anywhere else: show rank and score neutrally, no "you dropped N places".
- Auto-opening the share sheet. Sharing is always opt-in.
- Any future shop item that bypasses or extends the attempt or practice-time caps (the existing guardrail, restated).

**Anonymous identity (limitation).** UGS anonymous sign-in stores its token in local storage (PlayerPrefs / IndexedDB on WebGL). Clearing site data or reinstalling creates a brand-new player: scores, archive placements, the server-held attempts and the locally stored "last shown results" version don't carry over, so the 3-attempts/day cap is per anonymous identity, not per person (the practice cap stays a soft local one). This is accepted (consistent with "no accounts, as anonymous as possible") and is why the local best-score checks are treated as a soft optimisation only. An optional account that carries progress past this is decided for Beta ([Accounts and cloud save](#accounts-and-cloud-save-decided-2026-12-14-not-built-yet)); anonymous play keeps the limitation.

**Open items**
1. **Weekly reset time:** ~~Monday 00:00 UTC is the working choice; confirm the cron/schedule and archive-on-reset.~~ Confirmed 2026-10-25 (Daily play structure, Pass 2 spike): `weekly_scores` reports `nextReset` `2026-10-26T00:00:00Z` (a Monday, 00:00 UTC) and a reset archives the version with its entries. Spike results: [leaderboard.md](technical-design/leaderboard.md#weekly--all-time-spike-results-daily-play-structure-pass-2).
2. **Day-boundary / time-source enforcement** for the 3 attempts/day: ~~server time via Cloud Code~~ Resolved (Daily play structure Pass 7, 2026-10-30): the server holds the attempts and the day, see above and [daily-play.md](technical-design/daily-play.md). Practice time stays a local soft cap.
3. **Pricing and call allowances are unconfirmed.** Unity's pricing pages disagree: one snapshot lists a free tier of 50,000 MAU with 500 calls per user and 50 leaderboards stored per user and a small per-user fee beyond that; a newer snapshot says Leaderboards is "free for a limited time". One version of the archive docs also says each archived version counts toward the leaderboards-stored-per-user number (which could matter at ~52 versions a year per board). Verify in the current Unity dashboard before relying on any number here. LootLocker remains the fallback backend.
4. **Archive pruning:** no way to prune stored archives has been found; the 4-week limit is display-only.
5. **Results screen for players who never ranked:** ~~the flow shows a neutral screen "either way"; consider skipping it.~~ Decided 2026-10-26 (Daily play structure, Pass 4): a player who has never submitted a ranked run (a stored best above 0 on either board) gets no results screen; the week is still recorded. The neutral no-rank layout is only for a player who has ranked before but not in the closed week.
6. Reset-label and results copy to be checked against the UX rules (the mockup's "WEEKLY RESETS IN 6h 12m" chip is a granular countdown; prefer days, with hours only on the final day, in neutral styling). Done in Pass 4: the chip shows "N DAYS", then whole hours ("6h") on the last day, never minutes, in neutral styling.

## 8. Art & Audio Direction — *audio decided 2026-10-24, art left open*
Cartoonish crash feel is set (see #4). **Audio: sound effects only. The game has no music or background music, ever (a design choice, not a gap).** SFX direction: short, punchy, cartoonish cues for every action (crash tiers, hits, pickups, combo steps, boost, warnings, run end, UI), with priority between sounds so a warning or a perfect crash is never buried; the current clips are generated stand-ins to be replaced by real ones by name (`Docs/technical-design/audio.md`). **Haptics** (Android phones): a light tick on every UI press, medium for crashes and hits, heavy for a perfect crash, and a multi-pulse crash rhythm when the run ends, each a tunable pattern (`haptics.md`); the player can turn haptics off, scale screen shake from 0 to 150%, and set the sound level. The plane / building visual style is still open — probably easier to nail down once there's a rough prototype to look at.

## 9. Multiplayer & Social Design — N/A
Skipped — single-player with an asynchronous leaderboard, not multiplayer/social.

## 10. Scope, Technical Constraints & Team — ✅ Resolved
Solo project.

## 11. Business Model & Monetization — non-commercial for now, tentative direction if that changes
Currently a free, non-commercial hobby project — no ads, ever, no account creation, no cloud saves, and as anonymous a leaderboard as possible.

**Decided 2026-12-09 (amended 2026-12-14): the Alpha stays a closed testing build and is not released publicly.** Coins and progress live on the device today (and the anonymous player with them), so a web player would lose them when the WebGL build is updated, and could not carry the coins they earned on the web build to the paid app. The public release therefore waits for cloud saves and an **optional** account link, which are built in **Beta**; the `production` server is not used until then. "No account creation, no cloud saves" above holds only until that milestone lands; accounts stay optional, and anonymous play stays possible.

If monetization is added later (before full launch), current thinking — **not yet committed**: keep the base game free, and add a single optional one-time **"Supporter Pack"** (bonus skins/crash effects + a small leaderboard nod, e.g. a display-name effect) rather than paywalling the base game or selling individual cosmetics à la carte. Web build (itch.io) is the more flexible venue for this since it avoids mobile app store in-app-purchase requirements; mobile would need the pack implemented as a real IAP item if pursued there. Guardrail already established in #7 still applies: never sell a way to bypass the attempt/time caps.

**Direction under consideration (2026-10-28, not yet committed):** the Android build becomes a **paid** app and the WebGL build stays **free**. The paid APK unlocks extra cosmetics only (skins, crash effects), as a way to support the developer; gameplay, attempts, practice time and leaderboards are identical on both. This replaces the Supporter Pack idea for Android (a paid app avoids in-app-purchase plumbing but needs a Play Console listing and store fee). Open questions: whether cosmetics unlocked on the APK should show on the leaderboard or profile of that player only, and whether web players ever get a way to buy them (probably not). The "no account creation, no cloud saves" line above is already softened by Daily play structure (anonymous sign-in, and Cloud Save for the server-side attempt counter); **optional account linking** (sign in to keep progress across devices) is planned for Beta, see plan.md.

### Accounts and cloud save (decided 2026-12-14, not built yet)

- **Optional.** Anonymous play stays as it is. **Changed 2027-01-01** (was: nothing nags the player to sign up): a reminder that progress without an account is only on that device or browser, after 3 finished runs; on the web up to 3 times at least a week apart, on Android once, never again after signing in ([cloud-save.md](technical-design/cloud-save.md#sign-in-reminder-release-readiness-pass-4c)).
- **Sign-in:** a username and password (Unity Authentication), the same on web and Android. No email is collected and there is no in-game password reset. The username is private and separate from the display name. Why: it is built into the Unity package and needs no third party or platform plugin; Unity Player Accounts lists no web support.
- **What follows the player:** lifetime stats, badges and picks, coins (balance and lifetime total), display name and equipped plane. Settings and practice time stay on each device. Leaderboard entries and daily attempts follow the signed-in account.
- **When cloud save runs:** only for players with an account. Creating one from an anonymous player keeps the same player, so nothing is lost.
- **Two saves:** when signing in, or when two devices both changed since the last sync, both are shown and the player picks one; the other is discarded. If only one side changed, it wins without asking.
- **Sign out:** uploads first (refused while offline), then clears local progress and starts a fresh anonymous player, who gets 3 new daily attempts. Accepted: clearing browser data already does this.
- **Coins:** the cloud save stores what the game reports. Coins buy only cosmetics and never touch the boards; revisit in the Shop milestone.
- **Open on web and Android (decided 2026-12-15):** anyone can create an account on either build. Making accounts a paid-app feature was considered and dropped: a save is a few KB, the web is where a save is most fragile, and a paid-only backup would read as holding the player's data hostage. The paid app's pull is the carry-over instead: on a fresh install of the app (never on the web) the menu asks once, "played before?", and signing in brings the progress over. Whether coins carried from the web count in full once the shop exists is left to the Shop milestone.
- **Delete account:** in the game, removing the cloud save, the server-side attempt record and the sign-in, with a privacy policy published before any public release. **Leaderboard entries are anonymised, not removed (decided 2026-12-22):** a script cannot delete a board entry (only Unity's Admin API can, with a service-account key that has nowhere safe to live), so the player is renamed to a neutral name first and a full removal is done by hand on request. The progress on the device stays.

## 12. Success Criteria & Definition of Done — ✅ Resolved
"Done" is defined per milestone rather than a single vibe check — see the Design Spec section below. Prototype is considered done after Milestone 2; MVP is considered done after Milestone 5.

---

## Design Spec — Development Phases & Milestones

### Prototype / MVP (five milestones — each a testable checkpoint on its own)

1. **Core loop, bare minimum.** Plane movement, joystick steering, one building type (normal only, weak-point crash), fuel gain/loss, run ends when fuel hits zero. Minimal UI (fuel gauge only). *Purpose: validate that flying and crashing feels good before anything else is built.*
2. **Building types + scoring.** Adds tough buildings, the boost mechanic, health as a second resource (from mistimed tough-building crashes), and a simple visible score. **Prototype is considered done here** — the full core resource loop (fuel + health + score) is playable.
3. **Obstacles, combos, recovery.** Adds the two-tier obstacle system (large obstacle buildings, small hazards like birds), combo chain scoring, and health pickups to recover from bad crashes/obstacle hits.
4. **Difficulty ramp.** Obstacle/building density and toughness increase over the length of a run.
5. **Feel polish.** Camera effects (shake, follow-tightening on boost, etc.) and general juice. **MVP is considered done here.**

### Alpha (after MVP)
- Live leaderboard — **backend decided (2026-10-05): Unity Leaderboards (UGS)** with anonymous sign-in, over LootLocker. Why: first-party for Unity 6, anonymous auth supported, Cloud Code can validate scores server-side (client submit disabled) and hold the daily-attempt counter (both landed in Daily play structure Pass 7), Authentication is free, REST API is an exit path. Board shape: **a weekly (Monday 00:00 UTC, archived) board plus an all-time board**, both keep-best — see [Leaderboards & daily attempts](#leaderboards--daily-attempts-decided-2026-10-07) (this replaced the original daily-reset board on 2026-10-07; the Live leaderboard milestone shipped with the daily `daily_scores` board, and the rework is tracked as backlog #28). Game Over shows the player's weekly rank with a trend vs. the player's previous attempt that week (client-side `PlayerPrefs`, soft); negative changes show the rank only. Display names deferred to the UI/art pass (2026-10-07: the profile/display-name UI lands as a shell in the UI/art pass; the real generated-name + rename logic is the unscoped "Player profile & run stats" milestone). Score submission: **client-side via the Leaderboards SDK for the Live leaderboard milestone; since Daily play structure Pass 7 it goes through the Cloud Code `StartRun` / `SubmitScore` scripts (client board writes denied by an access policy)**, where the 3-attempts/day counter lives and a sanity check (reject impossible scores) rides in the same script. Cloud Code is Unity-hosted serverless — no own server — and effectively free at hobby scale (free tier 1M invocations/20 compute-hours per month; $1.50 per extra million invocations). It cannot detect a plausible fake score, only impossible ones and direct-API abuse; bad entries that still get through are removed manually via the dashboard/Admin API. Keep submission behind one thin `LeaderboardService` class so the switch is a one-file change. Accepted risks: Leaderboards pricing and call allowances are unconfirmed — Unity's pricing pages disagree and one snapshot says "free for a limited time" (LootLocker is the fallback; see the open items in the Leaderboards section); anonymous player ID is tied to local storage, so clearing PlayerPrefs/browser data creates a new identity — scores, weekly placements and the server-held attempts don't carry over (a fresh player starts with 3 attempts), so the cap is per anonymous identity, not per person (consistent with "no accounts, as anonymous as possible"); WebGL support for Authentication/Leaderboards unconfirmed in docs, to be verified by a spike before building UI.
- Better UI/art, replacing the prototype's placeholder visuals.
- Weekly + all-time leaderboard rework (weekly archived board, all-time board, "last week's results" screen, call-budget rules) — see [Leaderboards & daily attempts](#leaderboards--daily-attempts-decided-2026-10-07); tracked as backlog #28.
- The daily play structure (3 leaderboard attempts/day = at most 21 a week, 30-min practice cap, opt-in share-to-socials) — see #7, since it depends on the leaderboard existing.
- Coin economy (earning and saving only, no shop; landed 2026-12-04) and the end-of-run score bonus (decided 2026-12-01, built 2026-12-04) — see [Coins](#coins-decided-2026-12-01-landed-2026-12-04) and [End-of-run score bonus](#end-of-run-score-bonus-decided-2026-12-01-built-2026-12-04) under #7.
- Player profile and run stats (persisted lifetime stats, per-run stats and NEW BEST, a saved display name shown on the boards, tiered and hidden badges with an Achievements screen) — landed, see [Player profile and run stats](#7-progression-difficulty--retention---resolved) under #7.

### Beta (after Alpha)
- Shop, currency, economy — unlockable planes, crash effects, building skins (see #7). Guardrail: attempt/time caps from Alpha stay un-monetized. (2026-12-01: earning and saving coins moved into Alpha; the shop and unlocks stay here.)

### Full Launch (after Beta)
- Polished, complete version of everything above. No additional major systems currently planned beyond what Beta introduces.

### Build & deployment order
- Iterate in the Unity Editor first.
- Test on Android once a substantial set of milestones is built.
- Deploy to web (Vercel or itch.io) only after the full MVP (all five milestones) is complete.

### Platform note: orientation
The game is landscape-only. Not an issue on desktop, but the web build needs to explicitly detect portrait on Android browsers and prompt/force the player to rotate their device.

---

## Ideas raised but not yet decided (parking lot)
- Daily seeded run (same building layout for everyone, separate leaderboard) — strongest candidate for a hook beyond raw high-score chasing
- Rare "golden building" spawns for a disproportionate score/fuel bonus
- Building weight classes beyond normal/tough, if the two-tier system ends up feeling thin

### Difficulty ramp — engagement levers (2026-09-22)
Flagged while reviewing Pass 2 (difficulty ramp curve): "more/harder" via density + tough/normal ratio is not on its own a sustainable engagement design — it plateaus into "this is just how it is now" and a skilled player eventually pattern-matches the steady state. Concrete levers to draw from when Pass 2's spawn algorithm gets revisited (backlog item — see progress.md):

- ~~**Stagger plateaus instead of one global max-distance.**~~ Implemented, Feel polish Pass 6 (resolves backlog #17 in part). Density, tough/normal ratio, and pickup rarity currently share one ramp cap. Spreading them out (ratio caps earliest, density a bit later, pickup rarity latest) gives the player a sequence of distinct phases instead of hitting the ceiling all at once — cheap, meaningfully extends the feeling of progression.
- **Modulate post-plateau intensity with a slow oscillator, don't leave it flat.** Left 4 Dead's "AI Director" trick: even at max difficulty, alternate tension spikes with brief relief rather than holding a flat ceiling. Cheap fake: multiply spawn-rate/toughness by `1 + amplitude * sin(slowFrequency * distance)` after the plateau. **Deferred (developer decision, 2026-09-26): explicitly held back out of Pass 6, revisit once playtest results on the staggered plateaus + chunk spawning are in — see backlog #19.**
- ~~**Add pattern/chunk-based spawning, not just independent per-item probability.**~~ Implemented, Feel polish Pass 6 (resolves backlog #17 in part). Independent weighted rolls eventually get pattern-matched by a skilled player and stop demanding attention. Pre-authored or semi-random chunks (clusters with internal structure, pool grows with distance) create arrangement variety a flat probability table can't — Subway Surfers / Mario Maker-style segment generation.
- **Use the "golden building" parking-lot idea (above) as the actual answer to "becomes easy at plateau."** Inject rare high-risk/high-reward spawns at a flat, non-escalating rate once past the ramp, instead of trying to keep scaling the baseline. Doesn't violate the "don't scale to infinity" constraint — the rate stays flat — but keeps forcing fresh decisions in a fully mastered steady state.
- **Consider a second axis orthogonal to density/toughness: base flight/scroll speed, slowly increasing and separately capped.** What Temple Run/Subway Surfers lean on — raises the reaction-time bar independent of building composition, composes with everything else here.
- **Make pickup recovery a risk decision, not just a probability gate.** Instead of (or alongside) making pickups rarer, place them in progressively riskier positions late-run (closer to obstacles, requiring a tighter line) so recovery itself becomes a skill test — consistent with the risk/reward identity the boost mechanic and perfect-crash refuel already establish.
