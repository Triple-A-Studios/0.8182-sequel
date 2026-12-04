# Coins (Coin economy milestone)

`Scripts/Coins/` (`CoinTuning.cs`, `CoinWallet.cs`, `CoinEvents.cs`), namespace `Opoint8182.Coins`. The rules are in [design-doc.md](../design-doc.md#coins-decided-2026-12-01-landed-2026-12-04). This file covers what is built. That is earning from perfect crashes and saving (Pass 1), showing coins in the UI (Pass 2) and coin pickups (Pass 3).

## Tuning

`CoinTuning` is a ScriptableObject at `Resources/CoinTuning.asset`, the one place for the economy's numbers: payouts will also set what shop items cost, so they are meant to be adjusted after playtests. `Tools > Coins > Select Tuning` selects it (and creates it with the defaults only when it is missing, so tuned values are kept). `CoinTuning.Current` loads it, and falls back to the code defaults with a warning if it is missing.

| Field | Default |
|---|---|
| Normal perfect payout | 10 |
| Tough perfect payout | 30 |
| Pickup value | 50 |
| Pickup spacing (average distance between coin pickups; smaller means more) | 300 |
| Pickup spacing jitter (each gap is the spacing plus or minus up to this) | 100 |

The coin heights and lane clearances are on `SpawnManager` in `Prototype.unity`, with the rest of the spawn setup.

## Earning

`CoinTuning.PayoutFor(source, quality, countsForCombo)` is the one definition of what a crash pays, taking the arguments of `CombatEvents.Crashed`: a perfect crash (`quality >= 1`) on a normal or tough `Building`. Everything else pays 0, a mistimed tough hit included. `HealBuilding` raises no `Crashed`, so it never pays. The combo multiplier is not used.

`RunStatsTracker` ([player-stats.md](player-stats.md#per-run-stats-and-new-best-pass-2)) adds the payouts up during the run and puts them in `RunStats.Coins`. It stops counting at its snapshot, so a crash after the run ended pays nothing.

## Pickups (Pass 3)

`Prefabs/Pickups/CoinPickup.prefab`: a 3 x 3 x 3 trigger with `CoinPickup` (`Scripts/Pickup`) and `PickupMotion` (the same spin and bob as the health pickup), and under `Visual` the developer's `Prefabs/Misc/CoinPickupVisual.prefab` at scale 0.75 (a disc about 1.5 wide, no shadow casting). The disc is the weak point's mesh with its own material, `Art/Models/Misc/Materials/Mat_Coin.mat` (URP Lit, so the weak points' `Mat_Weakpoint` is separate): a gold tint over the developer's `Art/Textures/Tex_Coin.png` (Max Size 256, like the weak point's `Tex_Weakpoint_base`), with emission on (the same texture as the emission map) so it reads bright. Emission adds next to no cost here; the scene's bloom (already on, threshold 1) can pick up its brightest parts. If bloom is ever turned off for performance (backlog #40), the coin keeps its brightness and loses only the glow.

Flying through it raises `CoinEvents.PickupCollected(value, position)` once. `RunStatsTracker` adds it to the run's coins (so it is banked like a crash payout, and ignored after the run ended), `HudPresenter` shows a coin-only popup, `GameplaySfx` plays `SfxId.Coin` and `GameplayHaptics` a Light tick. It is a bus of its own because everything raised as `CombatEvents.Restored` heals the plane. A pickup gives no health, fuel, score or combo, and missing one costs nothing.

Where they appear is in [spawning.md](spawning.md#coin-pickups-coin-economy-pass-3).

## Saving

`GameManager.EndRun` is the only place coins are banked: `PlayerStats.RecordRun` adds them to the lifetime total (`CoinsCollected`, `stats.coins`, which feeds the COIN STASH [badge](badges.md)), then `CoinWallet.Add` adds them to the balance (`coins.balance`). Every run-end cause goes through it, practice runs included. A run that is quit or restarted never reaches it, so it keeps no coins.

`CoinWallet` is static, saved in `PlayerPrefs` like `PlayerStats` (local and soft), saturates at `int.MaxValue` and raises `Changed`. It is kept apart from the lifetime total so that spending, when the shop exists, lowers only the balance.

## Where coins show (Pass 2)

| Place | Shows | From |
|---|---|---|
| Crash popup | what that crash paid (`+10` and a coin dot), only on a paying crash; a pickup shows the coin line alone | `HudPresenter.OnPointsAwarded`: `CoinTuning.PerfectPayoutFor(source)` for a perfect crash |
| Game Over, EARNED chip | the run's coins (`+40`; `+0` when none) | `LastRun.Coins` |
| Shared run image | the same | `ShareCardData.ForRun(..., stats)`; without stats (the galleries) the sample amount |
| Main menu chip, Shop chip, Profile (and its shared image) | the balance | `CoinWallet.Balance` through `RunStatsFormat.Count` |

`ScoreSystem.PointsAwarded` passes the crashed `ICrashSource` (it passed only the impact point before), so the HUD can ask what it paid without the score system knowing about coins. The popup and `RunStatsTracker` use the same `CoinTuning` rule. The menu reads the balance when it is built, which is after every run (the menu scene is loaded again); the Shop and the Profile read it again each time they open. A balance changed while the menu is up (the Editor reset) shows on the chip only after the menu is rebuilt. The HUD has no running coin counter. The Shop's footnote (`ShopPlaceholderData.FOOTNOTE`) names perfect crashes and coin pickups.

## Testing

- The Console logs each payout (`[Coins] perfect crash +10 (10 this run)`, `[Coins] pickup +50 (60 this run)`) and each run end (`[Coins] run earned 40, balance 40, lifetime 40`).
- `Tools > Coins`: Log Coins, Reset Coins (the balance and the lifetime total only; the other stats and the badges are untouched), Select Tuning.
- `Tools > Player Stats > Reset Stats` clears the lifetime coin total but not the balance, so use Reset Coins to clear both.
