using System;
using System.Collections.Generic;
using Opoint8182.Badges;
using Opoint8182.Stats;

namespace Opoint8182.Account
{
	/// <summary>
	/// Everything a cloud save holds, as one plain object (<see cref="LocalSave.Export"/> builds it, <see cref="LocalSave.Import"/> puts it
	/// back). Progress only: settings and practice time stay on the device. Serialised with <c>JsonUtility</c>, so every field is public and
	/// lowercase-first, and a field added later reads as its default from an older save. <see cref="version"/> is the format: bump
	/// <see cref="LocalSave.FORMAT_VERSION"/> only for a change an older build could not read; adding a field needs no bump.
	/// </summary>
	[Serializable]
	public sealed class SaveSnapshot
	{
		public int version;

		/// <summary>Lifetime stats. <c>coinsCollected</c> in here is the lifetime coin total, <see cref="coinBalance"/> the spendable one.</summary>
		public StatsTotals stats;

		public int coinBalance;

		/// <summary>Earned badges in catalog order; one with no tier earned is left out.</summary>
		public List<BadgeEntry> badges = new();

		/// <summary>False while the Profile's badge set is still derived from what is earned; <see cref="pickedBadges"/> is then empty.</summary>
		public bool hasPickedBadges;

		public List<string> pickedBadges = new();

		public string displayName;

		/// <summary>The plane the player chose, empty when none (the catalog default is then equipped).</summary>
		public string equippedPlane;

		/// <summary>
		/// True when there is nothing worth keeping: no run flown, no coins held or earned and no badge. A fresh anonymous player is empty
		/// (its generated name and default plane do not count), which is how a sign-in knows it need not ask which save to keep.
		/// </summary>
		public bool IsEmpty =>
			stats.runsFlown == 0 && stats.totalScore == 0 && stats.coinsCollected == 0 && coinBalance == 0 && badges.Count == 0;

		/// <summary>The snapshot as JSON.</summary>
		public string ToJson() => UnityEngine.JsonUtility.ToJson(this);

		/// <summary>Reads a snapshot from JSON; null when the text is empty or not a snapshot.</summary>
		public static SaveSnapshot FromJson(string json)
		{
			if (string.IsNullOrWhiteSpace(json)) return null;

			try
			{
				var snapshot = UnityEngine.JsonUtility.FromJson<SaveSnapshot>(json);
				if (snapshot == null) return null;

				// JsonUtility leaves a list the JSON did not mention as null on some paths; the rest of the code can rely on them.
				snapshot.badges ??= new List<BadgeEntry>();
				snapshot.pickedBadges ??= new List<string>();

				// These two come from floats, and JsonUtility can read such a double back with another last digit (#63). Snapped back
				// to the float, a snapshot that was read writes the same text as the one that wrote it.
				snapshot.stats.distanceMeters = (float)snapshot.stats.distanceMeters;
				snapshot.stats.longestRunSeconds = (float)snapshot.stats.longestRunSeconds;
				return snapshot;
			}
			catch (Exception)
			{
				return null;
			}
		}
	}
}
