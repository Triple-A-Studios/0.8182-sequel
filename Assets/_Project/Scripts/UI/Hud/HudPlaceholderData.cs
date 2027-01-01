using System;
using Opoint8182.Tutorial;
using UnityEngine;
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

		/// <summary>The tags a teased player gets for their misses, one after another through the whole run.</summary>
		private static readonly string[] m_S_TauntMissTags =
		{
			"NOT A GENIUS... ARE YOU??",
			"PROFESSOR, YOU MISSED AGAIN!!",
			"I DID NOT THINK IT WOULD COME TO THIS",
			"YOU'RE DOING THIS ON PURPOSE",
			"IT'S NOT THAT HARD!!!!!",
			"GAMBARE GAMBARE SENPAIII",
			"I AM DONE, BRO!!!",
			"I AM NOT HELPING YOU ANYMORE!!"
		};

		/// <summary>Tutorial lesson panel: the line above the lesson's name. <paramref name="misses"/> counts the run's missed attempts so far.</summary>
		public static string TutorialCount(TutorialStep step, bool isRetry, bool taunt, int misses)
		{
			var count = $"LESSON {(int)step + 1} OF {Enum.GetValues(typeof(TutorialStep)).Length}";
			if (!isRetry) return count;

			return count + " · " + (taunt ? m_S_TauntMissTags[Mathf.Max(0, misses - 1) % m_S_TauntMissTags.Length] : "TRY AGAIN");
		}

		/// <summary>Tutorial lesson panel: how to do it, worded for touch or for the keyboard.</summary>
		public static string TutorialStepHint(TutorialStep step, bool touch)
		{
			return step switch
			{
				TutorialStep.Steer => touch ? "Drag your thumb on the joystick." : "Use WASD or the arrow keys.",
				TutorialStep.Refuel => "Hit the target to refill fuel and get bonus points.",
				TutorialStep.ToughBuilding => (touch ? "Hold BOOST" : "Hold SHIFT") + " as you crash to avoid damage.",
				TutorialStep.Avoid => "Avoid red buildings and dodge the birds.",
				TutorialStep.HealthPickup => "Uh-oh, you're low on health. Grab the pickup!",
				TutorialStep.HealBuilding => "Green buildings heal you more.",
				TutorialStep.Coins => "Pick up the coins.",
				TutorialStep.Combo => "Crash without missing to get a score multiplier.",
				_ => string.Empty
			};
		}

		/// <summary>Tutorial end popup.</summary>
		public const string TutorialDoneLine = "You can revisit it anytime from HOW TO PLAY.";

		public const string TutorialTauntDoneLine = "Finally... Now don't hesitate to ask for help again. You know where to find it...";

		/// <summary><see cref="TutorialStepHint"/> for a player who skipped the tutorial or is watching it again.</summary>
		public static string TutorialTauntHint(TutorialStep step, bool touch)
		{
			return step switch
			{
				TutorialStep.Steer => (touch ? "The joystick moves" : "WASD or the arrows move") + " the plane. Shocking, we know.",
				TutorialStep.Refuel => "Hit the bullseye, HAWKEYE!! You get fuel and a bonus.",
				TutorialStep.ToughBuilding => "Holding " + (touch ? "BOOST" : "SHIFT") + " gives you momentum to fly through them.",
				TutorialStep.Avoid => "RED = DANGER... Genius. And we don't want bird strikes.",
				TutorialStep.HealthPickup => "That green thingy is a health pickup. It heals you.",
				TutorialStep.HealBuilding => "Green building = good... Green means heal... bub.",
				TutorialStep.Coins => "Do I even need to tell you this? Ughhh...",
				TutorialStep.Combo => "You understand what a score multiplier is, right??",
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
				TutorialStep.Combo => "CONSECUTIVE CRASHES GIVE YOU A SCORE MULTIPLIER",
				_ => string.Empty
			};
		}
	}
}
