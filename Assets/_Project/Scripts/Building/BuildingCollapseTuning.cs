using UnityEngine;

namespace Opoint8182.Building
{
	/// <summary>
	/// The building collapse (backlog #52) and rise (backlog #68), their numbers in one asset (<c>Resources/BuildingCollapseTuning</c>). Changes apply
	/// at once, also during Play. Open it with <c>Tools > Building Collapse > Select Tuning</c>. In its own file because Unity
	/// binds a ScriptableObject asset to its script by file name.
	/// </summary>
	[CreateAssetMenu(fileName = "BuildingCollapseTuning", menuName = "Opoint8182/Building Collapse Tuning")]
	public class BuildingCollapseTuning : ScriptableObject
	{
		public const string RESOURCE_NAME = "BuildingCollapseTuning";

		[SerializeField] [Min(0.05f)] private float m_seconds = 1f;
		[Tooltip("How long a newly spawned building takes to come up out of the ground.")]
		[SerializeField] [Min(0.05f)] private float m_riseSeconds = 1f;
		[Tooltip("How far it drops (and rises from), in world units: enough to take the whole model under the ground.")]
		[SerializeField] [Min(0f)] private float m_depth = 28f;
		[Tooltip("Sideways judder while it moves, in world units, fading out.")]
		[SerializeField] [Min(0f)] private float m_shake = 0.35f;

		private static BuildingCollapseTuning m_s_current;

		/// <summary>The project's tuning asset. Falls back to the defaults above, with a warning, if it is missing.</summary>
		public static BuildingCollapseTuning Current
		{
			get
			{
				if (m_s_current != null) return m_s_current;

				m_s_current = Resources.Load<BuildingCollapseTuning>(RESOURCE_NAME);
				if (m_s_current == null)
				{
					Debug.LogWarning($"[Collapse] Resources/{RESOURCE_NAME} is missing, using the default values.");
					m_s_current = CreateInstance<BuildingCollapseTuning>();
				}

				return m_s_current;
			}
		}

		public float Seconds => m_seconds;
		public float RiseSeconds => m_riseSeconds;
		public float Depth => m_depth;
		public float Shake => m_shake;
	}
}
