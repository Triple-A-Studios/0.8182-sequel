using Opoint8182.Coins;
using UnityEngine;

namespace Opoint8182.Pickup
{
	/// <summary>
	/// A coin to fly through: raises <see cref="CoinEvents.PickupCollected"/> with the value in <see cref="CoinTuning"/> and
	/// is gone. It gives no health, fuel or score, and missing it costs nothing.
	/// </summary>
	public class CoinPickup : MonoBehaviour
	{
		private bool m_collected;

		private void OnTriggerEnter(Collider other)
		{
			// Destroy waits for the end of the frame, so a second collider of the plane must not collect it twice.
			if (m_collected || !other.CompareTag("Player")) return;

			m_collected = true;
			CoinEvents.RaisePickupCollected(CoinTuning.Current.PickupValue, transform.position);
			Destroy(gameObject);
		}
	}
}
