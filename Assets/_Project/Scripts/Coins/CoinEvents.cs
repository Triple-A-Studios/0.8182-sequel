using System;
using UnityEngine;

namespace Opoint8182.Coins
{
	/// <summary>
	/// Static event bus for coins collected in the world, like <c>CombatEvents</c>. Its own bus on purpose: everything raised
	/// as <c>CombatEvents.Restored</c> heals the plane. Crash payouts do not come through here (they are worked out from
	/// <c>CombatEvents.Crashed</c> by <see cref="CoinTuning"/>).
	/// </summary>
	public static class CoinEvents
	{
		/// <summary>A coin pickup was flown through: what it pays and where it was.</summary>
		public static event Action<int, Vector3> PickupCollected;

		public static void RaisePickupCollected(int value, Vector3 position) => PickupCollected?.Invoke(value, position);
	}
}
