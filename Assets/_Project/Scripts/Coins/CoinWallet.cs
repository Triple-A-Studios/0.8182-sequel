using System;
using UnityEngine;

namespace Opoint8182.Coins
{
	/// <summary>
	/// The player's spendable coin balance, saved locally in <see cref="PlayerPrefs"/> (no cloud, soft: clearing storage resets
	/// it). Kept apart from <c>PlayerStats.CoinsCollected</c>, the lifetime total earned, which spending will never lower.
	/// Nothing spends yet (the shop is Beta), so the only writer in play is <c>GameManager.EndRun</c>.
	/// </summary>
	public static class CoinWallet
	{
		private const string k_BalanceKey = "coins.balance";

		private static bool m_s_loaded;
		private static int m_s_balance;

		/// <summary>Raised after the balance changed.</summary>
		public static event Action Changed;

		public static int Balance { get { EnsureLoaded(); return m_s_balance; } }

		/// <summary>Adds earned coins and saves at once. Zero or less does nothing. The balance stops at <see cref="int.MaxValue"/>.</summary>
		public static void Add(int amount)
		{
			if (amount <= 0) return;

			EnsureLoaded();
			m_s_balance = amount > int.MaxValue - m_s_balance ? int.MaxValue : m_s_balance + amount;
			Save();
			Changed?.Invoke();
		}

		/// <summary>Sets the balance to a saved value (a restored save snapshot; below zero counts as zero) and saves. Raises <see cref="Changed"/>.</summary>
		public static void Restore(int balance)
		{
			m_s_loaded = true;
			m_s_balance = Mathf.Max(0, balance);
			Save();
			Changed?.Invoke();
		}

		/// <summary>Empties the balance (Editor test menu, and the future "delete my data" path).</summary>
		public static void Reset()
		{
			m_s_loaded = true;
			m_s_balance = 0;
			Save();
			Changed?.Invoke();
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void Initialize()
		{
			// Editor Play with domain reload off keeps statics: drop the cache and the handlers.
			m_s_loaded = false;
			Changed = null;
		}

		private static void Save()
		{
			PlayerPrefs.SetInt(k_BalanceKey, m_s_balance);
			PlayerPrefs.Save();
		}

		private static void EnsureLoaded()
		{
			if (m_s_loaded) return;
			m_s_loaded = true;

			m_s_balance = Mathf.Max(0, PlayerPrefs.GetInt(k_BalanceKey, 0));
		}
	}
}
