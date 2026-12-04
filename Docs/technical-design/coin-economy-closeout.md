# Coin economy close-out (Pass 4)

Scope in [plan.md](../plan.md#milestone-coin-economy). The system is described in [coins.md](coins.md).

## Editor hardening sweep (2026-12-03)
Play mode from `Bootstrap` through the real flow, driven from script (menu and pause actions invoked, run ends forced through the game's own systems, coins raised through the game's events). Practice runs only. Tests that started from 990 coins used a backed-up and restored save.

| Checked | Result |
|---|---|
| Quit to menu from pause, after earning 60 | Nothing banked, menu chip unchanged |
| Restart run from pause, after earning 60 | Nothing banked, new run flies |
| Run endings: out of fuel, wrecked, flew too high, hit the deck, out of bounds | Each banks the run's 60 coins once; Game Over's EARNED reads +60 |
| A coin pickup after the run ended (each ending) | Banks nothing, run total unchanged |
| RETRY after each ending, then MAIN MENU | Works; menu chip, Shop and Profile show the same balance |
| App restart (play mode stopped and started) | Balance and lifetime total kept |
| Passing 1,000 coins collected | One toast on Game Over, "COIN STASH TIER 3", with ALL STAR when it was the last badge missing |
| The five dev galleries | No errors |
| Console over the `Bootstrap` runs | No errors or warnings from the game's own code (the effects pack's "Mesh object at version 9" warning remains). The Cloud Code Deploy on Play `Not Found` error seen on 2026-12-01 did not recur |

Nothing needed fixing.

**Earning seen so far** (read from the developer's saved totals, not a controlled test): between the end of Pass 3's testing and this sweep, the Editor save went from 940 coins and 79 runs to 3,440 coins and 82 runs, about 830 coins a run over 3 runs. Run lengths are not known. At that rate COIN STASH tier 3 (1,000) takes one or two runs; weigh it with the device runs when tuning (backlog #39) and when pricing the shop.

Checked in earlier passes and not repeated: payouts per crash kind (Pass 1), the popups, Game Over, share images and screens (Pass 2), pickup spawning over 15,000 units with no overlaps, collection by flying through and the bigger health trigger (Pass 3).

**Not covered:** competitive runs (they would spend attempts and put test scores on the `dev` board; coins are banked by the same `GameManager.EndRun`), real taps and touch, sound by ear, vibration, any build.

## Device checklist
**Builds:** Android Development Build and WebGL Development Build (Brotli, as before). Set the bundle version first if you want to tell the builds apart (still 0.3.3). Afterwards `git checkout -- Data/Plugins/lib_burst_generated.wasm`. Open the overlay with `perf_on` in the Profile name field.

Do each on **Android** and on **WebGL in the phone browser**.

1. **Install over the previous build** (Android): name, stats and badges are kept, coins start at 0.
2. **Coins in the world:** a coin reads as a coin at a distance, apart from the orange Tough building, the red obstacle and the weak points. The glow and the 256 texture look right. None is inside a building.
3. **Collecting:** the `+50` popup, the coin sound and (Android) a light vibration. On WebGL, note any stutter on the first coin.
4. **Crashes:** a perfect crash shows `+10` (Normal) or `+30` (Tough) under the points; other crashes show no coin line.
5. **Totals:** Game Over's EARNED matches the popups; the menu, Shop and Profile balances grow by it. SHARE from Game Over and from Profile shows the same amounts.
6. **Keeping coins:** close the app fully (reload the page on WebGL) and reopen: same balance. Quit to menu and restart from pause add nothing. (A WebGL Build And Run uses a new localhost port each time, which looks like a new player.)
7. **Pickups:** health pickups are easier to catch; judge the new 5 to 20 heights for coins, health pickups and birds, and how often coins appear.
8. **Ranked run** (if you have attempts): coins are added and the score submits; the HUD score at the end matches Game Over, also after a **wrecked** ending.
9. **Frame rate:** in a run, with the overlay. Compare with the last readings (Android about 50 in play, [3d-art-closeout.md](3d-art-closeout.md#device-results)).

**Report back:** device and browser; the EARNED amount and rough length of a few runs (the first real earning data, for the payouts and the badge tiers, backlog #39); anything broken, hard to read or unfair.

**Pass line:** nothing broken or unreadable on either target, coins kept across a restart, and no clear frame-rate drop in a run.

## Device results
- **2026-12-04 (realme 8s, Brave for WebGL; bundle version 0.3.4), run by the developer:** checks **1 to 8 pass**.
- **Frame rate (check 9):** stable at about 50 fps on the Android APK, as in the 3D art pass readings. No WebGL frame rate was reported.
- **Earning:** about 900 coins in a 3.5k run, close to the about 830 a run seen in the Editor.
- **Pass line:** met on what was reported: nothing broken or unreadable, and no drop on Android.
