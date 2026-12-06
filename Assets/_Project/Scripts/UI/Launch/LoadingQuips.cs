namespace Opoint8182.UI
{
	/// <summary>
	/// The destruction one-liners on the loading screen (mockup S01). One is picked at random per launch. Yours to
	/// rewrite: keep them short enough for one line at the loading screen's quip size (about 70 characters).
	/// </summary>
	public static class LoadingQuips
	{
		public static readonly string[] All =
		{
			"Buildings are meant to be avoided??",
			"Out of Fuel?? Go to a filling station... OH RIGHT, you're in AIR",
			// "Every skyline is a refuel station if you are brave enough.",
			"The only place where you get rewarded for crashing",
			"There are no brakes, only boost",
			"Gravity, is just a suggestion ig...",
			"Avoid the Red ones, or dont, your call",
			"I donk know man, think of a funny joke yourself, I am tired",
			"Is it a bird? Is it a plane? Its superman... uhhh no it was a plane, and it crashed",
			"When Captain America throws his mighty shield, all those who choose to oppose his shield must yield... unless you're a plane",
			"Who thought planes could be used in such a way...",
			"Most people get only 1 attempt, you get 3, be grateful...",
			"Make everyone think, \'Who gave this guy a license?\'",
		};

		/// <summary>The first quip is the mockup's sample line; used when no randomness is wanted.</summary>
		public static string Sample => All[0];

		public static string Pick()
		{
			return All[UnityEngine.Random.Range(0, All.Length)];
		}
	}
}
