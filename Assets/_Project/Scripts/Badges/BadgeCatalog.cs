using System.Collections.Generic;
using System.Globalization;
using Opoint8182.Stats;

namespace Opoint8182.Badges
{
	/// <summary>
	/// Every badge in the game, in the order the Profile shows them (a hidden one that was earned is drawn before the rest). Tier thresholds
	/// are tuned from play: each is one array of three values, tier 3 (bronze), tier 2 (silver), tier 1 (gold). To add a hidden
	/// badge or an easter egg, add a <see cref="BadgeDefinition.Secret"/> entry and, for an egg, call <c>BadgeService.Unlock("id")</c> where it is found.
	/// </summary>
	public static class BadgeCatalog
	{
		/// <summary>Hidden badges unlocked by id: a tutorial given up on, and HOW TO PLAY opened from the menu.</summary>
		public const string CERTIFIED_GENIUS = "certifiedgenius";

		public const string NOT_SO_SMART = "notsosmart";

		public static readonly BadgeDefinition[] All =
		{
			BadgeDefinition.Tiered("flattened", "THE\nFLATTER", "Buildings you have Flattened (and yes FLATTER is a word)",
				new long[] { 100, 500, 2500 }, () => PlayerStats.BuildingsDestroyed, Count, "buildings flattened"),

			BadgeDefinition.Tiered("streak", "STREAK\nKING", "Buildings crashed in a streak without a mistake",
				new long[] { 10, 15, 30 }, () => PlayerStats.BestCombo, Count, "buildings in a row", true),

			BadgeDefinition.Tiered("perfect", "PERFECT\nPILOT", "Total perfect crashes on a weak point",
				new long[] { 50, 250, 1000 }, () => PlayerStats.PerfectCrashes, Count, "perfect crashes"),

			BadgeDefinition.Tiered("bigrun", "BIG\nRUN", "Best score in a single ranked run",
				new long[] { 3000, 8000, 20000 }, () => PlayerBest.Current, Count, "points in one run", true),

			BadgeDefinition.Tiered("roadtrip", "LONG\nTRIP", "Are you a commercial pilot? Total distance flown",
				new long[] { 25000, 100000, 300000 }, () => (long)PlayerStats.DistanceMeters, Kilometers, "flown"),

			BadgeDefinition.Tiered("heavy", "WINGS OF\nSTEEL", "Crashed headfirst into tough building in total",
				new long[] { 25, 100, 500 }, () => PlayerStats.ToughBroken, Count, "tough buildings broken"),

			BadgeDefinition.Tiered("endurance", "NEVER\nTIRED", "Time in the air in a single run. How do you even manage to fly this long?",
				new long[] { 90, 180, 300 }, () => (long)PlayerStats.LongestRunSeconds, Clock, "in one run", true),

			BadgeDefinition.Tiered("precision", "HAWK\nEYE", "Continuous perfect crashes in a single run",
				new long[] { 5, 10, 20 }, () => PlayerStats.BestPerfectStreak, Count, "perfect crashes in a row", true),

			BadgeDefinition.Tiered("hoarder", "POINT\nHOARDER", "Points scored over all your runs",
				new long[] { 25000, 150000, 1000000 }, () => PlayerStats.TotalScore, Count, "points scored"),

			BadgeDefinition.Tiered("medic", "MEDIC", "Healing yourself but destroying others? Total heal buildings used",
				new long[] { 10, 25, 100 }, () => PlayerStats.HealsUsed, Count, "heal buildings used"),

			// Counts the lifetime total earned, so spending coins never lowers it.
			BadgeDefinition.Tiered("coins", "COIN\nCOLLECTOR", "Are you a Dragon?? Coins you have collected in total",
				new long[] { 5000, 25000, 100000 }, () => PlayerStats.CoinsCollected, Count, "coins collected"),

			// Hidden: not counted in the Profile's x / y, shown only once earned.
			BadgeDefinition.Secret("allstar", "ALL\nSTAR", "Earn every badge", EveryBadgeEarned),
			BadgeDefinition.Secret("skylegend", "SKY\nLEGEND", "Earn every tier of every badge", EveryTierEarned),
			BadgeDefinition.Secret(CERTIFIED_GENIUS, "CERTIFIED\nGENIUS", "Miss tutorial lessons 9 times in one go"),
			BadgeDefinition.Secret(NOT_SO_SMART, "NOT SO\nSMART", "You thought you did not need help... Visit HOW TO PLAY from the menu"),
		};

		/// <summary>The badges that count in the Profile's x / y (everything but the hidden ones).</summary>
		public static int CountedTotal
		{
			get
			{
				var total = 0;
				foreach (var badge in All)
				{
					if (!badge.Hidden) total++;
				}

				return total;
			}
		}

		public static BadgeDefinition Find(string id)
		{
			foreach (var badge in All)
			{
				if (badge.Id == id) return badge;
			}

			return null;
		}

		/// <summary>The badges in Profile order: earned hidden ones first, then the counted ones, never an unearned hidden one.</summary>
		public static List<BadgeDefinition> VisibleOrdered()
		{
			var list = new List<BadgeDefinition>();
			foreach (var badge in All)
			{
				if (badge.Hidden && BadgeService.EarnedTiers(badge) > 0) list.Add(badge);
			}

			foreach (var badge in All)
			{
				if (!badge.Hidden) list.Add(badge);
			}

			return list;
		}

		private static bool EveryBadgeEarned()
		{
			foreach (var badge in All)
			{
				if (!badge.Hidden && BadgeService.EarnedTiers(badge) == 0) return false;
			}

			return true;
		}

		private static bool EveryTierEarned()
		{
			foreach (var badge in All)
			{
				if (!badge.Hidden && BadgeService.EarnedTiers(badge) < badge.TierCount) return false;
			}

			return true;
		}

		private static string Count(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

		private static string Kilometers(long meters) =>
			meters >= 1000 ? (meters / 1000d).ToString("0.#", CultureInfo.InvariantCulture) + " km" : meters.ToString(CultureInfo.InvariantCulture) + " m";

		private static string Clock(long seconds) => $"{seconds / 60}:{seconds % 60:00}";
	}
}
