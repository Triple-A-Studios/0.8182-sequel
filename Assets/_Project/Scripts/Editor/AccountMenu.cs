using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Opoint8182.Account;
using Opoint8182.Coins;
using Opoint8182.Stats;
using Opoint8182.UI;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Opoint8182.AccountEditor
{
	/// <summary>
	/// Editor checks for the account service. <see cref="RunPlannerAndRulesCheck"/> needs no network. <see cref="StartLiveSyncCheck"/> runs the
	/// real sync against the <c>dev</c> cloud save in Play Mode (started from Bootstrap), as an anonymous player and under a throwaway key, so no
	/// account and no real save is involved; <see cref="LiveStatus"/> tells how it ended.
	/// </summary>
	public static class AccountMenu
	{
		private const string k_TestKey = "progress_check";
		private const string k_HasKey = "account.has";

		/// <summary>"idle", "running", "PASS" or "FAIL: ..." for the live check.</summary>
		public static string LiveStatus { get; private set; } = "idle";

		[MenuItem("Tools/Account/Run Planner And Rules Check")]
		private static void RunPlannerMenu() => RunPlannerAndRulesCheck();

		[MenuItem("Tools/Account/Start Live Sync Check (Play Mode, dev server)")]
		private static void RunLiveMenu() => StartLiveSyncCheck();

		/// <summary>The sync decisions and the username and password rules, without a network. True when all passed.</summary>
		public static bool RunPlannerAndRulesCheck()
		{
			var failures = new List<string>();

			// Rules.
			Expect(failures, AccountRules.CheckUsername("ab") == UsernameCheck.TooShort, "username 2 characters");
			Expect(failures, AccountRules.CheckUsername("abc") == UsernameCheck.Ok, "username 3 characters");
			Expect(failures, AccountRules.CheckUsername(new string('a', 20)) == UsernameCheck.Ok, "username 20 characters");
			Expect(failures, AccountRules.CheckUsername(new string('a', 21)) == UsernameCheck.TooLong, "username 21 characters");
			Expect(failures, AccountRules.CheckUsername("a.b-c_d@e") == UsernameCheck.Ok, "username symbols . - _ @");
			Expect(failures, AccountRules.CheckUsername("a b") == UsernameCheck.BadCharacter, "username with a space");
			Expect(failures, AccountRules.CheckUsername("ab!") == UsernameCheck.BadCharacter, "username with !");
			Expect(failures, AccountRules.CheckUsername(null) == UsernameCheck.TooShort, "null username");
			Expect(failures, AccountRules.CheckPassword("Abcdef1!") == PasswordCheck.Ok, "password 8 valid");
			Expect(failures, AccountRules.CheckPassword("Abcde1!") == PasswordCheck.TooShort, "password 7");
			Expect(failures, AccountRules.CheckPassword("Abcdefgh1!" + new string('x', 21)) == PasswordCheck.TooLong, "password 31");
			Expect(failures, AccountRules.CheckPassword("ABCDEF1!") == PasswordCheck.NeedsLowercase, "password no lowercase");
			Expect(failures, AccountRules.CheckPassword("abcdef1!") == PasswordCheck.NeedsUppercase, "password no uppercase");
			Expect(failures, AccountRules.CheckPassword("Abcdefg!") == PasswordCheck.NeedsDigit, "password no digit");
			Expect(failures, AccountRules.CheckPassword("Abcdefg1") == PasswordCheck.NeedsSymbol, "password no symbol");
			Expect(failures, AccountRules.CheckPassword("Abcdef 1") == PasswordCheck.NeedsSymbol, "a space is not a symbol");

			// Planner.
			var empty = Snapshot(0, 0);
			var a = Snapshot(3, 100);
			var b = Snapshot(5, 250);
			var c = Snapshot(5, 999);
			var aJson = a.ToJson();
			var bJson = b.ToJson();
			Plan(failures, "no cloud save, device has progress", null, a, null, SyncAction.Upload);
			Plan(failures, "no cloud save, empty device", null, empty, null, SyncAction.Upload);
			Plan(failures, "unreadable cloud save", null, a, "not json", SyncAction.Upload);
			Plan(failures, "cloud JSON that is not a snapshot", null, a, "{}", SyncAction.Upload);
			Plan(failures, "same on both sides, no base", null, a, aJson, SyncAction.InSync);
			Plan(failures, "same on both sides, with base", bJson, a, aJson, SyncAction.InSync);
			Plan(failures, "first contact, empty device", null, empty, bJson, SyncAction.Download);
			Plan(failures, "first contact, empty cloud", null, a, empty.ToJson(), SyncAction.Upload);
			Plan(failures, "first contact, both have progress", null, a, bJson, SyncAction.Conflict);
			Plan(failures, "nothing changed", aJson, a, aJson, SyncAction.InSync);
			Plan(failures, "only the device changed", aJson, b, aJson, SyncAction.Upload);
			Plan(failures, "only the cloud changed", aJson, a, bJson, SyncAction.Download);
			Plan(failures, "both changed", aJson, b, c.ToJson(), SyncAction.Conflict);

			// Another platform may write the same progress differently. The planner re-serializes the cloud text, so only the values count.
			var reformatted = UnityEngine.JsonUtility.ToJson(a, true).Replace("\"distanceMeters\": 0.0", "\"distanceMeters\": 0");
			Plan(failures, "same progress written differently, no base", null, a, reformatted, SyncAction.InSync);
			Plan(failures, "same progress written differently, with base", aJson, a, reformatted, SyncAction.InSync);

			// Backlog #63: JsonUtility reads some of these doubles back with another last digit (this is one). The cloud save is then the
			// same progress written differently from the stored base, which must not look like a change on the cloud side.
			var sticky = Snapshot(3, 100);
			sticky.stats.longestRunSeconds = (float)223.22622680664063;
			var stickyJson = sticky.ToJson();
			var played = Snapshot(4, 130);
			played.stats.longestRunSeconds = sticky.stats.longestRunSeconds;
			Plan(failures, "#63 first contact, same progress", null, sticky, stickyJson, SyncAction.InSync);
			Plan(failures, "#63 nothing changed", stickyJson, sticky, stickyJson, SyncAction.InSync);
			Plan(failures, "#63 a run after an upload", stickyJson, played, stickyJson, SyncAction.Upload);
			var storedBefore = stickyJson.Replace("223.22622680664063", "223.22622680664065");
			Plan(failures, "#63 a base stored with the other last digit", storedBefore, played, stickyJson, SyncAction.Upload);
			var storedOlder = stickyJson.Replace(",\"equippedPlane\":\"\"", string.Empty);
			Plan(failures, "a base stored without a field added since", storedOlder, played, stickyJson, SyncAction.Upload);

			var base2 = Snapshot(3, 100);
			Plan(failures, "neither changed from the base", base2.ToJson(), a, aJson, SyncAction.InSync);

			var newer = Snapshot(9, 9);
			newer.version = LocalSave.FORMAT_VERSION + 1;
			Plan(failures, "cloud save from a newer build", aJson, a, newer.ToJson(), SyncAction.Blocked);
			Plan(failures, "cloud save from a newer build, no base", null, empty, newer.ToJson(), SyncAction.Blocked);

			// How a refused create or sign in reads to the player (AccountService.Failure, private: reached by reflection).
			var failure = typeof(AccountService).GetMethod("Failure", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
			AccountError Map(Exception e, bool creating) => ((AccountResult)failure.Invoke(null, new object[] { e, creating })).Error;
			Exception Service(int code) => new Unity.Services.Core.RequestFailedException(code, "check");
			Expect(failures, Map(Service(Unity.Services.Authentication.AuthenticationErrorCodes.InvalidParameters), false) == AccountError.WrongCredentials, "sign in, InvalidParameters -> wrong credentials");
			Expect(failures, Map(Service(Unity.Services.Core.CommonErrorCodes.Unknown), false) == AccountError.WrongCredentials, "sign in, unmapped service refusal -> wrong credentials");
			Expect(failures, Map(Service(Unity.Services.Core.CommonErrorCodes.InvalidToken), false) == AccountError.WrongCredentials, "sign in, InvalidToken -> wrong credentials");
			Expect(failures, Map(Service(Unity.Services.Core.CommonErrorCodes.TransportError), false) == AccountError.Offline, "sign in, transport error -> offline");
			Expect(failures, Map(Service(Unity.Services.Core.CommonErrorCodes.TooManyRequests), false) == AccountError.TooManyRequests, "sign in, 429 -> too many requests");
			Expect(failures, Map(Service(Unity.Services.Core.CommonErrorCodes.Timeout), false) == AccountError.Failed, "sign in, service timeout -> failed");
			Expect(failures, Map(Service(Unity.Services.Core.CommonErrorCodes.ServiceUnavailable), false) == AccountError.Failed, "sign in, service unavailable -> failed");
			Expect(failures, Map(Service(Unity.Services.Authentication.AuthenticationErrorCodes.BannedUser), false) == AccountError.Failed, "sign in, banned -> failed");
			Expect(failures, Map(new TimeoutException("x"), false) == AccountError.Failed, "sign in, our own timeout -> failed");
			Expect(failures, Map(Service(Unity.Services.Authentication.AuthenticationErrorCodes.InvalidParameters), true) == AccountError.UsernameUnavailable, "create, InvalidParameters -> username unavailable");
			Expect(failures, Map(Service(Unity.Services.Authentication.AuthenticationErrorCodes.AccountAlreadyLinked), true) == AccountError.UsernameUnavailable, "create, AccountAlreadyLinked -> username unavailable");
			Expect(failures, Map(Service(Unity.Services.Core.CommonErrorCodes.Unknown), true) == AccountError.Failed, "create, unmapped refusal stays failed");

			// A conflict keeps both sides for the pick screen.
			var conflict = SyncPlanner.Decide(aJson, b, c.ToJson());
			Expect(failures, conflict.Local != null && conflict.Cloud != null && conflict.Cloud.coinBalance == 999, "a conflict plan holds both snapshots");

			if (failures.Count == 0)
			{
				Debug.Log("[Account] planner and rules check: PASS");
				return true;
			}

			Debug.LogError("[Account] planner and rules check: FAIL\n" + string.Join("\n", failures));
			return false;
		}

		private static SaveSnapshot Snapshot(int runs, int coins)
		{
			var snapshot = new SaveSnapshot { version = LocalSave.FORMAT_VERSION, displayName = "CheckPilot42", equippedPlane = string.Empty };
			snapshot.stats.runsFlown = runs;
			snapshot.stats.totalScore = runs * 100;
			snapshot.stats.highScore = runs * 50;
			snapshot.coinBalance = coins;
			snapshot.stats.coinsCollected = coins;
			return snapshot;
		}

		private static void Plan(List<string> failures, string name, string baseJson, SaveSnapshot local, string cloudRaw, SyncAction expected)
		{
			var plan = SyncPlanner.Decide(baseJson, local, cloudRaw);
			if (plan.Action != expected) failures.Add($"{name}: expected {expected}, got {plan.Action}");
		}

		private static void Expect(List<string> failures, bool ok, string message)
		{
			if (!ok) failures.Add(message);
		}

		// ---- Delete account check ----

		[MenuItem("Tools/Account/Run Delete Account Check (Play Mode, dev server)")]
		private static void RunDeleteMenu()
		{
			if (!EditorUtility.DisplayDialog("Delete account check", "This permanently deletes the Editor's anonymous test player on the dev server (its cloud data and its sign-in) and starts a new one. Local progress is kept. Run it?", "Delete the test player", "Cancel")) return;

			StartLiveDeleteCheck();
		}

		/// <summary>
		/// Runs <see cref="AccountService.DeleteAccountAsync"/> for real against the <c>dev</c> server (Play Mode, started from Bootstrap): it marks
		/// the anonymous Editor player as "has an account", writes a cloud item, deletes the account, and expects a clean result, no account, and a
		/// different, signed-in player. Refuses outside <c>dev</c>. Local progress is put back at the end. Poll <see cref="LiveStatus"/>.
		/// </summary>
		public static void StartLiveDeleteCheck()
		{
			if (!Application.isPlaying)
			{
				Debug.LogError("[Account] the delete check needs Play Mode (start from Bootstrap).");
				return;
			}

			if (LiveStatus == "running") return;

			if (AccountService.HasAccount)
			{
				Debug.LogError("[Account] the delete check would delete the account this Editor is signed in to. Sign out first.");
				return;
			}

			LiveStatus = "running";
			_ = RunDeleteAsync();
		}

		private static async Task RunDeleteAsync()
		{
			var failures = new List<string>();
			var original = LocalSave.Export();
			var hadHas = PlayerPrefs.GetInt(k_HasKey, 0);
			try
			{
				var service = Opoint8182.Leaderboard.LeaderboardService.TryGetInstance();
				if (service == null) throw new InvalidOperationException("no LeaderboardService in the scene (play from Bootstrap)");
				if (service.EnvironmentName != "dev") throw new InvalidOperationException("this check only runs against the dev environment, not " + service.EnvironmentName);

				await service.EnsureReadyAsync();
				var auth = Unity.Services.Authentication.AuthenticationService.Instance;
				var oldId = auth.PlayerId;

				PlayerPrefs.SetInt(k_HasKey, 1);
				PlayerPrefs.SetString("account.name", "delete_check");
				PlayerPrefs.Save();
				await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, SaveItem> { { "delete_check", new SaveItem("x", null) } });

				var result = await AccountService.DeleteAccountAsync();
				Debug.Log("[Account] delete check: result " + result);
				Expect(failures, result.Ok, "DeleteAccountAsync failed: " + result);
				Expect(failures, !AccountService.HasAccount, "the account is still marked as present");
				Expect(failures, auth.IsSignedIn, "no anonymous player was started afterwards");
				Expect(failures, auth.PlayerId != oldId, "the player id did not change");
				Expect(failures, AccountService.PendingConflict == null, "a conflict is left");
			}
			catch (Exception e)
			{
				failures.Add($"threw {e.GetType().Name}: {e.Message}");
			}

			AccountService.ForgetAccount();
			LocalSave.Import(original);
			if (hadHas != 0) PlayerPrefs.SetInt(k_HasKey, hadHas);
			PlayerPrefs.Save();

			LiveStatus = failures.Count == 0 ? "PASS" : "FAIL: " + string.Join(" | ", failures);
			if (failures.Count == 0) Debug.Log("[Account] delete check: PASS");
			else Debug.LogError("[Account] delete check: " + LiveStatus);
		}

		// ---- Live check ----

		/// <summary>
		/// Starts the live sync check (Play Mode only, from Bootstrap so the leaderboard service exists). It marks the anonymous Editor player as
		/// "has an account" for the length of the check, uses the key <c>progress_check</c>, plays the other device by writing the cloud save
		/// directly, and puts the Editor's own progress and account state back at the end. Poll <see cref="LiveStatus"/>.
		/// </summary>
		public static void StartLiveSyncCheck()
		{
			if (!Application.isPlaying)
			{
				Debug.LogError("[Account] the live sync check needs Play Mode (start from Bootstrap).");
				return;
			}

			if (LiveStatus == "running") return;

			LiveStatus = "running";
			_ = RunLiveAsync();
		}

		private static async Task RunLiveAsync()
		{
			var failures = new List<string>();
			var original = LocalSave.Export();
			var hadHas = PlayerPrefs.GetInt(k_HasKey, 0);
			var oldBase = AccountService.BaseJson;
			var oldName = PlayerPrefs.GetString("account.name", string.Empty);
			var oldPlayer = PlayerPrefs.GetString("account.player", string.Empty);
			try
			{
				await LiveSteps(failures);
			}
			catch (Exception e)
			{
				failures.Add($"threw {e.GetType().Name}: {e.Message}");
			}

			try
			{
				await DeleteTestKey();
			}
			catch (Exception e)
			{
				failures.Add($"clean-up failed: {e.Message}");
			}

			AccountService.SaveKey = AccountService.DEFAULT_SAVE_KEY;
			AccountService.ForgetAccount();
			LocalSave.Import(original);
			if (hadHas != 0) PlayerPrefs.SetInt(k_HasKey, hadHas);
			if (oldBase != null) PlayerPrefs.SetString("account.base", oldBase);
			if (oldName.Length > 0) PlayerPrefs.SetString("account.name", oldName);
			if (oldPlayer.Length > 0) PlayerPrefs.SetString("account.player", oldPlayer);
			AccountService.TakeSessionLostNotice(); // the check's own, not the developer's
			PlayerPrefs.Save();

			LiveStatus = failures.Count == 0 ? "PASS" : "FAIL: " + string.Join(" | ", failures);
			if (failures.Count == 0) Debug.Log("[Account] live sync check: PASS");
			else Debug.LogError("[Account] live sync check: " + LiveStatus);
		}

		private static async Task LiveSteps(List<string> failures)
		{
			AccountService.SaveKey = k_TestKey;
			PlayerPrefs.SetInt(k_HasKey, 1);
			PlayerPrefs.DeleteKey("account.base");
			await DeleteTestKey();
			LocalSave.ClearProgress();
			PlayerStats.RecordRun(new RunStats(1500, 4000.3f, 9, 5, 4, false, 2, 1, 3, 70.7f, 30));
			CoinWallet.Add(30);
			var start = LocalSave.Export().ToJson();

			// a. No cloud save yet: the device's progress is uploaded.
			var outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Uploaded, "first sync should upload, was " + outcome);
			Expect(failures, AccountService.BaseJson == start, "after the upload the base is the uploaded snapshot");
			Expect(failures, await CloudJson() == start, "the cloud save holds the uploaded snapshot");

			// b. Nothing changed.
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.UpToDate, "second sync should be up to date, was " + outcome);

			// c. A progress change is uploaded by itself after the delay.
			CoinWallet.Add(7);
			var changed = LocalSave.Export().ToJson();
			await Task.Delay((int)((AccountService.UploadDelaySeconds + 4f) * 1000f));
			Expect(failures, AccountService.LastSyncOutcome == SyncOutcome.Uploaded, "a coin change should upload by itself, last sync was " + AccountService.LastSyncOutcome);
			Expect(failures, await CloudJson() == changed, "the cloud save holds the changed snapshot");

			// d. The other device uploads; this device has not changed: download.
			var other = LocalSave.Export();
			other.coinBalance += 500;
			other.stats.coinsCollected += 500;
			other.displayName = "OtherPilot7";
			await WriteCloud(other.ToJson());
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Downloaded, "a change from the other device should download, was " + outcome);
			Expect(failures, CoinWallet.Balance == other.coinBalance && UiProfileState.DisplayName == "OtherPilot7", "the download did not reach the stores");
			Expect(failures, AccountService.BaseJson == other.ToJson(), "after the download the base is the cloud snapshot");

			// e. Both changed: a conflict, nothing is overwritten, further syncs wait.
			CoinWallet.Add(1);
			var deviceSide = LocalSave.Export();
			var cloudSide = LocalSave.Export();
			cloudSide.coinBalance += 9000;
			cloudSide.stats.coinsCollected += 9000;
			await WriteCloud(cloudSide.ToJson());
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Conflict && AccountService.PendingConflict != null, "both sides changed should be a conflict, was " + outcome);
			Expect(failures, await CloudJson() == cloudSide.ToJson(), "a conflict must not overwrite the cloud save");
			Expect(failures, CoinWallet.Balance == deviceSide.coinBalance, "a conflict must not change the device");
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Conflict, "a sync with a conflict pending stays a conflict, was " + outcome);

			// f. Pick the cloud.
			outcome = await AccountService.ResolveConflictAsync(true);
			Expect(failures, outcome == SyncOutcome.Downloaded && AccountService.PendingConflict == null, "keeping the cloud should download, was " + outcome);
			Expect(failures, CoinWallet.Balance == cloudSide.coinBalance, "the cloud pick did not reach the wallet");

			// g. Conflict again, pick this device.
			CoinWallet.Add(2);
			var keep = LocalSave.Export();
			var cloudAgain = LocalSave.Export();
			cloudAgain.coinBalance += 4000;
			cloudAgain.stats.coinsCollected += 4000;
			await WriteCloud(cloudAgain.ToJson());
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Conflict, "second conflict expected, was " + outcome);
			outcome = await AccountService.ResolveConflictAsync(false);
			Expect(failures, outcome == SyncOutcome.Uploaded && AccountService.PendingConflict == null, "keeping the device should upload, was " + outcome);
			Expect(failures, await CloudJson() == keep.ToJson() && CoinWallet.Balance == keep.coinBalance, "the device pick did not overwrite the cloud save");

			// h. First contact (no base) with both sides holding progress is a conflict; with an empty device it downloads.
			PlayerPrefs.DeleteKey("account.base");
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.UpToDate, "same progress on both sides with no base should be in sync, was " + outcome);
			PlayerPrefs.DeleteKey("account.base");
			var theirs = LocalSave.Export();
			theirs.coinBalance += 123;
			theirs.stats.coinsCollected += 123;
			await WriteCloud(theirs.ToJson());
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Conflict, "first contact with two different saves should be a conflict, was " + outcome);

			// That pick, keeping this device: the progress is the device's, the name stays the account's, and it was held until now (#72).
			theirs.displayName = "AccountPilot3";
			await WriteCloud(theirs.ToJson());
			var mine = LocalSave.Export();
			Expect(failures, AccountService.IsNameOnHold, "the name should be held while the first pick is open");
			outcome = await AccountService.ResolveConflictAsync(false);
			var merged = SaveSnapshot.FromJson(await CloudJson());
			Expect(failures, outcome == SyncOutcome.Uploaded && merged.coinBalance == mine.coinBalance, "keeping the device at first contact should upload its progress, was " + outcome);
			Expect(failures, merged.displayName == "AccountPilot3" && UiProfileState.DisplayName == "AccountPilot3", "keeping the device at first contact should keep the account's name");
			Expect(failures, !AccountService.IsNameOnHold, "the name should be free after the pick");
			await WriteCloud(theirs.ToJson());

			AccountService.ForgetAccount();
			PlayerPrefs.SetInt(k_HasKey, 1);
			LocalSave.ClearProgress();
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Downloaded && CoinWallet.Balance == theirs.coinBalance, "first contact with an empty device should download, was " + outcome);

			// i. A cloud save from a newer build is left alone.
			var newer = LocalSave.Export();
			newer.version = LocalSave.FORMAT_VERSION + 1;
			CoinWallet.Add(1);
			await WriteCloud(newer.ToJson());
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Blocked, "a newer cloud save should block, was " + outcome);
			Expect(failures, SaveSnapshot.FromJson(await CloudJson()).version == newer.version, "a blocked sync overwrote the newer cloud save");

			// j. The signed-in player is not the account's (a lost session): signed out here, progress kept, nothing written to the cloud.
			AccountService.ForgetAccount();
			PlayerPrefs.SetInt(k_HasKey, 1);
			PlayerPrefs.SetString("account.player", "someone-else");
			CoinWallet.Add(1);
			var kept = LocalSave.Export().ToJson();
			var cloudBefore = await CloudJson();
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.SessionLost, "another player's session should report it, was " + outcome);
			Expect(failures, !AccountService.HasAccount, "a lost session left the account signed in");
			Expect(failures, LocalSave.Export().ToJson() == kept, "a lost session changed the progress on the device");
			Expect(failures, await CloudJson() == cloudBefore, "a lost session wrote to the cloud");
			// A menu that is showing takes the notice at once and puts it in the popup; otherwise it is still there to take.
			var said = AccountService.TakeSessionLostNotice() || MenuSaysSignedOut();
			Expect(failures, said && !AccountService.TakeSessionLostNotice(), "the player should be told, once");
			if (outcome == SyncOutcome.SessionLost)
			{
				PlayerPrefs.SetInt(k_HasKey, 1);
				PlayerPrefs.SetString("account.player", "someone-else");
				var signOut = await AccountService.SignOutAsync();
				Expect(failures, signOut.Error == AccountError.SessionLost, "sign out with a lost session should be refused, was " + signOut);
				Expect(failures, LocalSave.Export().ToJson() == kept, "sign out with a lost session cleared the progress");
			}

			// k. A missing account does nothing.
			AccountService.ForgetAccount();
			outcome = await AccountService.SyncAsync();
			Expect(failures, outcome == SyncOutcome.Skipped, "without an account a sync is skipped, was " + outcome);
		}

		private static bool MenuSaysSignedOut()
		{
			var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
			if (menu == null) return false;

			var field = typeof(MainMenuController).GetField("m_loadedRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
			var title = (field?.GetValue(menu) as UnityEngine.UIElements.VisualElement)?.Q<UnityEngine.UIElements.Label>("carryover-title");
			return title != null && title.text == "SIGNED OUT";
		}

		private static async Task<string> CloudJson()
		{
			var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { k_TestKey });
			return items.TryGetValue(k_TestKey, out var item) ? item.Value.GetAsString() : null;
		}

		private static async Task WriteCloud(string json)
		{
			// Read for the current lock first, as another device would have, so the write is accepted.
			var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { k_TestKey });
			var lockValue = items.TryGetValue(k_TestKey, out var item) ? item.WriteLock : null;
			await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, SaveItem> { { k_TestKey, new SaveItem(json, lockValue) } });
		}

		private static async Task DeleteTestKey()
		{
			try
			{
				await CloudSaveService.Instance.Data.Player.DeleteAsync(k_TestKey, new Unity.Services.CloudSave.Models.Data.Player.DeleteOptions());
			}
			catch (CloudSaveException e) when (e.Reason == CloudSaveExceptionReason.NotFound)
			{
				// Nothing saved under the key: already clean.
			}
		}
	}
}
