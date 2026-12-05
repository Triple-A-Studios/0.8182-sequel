using UnityEngine.UIElements;

namespace Opoint8182.UI
{
	/// <summary>
	/// A slow opacity pulse on one element while something is being waited for (<c>.shimmer</c> in <c>Theme.uss</c>), the same
	/// rhythm as the loading skeletons. Classes only, no inline styles, so the element is left as it was when it stops. Make
	/// one per element and set <see cref="Active"/>.
	/// </summary>
	public class Shimmer
	{
		private const string k_Class = "shimmer";
		private const string k_DimClass = "shimmer--dim";
		private const long k_PulseMs = 520;

		private readonly VisualElement m_element;
		private readonly IVisualElementScheduledItem m_pulse;
		private bool m_active;

		public Shimmer(VisualElement element)
		{
			m_element = element;
			m_pulse = element.schedule.Execute(() => element.ToggleInClassList(k_DimClass)).Every(k_PulseMs);
			m_pulse.Pause();
		}

		public bool Active
		{
			get => m_active;
			set
			{
				if (m_active == value) return;
				m_active = value;

				m_element.EnableInClassList(k_Class, value);
				if (!value)
				{
					m_pulse.Pause();
					m_element.RemoveFromClassList(k_DimClass);
					return;
				}

				m_element.AddToClassList(k_DimClass);
				m_pulse.Resume();
			}
		}
	}
}
