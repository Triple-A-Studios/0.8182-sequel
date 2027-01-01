using System;

namespace Opoint8182.Tutorial
{
	/// <summary>What the guide UI needs to know from the tutorial, as a static bus like <c>CombatEvents</c>.</summary>
	public static class TutorialEvents
	{
		/// <summary>A lesson started; <c>true</c> when the same one is being repeated after a miss, then the run's misses so far.</summary>
		public static event Action<TutorialStep, bool, int> StepStarted;

		/// <summary>The game is moving again after standing still behind a lesson's panel.</summary>
		public static event Action BriefingEnded;

		/// <summary>Every lesson is done.</summary>
		public static event Action Finished;

		/// <summary>True while a lesson is bringing health down to set itself up: nothing hit the plane, so the HUD shows no damage.</summary>
		public static bool IsSettingUp { get; set; }

		public static void RaiseStepStarted(TutorialStep step, bool isRetry, int misses) => StepStarted?.Invoke(step, isRetry, misses);
		public static void RaiseBriefingEnded() => BriefingEnded?.Invoke();
		public static void RaiseFinished() => Finished?.Invoke();
	}
}
