using System;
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

		/// <summary>Tutorial lesson panel: the line above the lesson's name.</summary>
		public static string TutorialCount(TutorialStep step, bool isRetry)
		{
			var count = $"LESSON {(int)step + 1} OF {Enum.GetValues(typeof(TutorialStep)).Length}";
			return isRetry ? count + " · TRY AGAIN" : count;
		}

		/// <summary>Tutorial lesson panel: how to do it, worded for touch or for the keyboard.</summary>
		public static string TutorialStepHint(TutorialStep step, bool touch)
		{
			return step switch
			{
				TutorialStep.Steer => touch ? "Drag your thumb on the joystick." : "Use WASD or the arrow keys.",
				TutorialStep.Refuel => "Fly into the target on the building to fill your fuel.",
				TutorialStep.ToughBuilding => (touch ? "Hold BOOST" : "Hold SHIFT") + " until you hit it.",
				TutorialStep.Avoid => "They hurt. Fly around them.",
				TutorialStep.HealthPickup => "Fly through the pickup to heal.",
				TutorialStep.HealBuilding => "Fly into the target to heal.",
				TutorialStep.Coins => "Fly through them.",
				TutorialStep.Combo => "Crashes in quick succession multiply your score.",
				_ => string.Empty
			};
		}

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
