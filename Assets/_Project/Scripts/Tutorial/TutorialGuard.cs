using Opoint8182.Altitude;
using Opoint8182.Common;
using Opoint8182.Fuel;
using Opoint8182.Health;
using Opoint8182.Lateral;
using Opoint8182.Obstacle;
using Opoint8182.Player;
using UnityEngine;

namespace Opoint8182.Tutorial
{
	/// <summary>
	/// Makes a run impossible to lose: fuel and health stop at a floor, the plane is held just inside the ground, ceiling and side
	/// warning lines, and a large obstacle that was hit lets the plane through. Added to the plane by <see cref="PlayerManager"/> when a
	/// tutorial run starts; the game scene reloads for every run, so nothing has to be put back.
	/// </summary>
	[RequireComponent(typeof(PlaneController))]
	public class TutorialGuard : MonoBehaviour
	{
		private const float k_FuelFloor = 0.3f;
		private const float k_HealthFloor = 0.3f;

		// How far inside the warning lines the plane is held.
		private const float k_BoundsMargin = 0.5f;

		private void Awake()
		{
			GetComponent<FuelSystem>().MinFraction = k_FuelFloor;
			GetComponent<HealthSystem>().MinFraction = k_HealthFloor;

			var altitude = GetComponent<AltitudeSystem>();
			var side = GetComponent<LateralSystem>().SoftBoundX - k_BoundsMargin;
			GetComponent<PlaneController>().FlightLimits = Rect.MinMaxRect(
				-side, altitude.GroundSoftY + k_BoundsMargin, side, altitude.CeilingY - k_BoundsMargin);
		}

		private void OnEnable() => CombatEvents.DamageDealt += HandleDamageDealt;

		private void OnDisable() => CombatEvents.DamageDealt -= HandleDamageDealt;

		// The large obstacle is solid. A normal run ends on it; a plane that survives would push against it for good.
		private static void HandleDamageDealt(IDamageDealer source, float damage)
		{
			if (source is not ObstacleBuilding obstacle) return;

			foreach (var part in obstacle.GetComponentsInChildren<Collider>()) part.enabled = false;
		}
	}
}
