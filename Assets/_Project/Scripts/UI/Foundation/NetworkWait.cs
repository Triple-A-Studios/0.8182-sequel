using System.Threading.Tasks;
using UnityEngine;

namespace Opoint8182.UI
{
	/// <summary>
	/// The shortest time a check or retry that needs the network shows its busy state (backlog #35): when the answer comes at
	/// once the tap would otherwise look like nothing happened. <see cref="Begin"/> when the request goes out, then await
	/// <see cref="HoldAsync"/> before showing the answer. Used for checks and retries; a run that starts successfully is not
	/// held, the loading cover already shows it.
	/// </summary>
	public readonly struct NetworkWait
	{
		public const float MIN_SECONDS = 1f;

		private readonly float m_start;

		private NetworkWait(float start)
		{
			m_start = start;
		}

		public static NetworkWait Begin() => new(Time.realtimeSinceStartup);

		/// <summary>Completes once <see cref="MIN_SECONDS"/> have passed since <see cref="Begin"/>; at once if they already have.</summary>
		public async Task HoldAsync()
		{
			// Task.Yield, not Task.Delay: WebGL has no threads to run a delay's timer on.
			while (Time.realtimeSinceStartup - m_start < MIN_SECONDS)
			{
				await Task.Yield();
			}
		}
	}
}
