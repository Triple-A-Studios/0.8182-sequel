using UnityEngine;

namespace Opoint8182.Building
{
	/// <summary>
	/// Brings a newly spawned building up out of the ground instead of letting it appear (backlog #68), the slam of
	/// <see cref="BuildingCollapse"/> the other way round. The building is in play the whole time, colliders included: it is
	/// spawned far enough ahead to be standing before the plane gets there. Scaled time, so pause holds it. Numbers:
	/// <see cref="BuildingCollapseTuning"/>.
	/// </summary>
	public class BuildingRise : MonoBehaviour
	{
		private const float k_ShakeRadiansPerSecond = 70f;

		private float m_elapsed;
		private Vector3 m_endPosition;

		/// <summary>Sinks <paramref name="building"/> (its root) under the ground and raises it back to where it was placed.</summary>
		public static void Begin(GameObject building)
		{
			var rise = building.AddComponent<BuildingRise>();
			rise.m_endPosition = building.transform.position;
			rise.Apply(0f);
		}

		private void Update()
		{
			m_elapsed += Time.deltaTime;
			var t = Mathf.Clamp01(m_elapsed / BuildingCollapseTuning.Current.RiseSeconds);
			Apply(t);

			if (t >= 1f) Destroy(this);
		}

		private void Apply(float t)
		{
			var tuning = BuildingCollapseTuning.Current;

			// Fast out of the ground, then settling into place.
			var left = (1f - t) * (1f - t);
			var shake = Mathf.Sin(m_elapsed * k_ShakeRadiansPerSecond) * tuning.Shake * (1f - t);
			transform.position = m_endPosition + Vector3.down * (tuning.Depth * left) + Vector3.right * shake;
		}
	}
}
