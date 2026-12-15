using System.Collections.Generic;
using Opoint8182.Account;
using Opoint8182.Badges;
using Opoint8182.Coins;
using Opoint8182.Daily;
using Opoint8182.Leaderboard;
using Opoint8182.Stats;
using Opoint8182.UI;
using UnityEditor;
using UnityEngine;

namespace Opoint8182.AccountEditor
{
	/// <summary>
	/// Editor checks for the local save snapshot (<see cref="LocalSave"/>): a log of what a snapshot holds, and a round-trip check that
	/// builds a known state, exports it, clears the device, imports it back and compares. It changes the progress saved in this Editor's
	/// <c>PlayerPrefs</c> while it runs and puts the original back at the end (the stored leaderboard bests are not put back; a best that
	/// is missing only costs one redundant submit).
	/// </summary>
	public static class LocalSaveMenu
	{
		[MenuItem("Tools/Account/Log Local Save")]
		private static void LogSnapshot()
		{
			var snapshot = LocalSave.Export();
			Debug.Log($"[LocalSave] empty: {snapshot.IsEmpty}\n{snapshot.ToJson()}");
		}

		[MenuItem("Tools/Account/Run Local Save Round-Trip Check")]
		private static void RunMenu() => RunRoundTripCheck();

		/// <summary>Runs the check and logs every step. True when all of it passed.</summary>
		public static bool RunRoundTripCheck()
		{
			var original = LocalSave.Export();
			var failures = new List<string>();

			try
			{
				Check(failures);
			}
			finally
			{
				LocalSave.Import(original);
			}

			if (failures.Count == 0)
			{
				Debug.Log("[LocalSave] round-trip check: PASS");
				return true;
			}

			Debug.LogError("[LocalSave] round-trip check: FAIL\n" + string.Join("\n", failures));
			return false;
		}

		private static void Check(List<string> failures)
		{
			// 1. A known state, touching every store the snapshot covers.
			LocalSave.ClearProgress();
			PlayerStats.RecordRun(new RunStats(1234, 5678.3f, 12, 7, 5, false, 3, 2, 4, 95.5f, 40));
			PlayerStats.RecordRun(new RunStats(200, 100.1f, 3, 2, 1, true, 0, 1, 1, 20.7f, 5));
			CoinWallet.Add(55);
			BadgeService.Evaluate();
			BadgeService.Unlock("allstar");
			BadgeService.MarkSeen(BadgeCatalog.Find("allstar"));
			var earned = new List<string>();
			foreach (var badge in BadgeCatalog.All)
			{
				if (BadgePicks.IsPickable(badge)) earned.Add(badge.Id);
			}

			if (earned.Count == 0) failures.Add("sample state: no counted badge earned, the picks cannot be checked");
			BadgePicks.Save(earned.GetRange(0, Mathf.Min(2, earned.Count)));
			UiProfileState.RestoreName("CheckPilot42");
			var catalog = PlaneSelection.Catalog;
			if (catalog != null && catalog.Planes.Length > 1) PlaneSelection.Equip(catalog.Planes[1].Id);

			var before = LocalSave.Export();
			var json = before.ToJson();
			Expect(failures, !before.IsEmpty, "sample state reads as empty");
			Expect(failures, before.stats.runsFlown == 2 && before.stats.highScore == 1234, "sample stats were not recorded");
			Expect(failures, before.coinBalance == 55 && before.stats.coinsCollected == 45, "sample coins: balance 55, lifetime 45 expected");
			Expect(failures, before.displayName == "CheckPilot42", "sample name");

			// 2. Clearing returns the device to a new player and drops the account caches.
			DailyPlay.ApplyServerState(2, 1_800_000_000_000L, 1_800_086_400_000L);
			LocalSave.ClearProgress();
			var cleared = LocalSave.Export();
			Expect(failures, cleared.IsEmpty, "after clear the snapshot is not empty");
			Expect(failures, cleared.stats.highScore == 0 && cleared.stats.distanceMeters == 0f, "after clear the stats are not zero");
			Expect(failures, cleared.badges.Count == 0 && !cleared.hasPickedBadges, "after clear badges or picks remain");
			Expect(failures, cleared.equippedPlane.Length == 0, "after clear a plane is still chosen");
			Expect(failures, cleared.displayName != "CheckPilot42" && cleared.displayName.Length > 0, "after clear the old name remains or the name is empty");
			Expect(failures, !LeaderboardService.HasEverRanked() && LeaderboardService.StoredAllTimeBest == 0, "after clear stored bests remain");
			Expect(failures, !DailyPlay.IsServerStateKnown, "after clear the server attempt count is still known");

			// 3. Importing the saved snapshot gives the same snapshot back, and the stores read it.
			var result = LocalSave.Import(SaveSnapshot.FromJson(json));
			Expect(failures, result == ImportResult.Applied, "import result was " + result);
			var after = LocalSave.Export().ToJson();
			Expect(failures, after == json, "round trip changed the snapshot:\nbefore " + json + "\nafter  " + after);
			Expect(failures, PlayerStats.HighScore == 1234 && PlayerStats.RunsFlown == 2, "stats store does not read the imported values");
			Expect(failures, CoinWallet.Balance == 55, "wallet does not read the imported balance");
			Expect(failures, UiProfileState.DisplayName == "CheckPilot42" && !UiProfileState.IsSynced, "name not restored or wrongly marked as synced");
			Expect(failures, BadgeService.TakeNewUnlocks().Count == 0, "an import queued unlock announcements");
			Expect(failures, BadgeService.EarnedTiers(BadgeCatalog.Find("allstar")) == 1, "hidden badge not restored");

			// 4. A second import over a different state is a replace, not a merge.
			PlayerStats.RecordRun(new RunStats(9999, 1f, 1, 1, 1, false));
			CoinWallet.Add(1000);
			LocalSave.Import(SaveSnapshot.FromJson(json));
			Expect(failures, LocalSave.Export().ToJson() == json, "a second import did not replace the state");

			// 5. Bad input changes nothing and says why.
			var newer = SaveSnapshot.FromJson(json);
			newer.version = LocalSave.FORMAT_VERSION + 1;
			Expect(failures, LocalSave.Import(newer) == ImportResult.TooNew, "a newer format was not refused");
			Expect(failures, LocalSave.Import(null) == ImportResult.Invalid, "null was not refused");
			Expect(failures, LocalSave.Import(SaveSnapshot.FromJson("{}")) == ImportResult.Invalid, "an empty object was not refused");
			Expect(failures, SaveSnapshot.FromJson("not json") == null && SaveSnapshot.FromJson("") == null, "garbage was read as a snapshot");
			Expect(failures, LocalSave.Export().ToJson() == json, "refused imports changed the state");

			// 6. Odd values are cleaned: unknown badges dropped, tiers clamped, negatives and a bad name replaced.
			var odd = SaveSnapshot.FromJson(json);
			odd.stats.highScore = -5;
			odd.stats.distanceMeters = float.NaN;
			odd.coinBalance = -1;
			odd.displayName = "x";
			odd.equippedPlane = "no-such-plane";
			odd.badges.Add(new BadgeEntry { id = "no-such-badge", tiers = 2 });
			odd.badges.Add(new BadgeEntry { id = BadgeCatalog.All[0].Id, tiers = 99 });
			LocalSave.Import(odd);
			var cleaned = LocalSave.Export();
			Expect(failures, cleaned.stats.highScore == 0 && cleaned.stats.distanceMeters == 0f && cleaned.coinBalance == 0, "negative or NaN values were kept");
			Expect(failures, cleaned.displayName != "x" && cleaned.displayName.Length >= 3, "an invalid name was kept");
			Expect(failures, cleaned.equippedPlane.Length == 0, "an unknown plane was kept");
			Expect(failures, BadgeCatalog.Find("no-such-badge") == null && cleaned.badges.TrueForAll(b => b.id != "no-such-badge"), "an unknown badge was kept");
			var first = BadgeCatalog.All[0];
			Expect(failures, BadgeService.EarnedTiers(first) == first.TierCount, "badge tiers were not clamped to the badge's tier count");
		}

		private static void Expect(List<string> failures, bool ok, string message)
		{
			if (!ok) failures.Add(message);
		}
	}
}
