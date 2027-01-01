using Opoint8182.Stats;
using UnityEngine;

namespace Opoint8182.Tutorial
{
	/// <summary>
	/// What this device remembers about the tutorial: whether the first-PLAY offer was answered or skipped, and whether the tutorial was
	/// ever started or finished. Plain <c>PlayerPrefs</c>, deliberately outside the cloud save.
	/// </summary>
	public static class TutorialProgress
	{
		private const string k_OfferedKey = "tutorial.offered";
		private const string k_SkippedKey = "tutorial.skipped";
		private const string k_FinishedKey = "tutorial.finished";
		private const string k_WatchedKey = "tutorial.watched";
		private const string k_ForceOfferKey = "tutorial.forceOffer";

		/// <summary>The next PLAY offers the tutorial: a player with no finished runs who has neither been asked nor flown it.</summary>
		public static bool ShouldOffer => Has(k_ForceOfferKey) || (!Has(k_OfferedKey) && !Has(k_FinishedKey) && PlayerStats.RunsFlown == 0);

		/// <summary>The player skipped the offer and has not finished the tutorial since: HOW TO PLAY opens with the popup about it.</summary>
		public static bool ShouldShowTauntPopup => Has(k_SkippedKey) && !Has(k_FinishedKey);

		/// <summary>The running tutorial teases the player: they skipped the offer, or they have watched it before. Set by <see cref="BeginWatch"/>.</summary>
		public static bool IsTauntRun { get; private set; }

		/// <summary>The tutorial is being started from the menu. A restart does not come through here, so it keeps the tone it began with.</summary>
		public static void BeginWatch()
		{
			IsTauntRun = Has(k_SkippedKey) || Has(k_WatchedKey) || Has(k_FinishedKey);
			Set(k_WatchedKey);
		}

		public static void MarkAccepted()
		{
			PlayerPrefs.DeleteKey(k_ForceOfferKey);
			Set(k_OfferedKey);
		}

		public static void MarkSkipped()
		{
			Set(k_SkippedKey);
			MarkAccepted();
		}

		public static void MarkFinished() => Set(k_FinishedKey);

		/// <summary>Forgets everything, as on a new install.</summary>
		public static void Reset()
		{
			PlayerPrefs.DeleteKey(k_OfferedKey);
			PlayerPrefs.DeleteKey(k_SkippedKey);
			PlayerPrefs.DeleteKey(k_FinishedKey);
			PlayerPrefs.DeleteKey(k_WatchedKey);
			PlayerPrefs.DeleteKey(k_ForceOfferKey);
			PlayerPrefs.Save();
		}

		/// <summary>For testing on a device with runs already flown: forgets everything and offers on the next PLAY anyway.</summary>
		public static void ForceOffer()
		{
			Reset();
			Set(k_ForceOfferKey);
		}

		private static bool Has(string key) => PlayerPrefs.GetInt(key, 0) == 1;

		private static void Set(string key)
		{
			PlayerPrefs.SetInt(key, 1);
			PlayerPrefs.Save();
		}
	}
}
