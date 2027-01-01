using Opoint8182.Spawning;
using UnityEngine;

namespace Opoint8182.Building
{
	/// <summary>
	/// Slams a destroyed building into the ground in code instead of removing it at once (backlog #52). <see cref="Begin"/>
	/// takes the building out of play straight away (its colliders go off, so it cannot be hit again, and the spawner lets go
	/// of it, so falling behind the plane never counts as missing it); the object is then only a moving model, destroyed when
	/// the animation ends. Scaled time, so pause and hit-stop hold it. Numbers: <see cref="BuildingCollapseTuning"/>.
	/// </summary>
	public class BuildingCollapse : MonoBehaviour
	{
		private const float k_ShakeRadiansPerSecond = 70f;

		private float m_elapsed;
		private Vector3 m_startPosition;

		/// <summary>Starts the collapse of <paramref name="building"/> (its root, which holds the trigger).</summary>
		public static void Begin(GameObject building)
		{
			if (building.TryGetComponent<BuildingCollapse>(out _)) return;

			// Hit on the way up: the rise must not keep moving it.
			if (building.TryGetComponent<BuildingRise>(out var rise))
			{
				rise.enabled = false;
				Destroy(rise);
			}

			foreach (var collider in building.GetComponentsInChildren<Collider>()) collider.enabled = false;
			if (building.TryGetComponent<SpawnedEntity>(out var spawned)) spawned.Release();

			building.AddComponent<BuildingCollapse>().m_startPosition = building.transform.position;
		}

		private void Update()
		{
			var tuning = BuildingCollapseTuning.Current;
			m_elapsed += Time.deltaTime;
			var t = Mathf.Clamp01(m_elapsed / tuning.Seconds);

			// Fast off the mark, to be out of the way of the plane and the camera behind it.
			var dropped = 1f - (1f - t) * (1f - t);
			var shake = Mathf.Sin(m_elapsed * k_ShakeRadiansPerSecond) * tuning.Shake * (1f - t);
			transform.position = m_startPosition + Vector3.down * (tuning.Depth * dropped) + Vector3.right * shake;

			if (t >= 1f) Destroy(gameObject);
		}
	}
}
