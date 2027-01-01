using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Opoint8182.Badges;
using Opoint8182.Coins;
using Opoint8182.Leaderboard;
using Opoint8182.Stats;
using Opoint8182.UI;
using PrimeTween;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.Core;
using UnityEngine;

namespace Opoint8182.Account
{
	/// <summary>Why an account call did not do what was asked. <see cref="None"/> means it did.</summary>
	public enum AccountError
	{
		None,

		/// <summary>Another account call or sync is still running.</summary>
		Busy,

		Offline,

		/// <summary>No <see cref="LeaderboardService"/> in the scene, or Unity Services could not start.</summary>
		ServiceUnavailable,

		InvalidUsername,
		InvalidPassword,

		/// <summary>The service refused the new username (taken, most likely); <see cref="AccountResult.Detail"/> has its message.</summary>
		UsernameUnavailable,

		/// <summary>The username or password was not accepted when signing in. The player is back to the anonymous player they were.</summary>
		WrongCredentials,

		TooManyRequests,

		/// <summary>Create or sign in while an account is already signed in on this device.</summary>
		AlreadySignedIn,

		/// <summary>Sign out without an account.</summary>
		NotSignedIn,

		/// <summary>Two saves are waiting for the player's pick, see <see cref="AccountService.PendingConflict"/>.</summary>
		ConflictPending,

		/// <summary>The cloud save was written by a newer build; nothing was changed.</summary>
		CloudSaveTooNew,

		/// <summary>This device's sign-in no longer belongs to the account: it was signed out locally, keeping the progress.</summary>
		SessionLost,

		Failed,
	}

	/// <summary>How a sync ended.</summary>
	public enum SyncOutcome
	{
		/// <summary>No account, so nothing to sync.</summary>
		Skipped,

		/// <summary>Another call is running; it will pick up the change.</summary>
		Busy,

		/// <summary>Both sides held the same progress, or neither changed.</summary>
		UpToDate,

		Uploaded,
		Downloaded,

		/// <summary>Two saves differ and the player has to pick one (<see cref="AccountService.PendingConflict"/>).</summary>
		Conflict,

		Offline,

		/// <summary>The cloud save is from a newer build.</summary>
		Blocked,

		/// <summary>This device's sign-in no longer belongs to the account, see <see cref="AccountError.SessionLost"/>.</summary>
		SessionLost,

		Failed,
	}

	/// <summary>The result of an account call: <see cref="Error"/>, the sync it ended with (if it got that far) and the service's own message for the log.</summary>
	public readonly struct AccountResult
	{
		public readonly AccountError Error;
		public readonly SyncOutcome Sync;
		public readonly string Detail;

		public AccountResult(AccountError error, SyncOutcome sync = SyncOutcome.Skipped, string detail = null)
		{
			Error = error;
			Sync = sync;
			Detail = detail ?? string.Empty;
		}

		public bool Ok => Error == AccountError.None;

		public override string ToString() => Ok ? $"ok, sync {Sync}" : $"{Error}{(Detail.Length > 0 ? ": " + Detail : string.Empty)}";
	}

	/// <summary>The two saves the player has to choose between (this device's and the cloud's), read at the moment the conflict was found.</summary>
	public sealed class SyncConflict
	{
		public SaveSnapshot Local { get; }
		public SaveSnapshot Cloud { get; }

		public SyncConflict(SaveSnapshot local, SaveSnapshot cloud)
		{
			Local = local;
			Cloud = cloud;
		}
	}

	/// <summary>
	/// The optional account and its cloud save (Cloud save and optional sign-in, Pass 3). An account is a username and password added to the
	/// anonymous Unity Authentication player (<see cref="CreateAsync"/>, same player id, nothing lost), or one signed in to on another device
	/// (<see cref="SignInAsync"/>). Only a player with an account has a cloud save: the progress of <see cref="LocalSave"/> as one Cloud Save
	/// item, written with its write lock so two devices cannot overwrite each other blind.
	/// <para>The state lives in local prefs: whether there is an account, its username (shown back to the player), its player id and the
	/// <b>base</b>, the exact snapshot both sides agreed on at the last sync. <see cref="SyncPlanner"/> compares local, cloud and base to decide:
	/// upload, download, or a conflict the player resolves with <see cref="ResolveConflictAsync"/> (nothing is uploaded or replaced while one
	/// is pending, and it is found again, not saved, after a restart).</para>
	/// <para>Progress changes (a run ends, a name, pick or plane changes) schedule an upload a few seconds later, and losing focus sends a
	/// pending one at once. A failed or offline upload is simply retried by the next change or sync, because the local progress still differs
	/// from the base. <see cref="SignOutAsync"/> uploads first and refuses when it cannot, then clears the local progress and starts a new
	/// anonymous player. Nothing here shows UI.</para>
	/// </summary>
	public static class AccountService
	{
		/// <summary>The Cloud Save key the progress is stored under.</summary>
		public const string DEFAULT_SAVE_KEY = "progress";

		private const string k_LogPrefix = "[Account] ";
		private const string k_HasKey = "account.has";
		private const string k_NameKey = "account.name";
		private const string k_BaseKey = "account.base";
		private const string k_PlayerKey = "account.player";
		private const string k_LostKey = "account.lost";

		private const float k_UploadDelaySeconds = 4f;
		private const float k_RequestTimeoutSeconds = 15f;
		private const float k_MinSyncIntervalSeconds = 120f;

		private static bool m_s_busy;
		private static bool m_s_applying;
		private static bool m_s_again;
		private static bool m_s_uploadScheduled;
		private static Tween m_s_uploadTimer;
		private static SyncConflict m_s_conflict;
		private static string m_s_lock;
		private static float m_s_lastSyncTime = float.NegativeInfinity;

		/// <summary>Raised when the account, the busy state, a pending conflict or the last sync outcome changed.</summary>
		public static event Action Changed;

		/// <summary>
		/// Raised after the cloud save replaced the progress on this device (a download, or the player's pick of the cloud save). Screens that
		/// were built before it show stale numbers: this is their cue to read the stores again.
		/// </summary>
		public static event Action SaveApplied;

		/// <summary>True when this device is signed in to an account (cloud save is on).</summary>
		public static bool HasAccount => PlayerPrefs.GetInt(k_HasKey, 0) != 0;

		/// <summary>The account's username, "" when there is none. Private: it is shown to the player, never to others.</summary>
		public static string Username => HasAccount ? PlayerPrefs.GetString(k_NameKey, string.Empty) : string.Empty;

		/// <summary>True while an account call or a sync is running.</summary>
		public static bool IsBusy => m_s_busy;

		/// <summary>Two saves waiting for the player to pick one (null when there is no conflict). Resolve it with <see cref="ResolveConflictAsync"/>.</summary>
		public static SyncConflict PendingConflict => m_s_conflict;

		/// <summary>
		/// True while the device's display name must not be pushed to the service: signed in, but this device has not yet agreed a save with
		/// the account (no base), or two saves wait for a pick. A push then would rename the account's leaderboard rows (backlog #72).
		/// </summary>
		public static bool IsNameOnHold => HasAccount && (m_s_conflict != null || BaseJson == null);

		/// <summary>The name the account keeps if the pending pick is THIS DEVICE (the first pick after signing in); null when the device's name stays.</summary>
		public static string NameKeptOnUpload => m_s_conflict == null ? null : AccountNameToKeep(m_s_conflict.Cloud);

		/// <summary>How the last sync ended.</summary>
		public static SyncOutcome LastSyncOutcome { get; private set; } = SyncOutcome.Skipped;

		/// <summary>When progress changes are uploaded after the last change, in seconds.</summary>
		public static float UploadDelaySeconds => k_UploadDelaySeconds;

		/// <summary>The Cloud Save key in use. Only the live check changes it, so it never touches a real save.</summary>
		public static string SaveKey { get; set; } = DEFAULT_SAVE_KEY;

		/// <summary>The snapshot both sides agreed on at the last sync (canonical JSON), null before the first sync with this account.</summary>
		public static string BaseJson
		{
			get
			{
				var stored = PlayerPrefs.GetString(k_BaseKey, string.Empty);
				return stored.Length == 0 ? null : stored;
			}
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
		private static void Initialize()
		{
			// Editor Play with domain reload off keeps statics: reset them and hook the stores without stacking handlers. This runs after
			// every store cleared its own handlers at SubsystemRegistration.
			m_s_busy = false;
			m_s_applying = false;
			m_s_again = false;
			m_s_uploadScheduled = false;
			m_s_conflict = null;
			m_s_lock = null;
			m_s_lastSyncTime = float.NegativeInfinity;
			m_s_uploadTimer = default;
			LastSyncOutcome = SyncOutcome.Skipped;
			SaveKey = DEFAULT_SAVE_KEY;
			Changed = null;
			SaveApplied = null;

			PlayerStats.Changed += OnProgressChanged;
			CoinWallet.Changed += OnProgressChanged;
			BadgePicks.Changed += OnProgressChanged;
			BadgeService.Unlocked += OnBadgeUnlocked;
			UiProfileState.NameChanged += OnProgressChanged;
			PlaneSelection.Changed += OnProgressChanged;

			Application.focusChanged -= OnFocusChanged;
			Application.focusChanged += OnFocusChanged;
		}

		// ---- Account calls ----

		/// <summary>
		/// Adds a username and password to the signed-in anonymous player (same player id) and uploads the progress. The rules are checked
		/// here first; the service may still refuse a taken username. The sync outcome is in the result.
		/// </summary>
		public static async Task<AccountResult> CreateAsync(string username, string password)
		{
			if (m_s_busy) return new AccountResult(AccountError.Busy);
			if (HasAccount) return new AccountResult(AccountError.AlreadySignedIn);
			if (AccountRules.CheckUsername(username) != UsernameCheck.Ok) return new AccountResult(AccountError.InvalidUsername);
			if (AccountRules.CheckPassword(password) != PasswordCheck.Ok) return new AccountResult(AccountError.InvalidPassword);
			if (IsOffline()) return new AccountResult(AccountError.Offline);

			SetBusy(true);
			try
			{
				var ready = await EnsureSignedInAsync();
				if (!ready) return new AccountResult(AccountError.ServiceUnavailable);

				var before = AuthenticationService.Instance.PlayerId;
				var timed = await WithTimeout(() => AuthenticationService.Instance.AddUsernamePasswordAsync(username, password));
				if (!timed) return new AccountResult(AccountError.Failed, detail: "timed out");
				if (before != AuthenticationService.Instance.PlayerId) Debug.LogWarning(k_LogPrefix + "the player id changed when the account was created");

				RememberAccount(username);
				Debug.Log(k_LogPrefix + "account created");
			}
			catch (Exception e)
			{
				return Failure(e, true);
			}
			finally
			{
				SetBusy(false);
			}

			var sync = await SyncAsync();
			return new AccountResult(AccountError.None, sync);
		}

		/// <summary>
		/// Signs in to an existing account on this device (which must not be signed in already). A refused password puts the anonymous
		/// player back, the same one as before. On success the device now is a different player, so everything remembered for the old one is
		/// dropped (<see cref="LocalSave.ClearAccountCaches"/>), then the sync runs: the account's save replaces an empty device, or the
		/// result is <see cref="SyncOutcome.Conflict"/> and the player picks one.
		/// </summary>
		public static async Task<AccountResult> SignInAsync(string username, string password)
		{
			if (m_s_busy) return new AccountResult(AccountError.Busy);
			if (HasAccount) return new AccountResult(AccountError.AlreadySignedIn);
			if (string.IsNullOrEmpty(username)) return new AccountResult(AccountError.InvalidUsername);
			if (string.IsNullOrEmpty(password)) return new AccountResult(AccountError.InvalidPassword);
			if (IsOffline()) return new AccountResult(AccountError.Offline);

			SetBusy(true);
			AccountResult failure = default;
			var failed = false;
			try
			{
				var ready = await EnsureSignedInAsync();
				if (!ready) return new AccountResult(AccountError.ServiceUnavailable);

				var auth = AuthenticationService.Instance;
				var before = auth.PlayerId;

				// Signing out without clearing the session token keeps the anonymous player recoverable.
				auth.SignOut();
				try
				{
					var timed = await WithTimeout(() => auth.SignInWithUsernamePasswordAsync(username, password));
					if (!timed) throw new TimeoutException("sign in timed out");
				}
				catch (Exception e)
				{
					failure = Failure(e, false);
					failed = true;
					await RestoreAnonymousAsync();
					Debug.Log(k_LogPrefix + $"sign in refused ({e.GetType().Name}); same player as before: {before == auth.PlayerId}");
				}

				if (!failed)
				{
					RememberAccount(username);
					ClearBase();
					m_s_conflict = null;
					m_s_lock = null;
					LocalSave.ClearAccountCaches();
					Debug.Log(k_LogPrefix + "signed in");
				}
			}
			catch (Exception e)
			{
				return Failure(e, false);
			}
			finally
			{
				SetBusy(false);
			}

			if (failed) return failure;

			var sync = await SyncAsync();
			return new AccountResult(AccountError.None, sync);
		}

		/// <summary>
		/// Uploads the progress, then clears it from this device and starts a new anonymous player (3 new daily attempts). Refused, with
		/// nothing changed, when the upload cannot be made (offline, a pending conflict, a newer cloud save): signing out must never lose
		/// progress. The account stays usable from any device with its username and password.
		/// </summary>
		public static async Task<AccountResult> SignOutAsync()
		{
			if (m_s_busy) return new AccountResult(AccountError.Busy);
			if (!HasAccount) return new AccountResult(AccountError.NotSignedIn);
			if (m_s_conflict != null) return new AccountResult(AccountError.ConflictPending);
			if (IsOffline()) return new AccountResult(AccountError.Offline);

			var sync = await SyncAsync();
			switch (sync)
			{
				case SyncOutcome.UpToDate:
				case SyncOutcome.Uploaded:
				case SyncOutcome.Downloaded:
					break;
				case SyncOutcome.Conflict: return new AccountResult(AccountError.ConflictPending, sync);
				case SyncOutcome.Offline: return new AccountResult(AccountError.Offline, sync);
				case SyncOutcome.Blocked: return new AccountResult(AccountError.CloudSaveTooNew, sync);
				case SyncOutcome.SessionLost: return new AccountResult(AccountError.SessionLost, sync);
				case SyncOutcome.Busy: return new AccountResult(AccountError.Busy, sync);
				default: return new AccountResult(AccountError.Failed, sync, "the progress could not be uploaded, so nothing was signed out");
			}

			if (m_s_busy) return new AccountResult(AccountError.Busy, sync);

			SetBusy(true);
			try
			{
				StopUploadTimer();
				m_s_applying = true;

				// The emptied device must not ask "played before?" right after the player chose to sign out.
				AccountPrompt.MarkAsked();
				LocalSave.ClearProgress();
				ForgetAccount();

				var auth = AuthenticationService.Instance;
				auth.SignOut(true);
				await auth.SignInAnonymouslyAsync();
				Debug.Log(k_LogPrefix + "signed out, now a new anonymous player");
				return new AccountResult(AccountError.None, sync);
			}
			catch (Exception e)
			{
				// The account is already forgotten here: the next launch signs in as a new anonymous player.
				return new AccountResult(AccountError.Failed, sync, "signed out, but the new anonymous player could not start: " + e.Message);
			}
			finally
			{
				m_s_applying = false;
				SetBusy(false);
			}
		}

		/// <summary>The name the player's leaderboard rows carry once the account is deleted (the rows themselves stay, see <see cref="DeleteAccountAsync"/>).</summary>
		public const string DELETED_PLAYER_NAME = "DeletedPilot";

		/// <summary>
		/// Deletes the account for good (Cloud save and optional sign-in, Pass 5): the cloud save, the server's attempt record and the sign-in
		/// itself, then starts a new anonymous player. The progress on this device stays (it simply is an anonymous player's again).
		/// <para><b>Leaderboard rows are not removed.</b> Cloud Code has no way to delete a board entry (only Unity's Admin API can), so the
		/// player is renamed to <see cref="DELETED_PLAYER_NAME"/> first: the boards show their current name, so the old rows become nameless
		/// scores of a player that no longer exists. A refusal to rename stops everything before anything is deleted.</para>
		/// <para>Order: rename, delete the Default cloud data, run the <c>DeleteAccountData</c> script (the private attempt record; best
		/// effort, it holds nothing personal), delete the Authentication player. Everything before the last step can be repeated, so a failure
		/// leaves the account intact and the player may try again (the display name is then pushed to the service again).</para>
		/// </summary>
		public static async Task<AccountResult> DeleteAccountAsync()
		{
			if (m_s_busy) return new AccountResult(AccountError.Busy);
			if (!HasAccount) return new AccountResult(AccountError.NotSignedIn);
			if (IsOffline()) return new AccountResult(AccountError.Offline);

			SetBusy(true);
			StopUploadTimer();
			m_s_applying = true; // nothing uploads while the account is being taken apart
			var renamed = false;
			var deleted = false;
			try
			{
				if (!await EnsureSignedInAsync()) return new AccountResult(AccountError.ServiceUnavailable);

				if (!StillTheAccountPlayer())
				{
					DropLostAccount(); // whoever is signed in now is not the account: deleting them would delete nothing the player meant
					return new AccountResult(AccountError.SessionLost);
				}

				var leaderboard = LeaderboardService.TryGetInstance();
				if (leaderboard == null) return new AccountResult(AccountError.ServiceUnavailable);

				var rename = await leaderboard.SetPlayerNameAsync(DELETED_PLAYER_NAME);
				if (rename != NameSyncResult.Synced)
				{
					Debug.LogWarning(k_LogPrefix + $"delete: the player could not be renamed ({rename}), so nothing was deleted");
					return new AccountResult(AccountError.Failed, detail: "rename " + rename);
				}

				renamed = true;

				var timed = await WithTimeout(() => CloudSaveService.Instance.Data.Player.DeleteAllAsync(new Unity.Services.CloudSave.Models.Data.Player.DeleteAllOptions()));
				if (!timed) return new AccountResult(AccountError.Failed, detail: "deleting the cloud save timed out");

				if (!await Opoint8182.Server.DailyServer.DeleteAccountDataAsync())
					Debug.LogWarning(k_LogPrefix + "delete: the DeleteAccountData script did not run (not deployed to this environment?); only the attempt record is left behind");

				timed = await WithTimeout(() => AuthenticationService.Instance.DeleteAccountAsync());
				if (!timed) return new AccountResult(AccountError.Failed, detail: "deleting the account timed out");

				deleted = true;
				Debug.Log(k_LogPrefix + "account deleted");
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"delete failed: {e.GetType().Name}: {e.Message}");
				if (e is RequestFailedException request)
				{
					if (request.ErrorCode == CommonErrorCodes.TooManyRequests) return new AccountResult(AccountError.TooManyRequests, detail: e.Message);
					if (request.ErrorCode == CommonErrorCodes.TransportError) return new AccountResult(AccountError.Offline, detail: e.Message);
				}

				return new AccountResult(AccountError.Failed, detail: e.Message);
			}
			finally
			{
				m_s_applying = false;
				if (renamed && !deleted) UiProfileState.ForgetSyncState(); // the next menu visit puts the real display name back
				SetBusy(false);
			}

			// The account is gone: the device keeps its progress as an anonymous player's, and everything remembered for the old player goes.
			ForgetAccount();
			LocalSave.ClearAccountCaches();
			LastSyncOutcome = SyncOutcome.Skipped;
			AccountPrompt.MarkAsked();
			Changed?.Invoke();

			try
			{
				await AuthenticationService.Instance.SignInAnonymouslyAsync();
			}
			catch (Exception e)
			{
				// The next launch signs in as a new anonymous player.
				Debug.LogWarning(k_LogPrefix + $"deleted, but the new anonymous player could not start: {e.GetType().Name}: {e.Message}");
			}

			return new AccountResult(AccountError.None);
		}

		// ---- Sync ----

		/// <summary>
		/// Brings this device and the cloud save together (see <see cref="SyncPlanner"/>). Does nothing without an account, while a conflict is
		/// pending, or while offline. A sync asked for while another call runs is run again afterwards.
		/// </summary>
		public static async Task<SyncOutcome> SyncAsync()
		{
			if (!HasAccount) return Finish(SyncOutcome.Skipped);
			if (m_s_conflict != null) return SyncOutcome.Conflict;
			if (m_s_busy)
			{
				m_s_again = true;
				return SyncOutcome.Busy;
			}

			if (IsOffline()) return Finish(SyncOutcome.Offline);

			StopUploadTimer();
			SetBusy(true);
			SyncOutcome outcome;
			var bestChanged = false;
			try
			{
				outcome = await RunSyncAsync();
				if (outcome != SyncOutcome.Failed && outcome != SyncOutcome.SessionLost) bestChanged = await RefreshBoardBestAsync();
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"sync failed: {e.GetType().Name}: {e.Message}");
				outcome = SyncOutcome.Failed;
			}
			finally
			{
				SetBusy(false);
			}

			Finish(outcome);
			PushNameIfAgreed(outcome);
			if (bestChanged) SaveApplied?.Invoke(); // a screen already showing the old best reads it again
			if (m_s_again && m_s_conflict == null)
			{
				m_s_again = false;
				ScheduleUpload();
			}

			return outcome;
		}

		/// <summary>
		/// <see cref="SyncAsync"/> at most once every two minutes: the menu calls it at every visit, so it picks up what another device
		/// uploaded without costing a request each time.
		/// </summary>
		public static async Task<SyncOutcome> SyncIfStaleAsync()
		{
			if (!HasAccount) return SyncOutcome.Skipped;
			if (Time.realtimeSinceStartup - m_s_lastSyncTime < k_MinSyncIntervalSeconds) return LastSyncOutcome;

			var outcome = await SyncAsync();
			if (outcome != SyncOutcome.Offline && outcome != SyncOutcome.Failed && outcome != SyncOutcome.Busy) m_s_lastSyncTime = Time.realtimeSinceStartup;
			return outcome;
		}

		/// <summary>
		/// Settles <see cref="PendingConflict"/> with the player's pick: <paramref name="keepCloud"/> true replaces this device with the cloud
		/// save, false overwrites the cloud save with this device. The other is discarded. The cloud save is read again first, so the pick is
		/// applied to what it holds now.
		/// </summary>
		public static async Task<SyncOutcome> ResolveConflictAsync(bool keepCloud)
		{
			if (m_s_conflict == null) return SyncOutcome.UpToDate;
			if (m_s_busy) return SyncOutcome.Busy;
			if (IsOffline()) return Finish(SyncOutcome.Offline);

			SetBusy(true);
			SyncOutcome outcome;
			var bestChanged = false;
			try
			{
				if (!await EnsureSignedInAsync()) return Finish(SyncOutcome.Failed);

				if (!StillTheAccountPlayer())
				{
					DropLostAccount();
					return Finish(SyncOutcome.SessionLost);
				}

				var load = await LoadCloudAsync();
				if (!load.Ok) return Finish(SyncOutcome.Failed);

				var cloud = SaveSnapshot.FromJson(load.Raw);
				if (cloud != null && cloud.version < 1) cloud = null;
				if (cloud != null && cloud.version > LocalSave.FORMAT_VERSION) return Finish(SyncOutcome.Blocked);

				if (keepCloud && cloud != null)
				{
					ApplyCloud(cloud);
					outcome = SyncOutcome.Downloaded;
				}
				else
				{
					m_s_lock = load.Lock;
					outcome = await UploadDeviceAsync(cloud) ? SyncOutcome.Uploaded : SyncOutcome.Failed;
				}

				if (outcome != SyncOutcome.Failed)
				{
					m_s_conflict = null;
					bestChanged = await RefreshBoardBestAsync(); // taking the cloud save cleared the stored best
				}
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"resolving the conflict failed: {e.GetType().Name}: {e.Message}");
				outcome = SyncOutcome.Failed;
			}
			finally
			{
				SetBusy(false);
			}

			Finish(outcome);
			PushNameIfAgreed(outcome);
			if (bestChanged) SaveApplied?.Invoke();
			return outcome;
		}

		/// <summary>Asks for an upload a few seconds from now (each call restarts the wait). The stores call this through their change events.</summary>
		public static void NotifyProgressChanged()
		{
			if (m_s_applying || !HasAccount || m_s_conflict != null) return;

			if (m_s_busy)
			{
				m_s_again = true;
				return;
			}

			ScheduleUpload();
		}

		/// <summary>True once after this device was signed out because its sign-in stopped belonging to the account: the menu tells the player.</summary>
		public static bool TakeSessionLostNotice()
		{
			if (PlayerPrefs.GetInt(k_LostKey, 0) == 0) return false;

			PlayerPrefs.DeleteKey(k_LostKey);
			PlayerPrefs.Save();
			return true;
		}

		/// <summary>Forgets the account locally (no network): the sign-in flag, username, player id and base. For tests and the sign-out path.</summary>
		public static void ForgetAccount()
		{
			PlayerPrefs.DeleteKey(k_HasKey);
			PlayerPrefs.DeleteKey(k_NameKey);
			PlayerPrefs.DeleteKey(k_BaseKey);
			PlayerPrefs.DeleteKey(k_PlayerKey);
			PlayerPrefs.Save();
			m_s_conflict = null;
			m_s_lock = null;
			m_s_again = false;
			StopUploadTimer();
			Changed?.Invoke();
		}

		// ---- Internals ----

		private static async Task<SyncOutcome> RunSyncAsync()
		{
			if (!await EnsureSignedInAsync()) return SyncOutcome.Failed;

			if (!StillTheAccountPlayer())
			{
				DropLostAccount();
				return SyncOutcome.SessionLost;
			}

			// A second round only when the write lock was refused: another device wrote between our read and our write.
			for (var round = 0; round < 2; round++)
			{
				var load = await LoadCloudAsync();
				if (!load.Ok) return SyncOutcome.Failed;

				m_s_lock = load.Lock;
				var plan = SyncPlanner.Decide(BaseJson, LocalSave.Export(), load.Raw);
				switch (plan.Action)
				{
					case SyncAction.InSync:
						WriteBase(plan.CloudJson);
						return SyncOutcome.UpToDate;

					case SyncAction.Blocked:
						Debug.LogWarning(k_LogPrefix + $"the cloud save is from a newer build (format {plan.Cloud.version}); it was left alone");
						return SyncOutcome.Blocked;

					case SyncAction.Conflict:
						m_s_conflict = new SyncConflict(plan.Local, plan.Cloud);
						Debug.Log(k_LogPrefix + "this device and the cloud save differ: the player has to pick one");
						return SyncOutcome.Conflict;

					case SyncAction.Download:
						ApplyCloud(plan.Cloud);
						return SyncOutcome.Downloaded;

					case SyncAction.Upload:
						if (await UploadDeviceAsync(plan.Cloud)) return SyncOutcome.Uploaded;
						if (!m_s_lockRefused) return SyncOutcome.Failed;
						m_s_lockRefused = false;
						break;
				}
			}

			return SyncOutcome.Failed;
		}

		// Set by UploadAsync when the service refused the write lock, so RunSyncAsync reads the cloud save again instead of giving up.
		private static bool m_s_lockRefused;

		private readonly struct CloudLoad
		{
			public readonly bool Ok;
			public readonly string Raw;
			public readonly string Lock;

			public CloudLoad(bool ok, string raw, string lockValue)
			{
				Ok = ok;
				Raw = raw;
				Lock = lockValue;
			}
		}

		private static async Task<CloudLoad> LoadCloudAsync()
		{
			try
			{
				Dictionary<string, Item> items = null;
				var timed = await WithTimeout(async () => items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { SaveKey }));
				if (!timed)
				{
					Debug.LogWarning(k_LogPrefix + "loading the cloud save timed out");
					return new CloudLoad(false, null, null);
				}

				if (items == null || !items.TryGetValue(SaveKey, out var item)) return new CloudLoad(true, null, null);
				return new CloudLoad(true, item.Value.GetAsString(), item.WriteLock);
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"loading the cloud save failed: {e.GetType().Name}: {e.Message}");
				return new CloudLoad(false, null, null);
			}
		}

		// Writes the snapshot with the lock from the last read. A refused lock (another device wrote since) sets m_s_lockRefused.
		private static async Task<bool> UploadAsync(string json)
		{
			m_s_lockRefused = false;
			try
			{
				Dictionary<string, string> locks = null;
				var item = new SaveItem(json, m_s_lock);
				var timed = await WithTimeout(async () => locks = await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, SaveItem> { { SaveKey, item } }));
				if (!timed)
				{
					Debug.LogWarning(k_LogPrefix + "uploading the cloud save timed out");
					return false;
				}

				m_s_lock = locks != null && locks.TryGetValue(SaveKey, out var newLock) ? newLock : null;
				WriteBase(json);
				return true;
			}
			catch (CloudSaveConflictException)
			{
				m_s_lockRefused = true;
				Debug.Log(k_LogPrefix + "the cloud save changed since it was read; reading it again");
				return false;
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"uploading the cloud save failed: {e.GetType().Name}: {e.Message}");
				return false;
			}
		}

		// Sends this device's progress over the cloud save that was read (null when there is none). The first time a device's progress goes
		// into an account that already has a save, the account keeps its name, and the device takes it: the boards know the player by it.
		private static async Task<bool> UploadDeviceAsync(SaveSnapshot cloud)
		{
			var save = LocalSave.Export();
			var name = AccountNameToKeep(cloud);
			if (name != null) save.displayName = name;
			if (!await UploadAsync(save.ToJson())) return false;

			if (name != null && name != UiProfileState.DisplayName)
			{
				m_s_applying = true;
				try
				{
					UiProfileState.RestoreName(name);
				}
				finally
				{
					m_s_applying = false;
				}

				SaveApplied?.Invoke();
			}

			return true;
		}

		private static string AccountNameToKeep(SaveSnapshot cloud)
		{
			if (BaseJson != null || cloud == null) return null;

			var name = DisplayNameRules.Sanitize(cloud.displayName ?? string.Empty);
			return DisplayNameRules.Check(name) == NameCheck.Ok ? name : null;
		}

		// The name was held while the pick was open (or before the first agreement with the account): send it now.
		private static void PushNameIfAgreed(SyncOutcome outcome)
		{
			if (outcome is SyncOutcome.UpToDate or SyncOutcome.Uploaded or SyncOutcome.Downloaded) _ = UiProfileState.SyncToServiceAsync();
		}

		// The Profile's best counts the account's all-time entry, which this device only learns from a submit or from this read.
		private static async Task<bool> RefreshBoardBestAsync()
		{
			var leaderboard = LeaderboardService.TryGetInstance();
			return leaderboard != null && await leaderboard.RefreshStoredAllTimeBestAsync();
		}

		// Replaces this device's progress with the cloud save and remembers it as the agreed one.
		private static void ApplyCloud(SaveSnapshot cloud)
		{
			m_s_applying = true;
			try
			{
				var result = LocalSave.Import(cloud);
				if (result != ImportResult.Applied) Debug.LogWarning(k_LogPrefix + $"the cloud save could not be applied: {result}");
			}
			finally
			{
				m_s_applying = false;
			}

			WriteBase(cloud.ToJson());
			_ = UiProfileState.SyncToServiceAsync();
			SaveApplied?.Invoke();
		}

		private static async Task<bool> EnsureSignedInAsync()
		{
			var service = LeaderboardService.TryGetInstance();
			if (service == null)
			{
				Debug.LogWarning(k_LogPrefix + "no LeaderboardService in the scene (play from Bootstrap)");
				return false;
			}

			try
			{
				await service.EnsureReadyAsync();
				if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
				return AuthenticationService.Instance.IsSignedIn;
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"Unity Services could not start: {e.GetType().Name}: {e.Message}");
				return false;
			}
		}

		// When the cached session stops working (the account deleted on another device, say), the Authentication SDK throws it away and the
		// next anonymous sign-in makes a new player. The account flag would still be set, so a sync would "save" to that stranger and a
		// sign out would then clear the only copy. An account signed in before the id was stored adopts the current one.
		private static bool StillTheAccountPlayer()
		{
			var current = AuthenticationService.Instance.PlayerId;
			var expected = PlayerPrefs.GetString(k_PlayerKey, string.Empty);
			if (expected.Length > 0) return expected == current;

			PlayerPrefs.SetString(k_PlayerKey, current);
			PlayerPrefs.Save();
			return true;
		}

		// Signs the device out locally: the progress stays (nothing was cleared), everything remembered for the account's player goes.
		private static void DropLostAccount()
		{
			Debug.LogWarning(k_LogPrefix + "this device's sign-in no longer belongs to the account: signed out here, the progress is kept");
			PlayerPrefs.SetInt(k_LostKey, 1);
			LocalSave.ClearAccountCaches();
			LastSyncOutcome = SyncOutcome.SessionLost;
			ForgetAccount(); // last: it raises Changed, and the listeners read the flags above
		}

		// After a refused sign-in the session is signed out but still cached: signing in anonymously gives the same player back.
		private static async Task RestoreAnonymousAsync()
		{
			try
			{
				if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"the anonymous player could not be restored: {e.GetType().Name}: {e.Message}");
			}
		}

		private static AccountResult Failure(Exception e, bool creating)
		{
			var code = e is RequestFailedException logged ? $" (code {logged.ErrorCode})" : string.Empty;
			Debug.LogWarning(k_LogPrefix + $"{(creating ? "create" : "sign in")} failed: {e.GetType().Name}{code}: {e.Message}");
			if (e is RequestFailedException request)
			{
				if (request.ErrorCode == CommonErrorCodes.TooManyRequests) return new AccountResult(AccountError.TooManyRequests, detail: e.Message);
				if (request.ErrorCode == CommonErrorCodes.TransportError) return new AccountResult(AccountError.Offline, detail: e.Message);
				if (request.ErrorCode == CommonErrorCodes.Timeout || request.ErrorCode == CommonErrorCodes.ServiceUnavailable)
					return new AccountResult(AccountError.Failed, detail: e.Message);

				if (creating)
				{
					if (request.ErrorCode == AuthenticationErrorCodes.InvalidParameters || request.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
						return new AccountResult(AccountError.UsernameUnavailable, detail: e.Message);
				}
				else if (request.ErrorCode != AuthenticationErrorCodes.BannedUser)
				{
					// The service answered and refused the sign in. Its error code for a wrong username or password is not documented (a
					// wrong password did not come back as InvalidParameters), and nothing else in a sign in can be wrong with the player's
					// input, so every answered refusal reads as wrong credentials. A network or service problem was handled above.
					return new AccountResult(AccountError.WrongCredentials, detail: e.Message);
				}
			}

			return new AccountResult(AccountError.Failed, detail: e.Message);
		}

		private static void RememberAccount(string username)
		{
			PlayerPrefs.SetInt(k_HasKey, 1);
			PlayerPrefs.SetString(k_NameKey, username);
			PlayerPrefs.SetString(k_PlayerKey, AuthenticationService.Instance.PlayerId);
			PlayerPrefs.DeleteKey(k_LostKey);
			PlayerPrefs.Save();
			// Here, not only when the menu next shows: a sign out straight after this would leave no account to see.
			SignInReminder.Stop();
			Changed?.Invoke();
		}

		private static void WriteBase(string json)
		{
			PlayerPrefs.SetString(k_BaseKey, json ?? string.Empty);
			PlayerPrefs.Save();
		}

		private static void ClearBase()
		{
			PlayerPrefs.DeleteKey(k_BaseKey);
			PlayerPrefs.Save();
		}

		private static void SetBusy(bool busy)
		{
			m_s_busy = busy;
			Changed?.Invoke();
		}

		private static SyncOutcome Finish(SyncOutcome outcome)
		{
			LastSyncOutcome = outcome;
			Changed?.Invoke();
			return outcome;
		}

		private static void ScheduleUpload()
		{
			StopUploadTimer();
			m_s_uploadScheduled = true;
			m_s_uploadTimer = Tween.Delay(k_UploadDelaySeconds, () =>
			{
				m_s_uploadScheduled = false;
				_ = SyncAsync();
			}, useUnscaledTime: true);
		}

		private static void StopUploadTimer()
		{
			if (m_s_uploadTimer.isAlive) m_s_uploadTimer.Stop();
			m_s_uploadScheduled = false;
		}

		private static void OnProgressChanged() => NotifyProgressChanged();

		private static void OnBadgeUnlocked(BadgeUnlock unlock) => NotifyProgressChanged();

		// An upload still waiting for its timer goes out when the player leaves the app, which may be the last chance.
		private static void OnFocusChanged(bool hasFocus)
		{
			if (hasFocus || !m_s_uploadScheduled || !HasAccount) return;

			StopUploadTimer();
			_ = SyncAsync();
		}

		private static bool IsOffline() => Application.internetReachability == NetworkReachability.NotReachable;

		/// <summary>Runs a request against <see cref="k_RequestTimeoutSeconds"/>. False when the timer won (the request is abandoned and may still finish). The timer is PrimeTween's, which works on WebGL where Task.Delay does not.</summary>
		private static async Task<bool> WithTimeout(Func<Task> request)
		{
			var timeout = new TaskCompletionSource<bool>();
			var timer = Tween.Delay(k_RequestTimeoutSeconds, () => timeout.TrySetResult(false), useUnscaledTime: true);

			var task = request();
			var winner = await Task.WhenAny(task, timeout.Task);
			timer.Stop();
			if (winner != task) return false;

			await task; // rethrows the request's own failure
			return true;
		}
	}
}
