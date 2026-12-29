using Opoint8182.Tutorial;
namespace Opoint8182.UI
{
	/// <summary>
	/// HUD values whose real systems arrive in later milestones (UI shell only, see the UI scope rule in plan.md).
	/// One place so the placeholders are easy to find and replace.
	/// </summary>
	public static class HudPlaceholderData
	{
		/// <summary>Pause popup: mode line in a practice run (no attempt is used).</summary>
		public const string PausePracticeModeLine = "PRACTICE · NO ATTEMPT USED";

		/// <summary>Pause popup: mode line in the tutorial, which counts toward nothing.</summary>
		public const string PauseTutorialModeLine = "TUTORIAL · NOTHING COUNTS";

		/// <summary>Tutorial stand-in toasts, until the guide panel and its text land.</summary>
		public const string TutorialRetryPrefix = "AGAIN · ";

		public static string TutorialStepName(TutorialStep step)
		{
			return step switch
			{
				TutorialStep.Steer => "STEER UP, DOWN, LEFT, RIGHT",
				TutorialStep.Refuel => "CRASH INTO THE WEAK POINT",
				TutorialStep.ToughBuilding => "BOOST THROUGH THE TOUGH BUILDING",
				TutorialStep.Avoid => "DODGE OBSTACLES AND BIRDS",
				TutorialStep.HealthPickup => "GRAB THE HEALTH",
				TutorialStep.HealBuilding => "HIT THE HEAL BUILDING'S WEAK POINT",
				TutorialStep.Coins => "COLLECT COINS",
				TutorialStep.Combo => "CRASH 3 IN A ROW",
				_ => string.Empty
			};
		}
	}
}
