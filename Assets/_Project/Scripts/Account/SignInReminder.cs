using System;
using System.Globalization;
using Opoint8182.Stats;
using UnityEngine;

namespace Opoint8182.Account
{
	/// <summary>
	/// The reminder that progress without an account lives only on this device or browser (Release readiness Pass 4c). For a player with no
	/// account and <see cref="RUNS_BEFORE"/> finished runs: on the web, where a save is most fragile, up to three times at least a week apart;
	/// elsewhere once. Signing in or creating an account ends it on this device for good. The menu picks the moment. The flags are device
	/// prefs outside the save snapshot, so a download or a clear never touches them.
	/// </summary>
	public static class SignInReminder
	{
		/// <summary>Finished runs (practice included) before the first reminder: until then there is little to lose.</summary>
		public const int RUNS_BEFORE = 3;

		private const int k_WebTimes = 3;
		private const long k_WebSecondsBetween = 7 * 24 * 60 * 60;

		private const string k_ShownKey = "account.reminder_shown";
		private const string k_LastKey = "account.reminder_last"; // Unix seconds, as text: PlayerPrefs has no long
		private const string k_StoppedKey = "account.reminder_stopped";

		/// <summary>True when the menu should remind now.</summary>
		public static bool ShouldShow() => ShouldShow(Application.platform == RuntimePlatform.WebGLPlayer, Now);

		/// <summary><see cref="ShouldShow()"/> for a given platform and time.</summary>
		public static bool ShouldShow(bool web, long now)
		{
			if (AccountService.HasAccount)
			{
				Stop();
				return false;
			}

			if (PlayerPrefs.HasKey(k_StoppedKey) || PlayerStats.RunsFlown < RUNS_BEFORE) return false;

			var shown = PlayerPrefs.GetInt(k_ShownKey, 0);
			if (shown == 0) return true;
			if (!web || shown >= k_WebTimes) return false;

			long.TryParse(PlayerPrefs.GetString(k_LastKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var last);
			return now - last >= k_WebSecondsBetween;
		}

		/// <summary>Counts a reminder that has just been put on screen.</summary>
		public static void MarkShown() => MarkShown(Now);

		/// <summary><see cref="MarkShown()"/> at a given time.</summary>
		public static void MarkShown(long now)
		{
			PlayerPrefs.SetInt(k_ShownKey, PlayerPrefs.GetInt(k_ShownKey, 0) + 1);
			PlayerPrefs.SetString(k_LastKey, now.ToString(CultureInfo.InvariantCulture));
			PlayerPrefs.Save();
		}

		/// <summary>Forgets what was shown, and that an account was ever here (tests and the dev reset only).</summary>
		public static void Reset()
		{
			PlayerPrefs.DeleteKey(k_ShownKey);
			PlayerPrefs.DeleteKey(k_LastKey);
			PlayerPrefs.DeleteKey(k_StoppedKey);
			PlayerPrefs.Save();
		}

		private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

		/// <summary>This device has had an account: no more reminders (called when one is created or signed in to).</summary>
		public static void Stop()
		{
			if (PlayerPrefs.HasKey(k_StoppedKey)) return;

			PlayerPrefs.SetInt(k_StoppedKey, 1);
			PlayerPrefs.Save();
		}
	}
}
