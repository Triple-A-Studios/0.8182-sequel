using Opoint8182.Badges;
using Opoint8182.Coins;
using Opoint8182.Daily;
using Opoint8182.Leaderboard;
using Opoint8182.Stats;
using Opoint8182.UI;
using UnityEngine;

namespace Opoint8182.Account
{
	/// <summary>Why <see cref="LocalSave.Import"/> did or did not apply a snapshot.</summary>
	public enum ImportResult
	{
		Applied,

		/// <summary>No snapshot, or one this build cannot read as a snapshot at all.</summary>
		Invalid,

		/// <summary>Written by a newer build (its format version is above <see cref="LocalSave.FORMAT_VERSION"/>); nothing was changed.</summary>
		TooNew,
	}

	/// <summary>
	/// The player's progress on this device as one unit (Cloud save and optional sign-in, Pass 2): <see cref="Export"/> reads the stats,
	/// coins, badges and picks, display name and equipped plane into a <see cref="SaveSnapshot"/>; <see cref="Import"/> replaces them from one;
	/// <see cref="ClearProgress"/> returns the device to a new player. Each store keeps its own <c>PlayerPrefs</c> keys, so this class only
	/// calls their capture and restore methods and never writes a pref itself, except the one last-week marker below.
	/// Settings and practice time are not progress and are never touched. <see cref="ClearAccountCaches"/> drops what was read for the
	/// previous player (stored bests, the server's attempt count, board reads); import and clear both call it, because both end with a
	/// different player on the device.
	/// </summary>
	public static class LocalSave
	{
		/// <summary>The snapshot format this build writes and reads. Raise it only for a change older builds could not read.</summary>
		public const int FORMAT_VERSION = 1;

		/// <summary>Reads the progress on this device into a snapshot.</summary>
		public static SaveSnapshot Export()
		{
			var snapshot = new SaveSnapshot
			{
				version = FORMAT_VERSION,
				stats = PlayerStats.Capture(),
				coinBalance = CoinWallet.Balance,
				badges = BadgeService.Capture(),
				displayName = UiProfileState.DisplayName,
				equippedPlane = PlaneSelection.ChosenId,
			};

			snapshot.hasPickedBadges = BadgePicks.Capture(snapshot.pickedBadges);
			return snapshot;
		}

		/// <summary>
		/// Replaces the progress on this device with <paramref name="snapshot"/> (a replace, never a merge: the player picked one save) and
		/// drops the caches that belonged to the previous player. Nothing changes unless the result is <see cref="ImportResult.Applied"/>.
		/// Badges go in before the picks, which only keep earned badges.
		/// </summary>
		public static ImportResult Import(SaveSnapshot snapshot)
		{
			if (snapshot == null) return ImportResult.Invalid;
			if (snapshot.version > FORMAT_VERSION) return ImportResult.TooNew;
			if (snapshot.version < 1) return ImportResult.Invalid;

			PlayerStats.Restore(snapshot.stats);
			CoinWallet.Restore(snapshot.coinBalance);
			BadgeService.Restore(snapshot.badges);
			BadgePicks.Restore(snapshot.hasPickedBadges, snapshot.pickedBadges);
			UiProfileState.RestoreName(snapshot.displayName);
			PlaneSelection.Restore(snapshot.equippedPlane);

			ClearAccountCaches();
			return ImportResult.Applied;
		}

		/// <summary>
		/// Returns the device to a new player: no stats, coins, badges or picks, a newly generated display name and the default plane. For
		/// signing out, which then starts a fresh anonymous player. Settings and practice time stay.
		/// </summary>
		public static void ClearProgress()
		{
			PlayerStats.Reset();
			CoinWallet.Reset();
			BadgeService.Reset(); // also forgets the picks
			UiProfileState.ResetName();
			PlaneSelection.Reset();

			ClearAccountCaches();
		}

		/// <summary>
		/// Drops everything this device remembered about the signed-in player that is not progress: the stored weekly and all-time bests
		/// (they decide which scores get sent, so a stale one would keep a new account's scores from ever being submitted), the last week's
		/// results marker, the leaderboard reads (their rows mark the old player as "self"), the server's attempt count and run ticket, and what
		/// the service last accepted as the display name.
		/// </summary>
		public static void ClearAccountCaches()
		{
			LeaderboardService.ClearStoredBests();
			PlayerPrefs.DeleteKey(LeaderboardLastWeekResultsSource.SHOWN_VERSION_KEY);
			PlayerPrefs.Save();

			var leaderboard = LeaderboardService.TryGetInstance();
			if (leaderboard != null) leaderboard.ClearAccountCaches();

			DailyPlay.ClearServerState();

			// The name belongs to the player on the service too: the new player has not been given this device's name yet.
			UiProfileState.ForgetSyncState();
		}
	}
}
