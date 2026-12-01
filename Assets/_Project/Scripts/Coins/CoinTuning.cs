using Alchemy.Inspector;
using Opoint8182.Building;
using Opoint8182.Common;
using UnityEngine;
using Bldng = Opoint8182.Building.Building;

namespace Opoint8182.Coins
{
	/// <summary>
	/// Every tunable number of the coin economy, in one asset (<c>Resources/CoinTuning</c>) so income can be adjusted after
	/// playtests without touching code: it will also set what shop items cost. Open it with <c>Tools > Coins > Select Tuning</c>.
	/// In its own file because Unity binds a ScriptableObject asset to its script by file name.
	/// </summary>
	[CreateAssetMenu(fileName = "CoinTuning", menuName = "Opoint8182/Coin Tuning")]
	public class CoinTuning : ScriptableObject
	{
		public const string RESOURCE_NAME = "CoinTuning";

		[Title("Perfect Crash Payouts")]
		[SerializeField] [Min(0)] private int m_normalPerfectPayout = 10;
		[SerializeField] [Min(0)] private int m_toughPerfectPayout = 30;

		private static CoinTuning m_s_current;

		/// <summary>The project's tuning asset. Falls back to the defaults above, with a warning, if it is missing.</summary>
		public static CoinTuning Current
		{
			get
			{
				if (m_s_current != null) return m_s_current;

				m_s_current = Resources.Load<CoinTuning>(RESOURCE_NAME);
				if (m_s_current == null)
				{
					Debug.LogWarning($"[Coins] Resources/{RESOURCE_NAME} is missing, using the default payouts.");
					m_s_current = CreateInstance<CoinTuning>();
				}

				return m_s_current;
			}
		}

		/// <summary>
		/// Coins one crash pays, from the arguments of <see cref="CombatEvents.Crashed"/>: only a perfect crash (quality 1) on a
		/// normal or tough building pays. A mistimed tough hit (<paramref name="countsForCombo"/> false) pays nothing.
		/// </summary>
		public int PayoutFor(ICrashSource source, float quality, bool countsForCombo)
		{
			if (!countsForCombo || quality < 1f) return 0;

			return PerfectPayoutFor(source);
		}

		/// <summary>What a perfect crash into this pays: 0 for anything but a normal or tough building.</summary>
		public int PerfectPayoutFor(ICrashSource source)
		{
			if (source is not Bldng building) return 0;

			return building.BuildingType switch
			{
				BuildingType.Normal => m_normalPerfectPayout,
				BuildingType.Tough => m_toughPerfectPayout,
				_ => 0
			};
		}
	}
}
