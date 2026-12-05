using System;
using Opoint8182.Daily;
using UnityEngine;

namespace Opoint8182.UI
{
	/// <summary>
	/// The menu's wording for the daily counters (<see cref="Opoint8182.Daily.DailyPlay"/>). Pure functions so the copy can be
	/// checked without a UI. Neutral by rule: no urgency, no minutes in a reset time (design-doc UX rules).
	/// </summary>
	public static class DailyPlayText
	{
		/// <summary>"3 ATTEMPTS LEFT TODAY", "1 ATTEMPT LEFT TODAY".</summary>
		public static string AttemptsLeft(int left)
		{
			return left == 1 ? "1 ATTEMPT LEFT TODAY" : $"{left} ATTEMPTS LEFT TODAY";
		}

		/// <summary>"2/3".</summary>
		public static string AttemptsCount(int left, int max) => $"{left}/{max}";

		/// <summary>The count while the server has not answered: "-/3".</summary>
		public static string AttemptsUnknown(int max) => $"-/{max}";

		/// <summary>The competitive PLAY sub-label while the server cannot be reached (neutral, no red).</summary>
		public const string ServerUnreachable = "CAN'T REACH THE SERVER";

		/// <summary>The competitive PLAY sub-label while the attempts are being fetched.</summary>
		public const string Checking = "CHECKING";

		/// <summary>The PLAY sub-label while a run is being started.</summary>
		public const string Starting = "STARTING";

		/// <summary>What a refused start says, from the result of <see cref="Opoint8182.Daily.DailyPlay.BeginRunAsync"/> (whole hours, never minutes).</summary>
		public static string StartRefusedLine(BeginRunResult result, RunMode mode)
		{
			switch (result)
			{
				case BeginRunResult.ServerUnavailable: return ServerUnreachable;
				case BeginRunResult.NoAttemptsLeft: return NewAttemptsIn(DailyPlay.NextResetUtc, DailyPlay.Clock.UtcNow);
				case BeginRunResult.NoPracticeTimeLeft: return PracticeReturnsIn(DailyPlay.NextResetUtc, DailyPlay.Clock.UtcNow);
				default: return string.Empty;
			}
		}

		/// <summary>The attempt-confirm popup body.</summary>
		public static string ConfirmBody(int left, int max)
		{
			return $"This run counts toward this week's leaderboard. You have {left} of {max} attempts left today.";
		}

		/// <summary>"28:14" from seconds (rounded down).</summary>
		public static string PracticeClock(float seconds)
		{
			var total = Mathf.Max(0, Mathf.FloorToInt(seconds));
			return $"{total / 60}:{total % 60:00}";
		}

		/// <summary>"28:14 LEFT TODAY".</summary>
		public static string PracticeLeft(float seconds) => $"{PracticeClock(seconds)} LEFT TODAY";

		/// <summary>Whole hours until the reset, at least 1 ("7h"); never minutes.</summary>
		public static string ResetHours(DateTime nextResetUtc, DateTime utcNow)
		{
			var hours = Math.Max(1, (int)Math.Ceiling((nextResetUtc - utcNow).TotalHours));
			return $"{hours}h";
		}

		/// <summary>The attempts chip, tapped: "2 OF 3 ATTEMPTS LEFT TODAY · RESETS IN 7h".</summary>
		public static string AttemptsInfo(int left, int max, DateTime nextResetUtc, DateTime utcNow)
		{
			return left > 0
				? $"{left} OF {max} ATTEMPTS LEFT TODAY · RESETS IN {ResetHours(nextResetUtc, utcNow)}"
				: $"NO ATTEMPTS LEFT TODAY · {NewAttemptsIn(nextResetUtc, utcNow)}";
		}

		/// <summary>The practice clock chip, tapped: "28 MINUTES OF PRACTICE LEFT TODAY · RESETS IN 7h" (whole minutes, rounded down).</summary>
		public static string PracticeInfo(float seconds, DateTime nextResetUtc, DateTime utcNow)
		{
			if (seconds <= 0f) return $"NO PRACTICE TIME LEFT TODAY · RETURNS IN {ResetHours(nextResetUtc, utcNow)}";

			var minutes = Mathf.FloorToInt(seconds / 60f);
			var amount = minutes < 1 ? "UNDER 1 MINUTE" : minutes == 1 ? "1 MINUTE" : $"{minutes} MINUTES";
			return $"{amount} OF PRACTICE LEFT TODAY · RESETS IN {ResetHours(nextResetUtc, utcNow)}";
		}

		/// <summary>Pause popup mode line: "COMPETITIVE · ATTEMPT 2/3".</summary>
		public static string PauseModeLine(int attemptNumber, int max) => $"COMPETITIVE · ATTEMPT {attemptNumber}/{max}";

		/// <summary>Pause popup warning under the buttons.</summary>
		public static string PauseQuitNote(int attemptNumber, int max) => $"Quitting still burns attempt {attemptNumber} of {max}.";

		/// <summary>The restart confirm body: the current attempt is given up, the next one is used.</summary>
		public static string RestartBody(int nextAttemptNumber, int max)
		{
			return $"This attempt is lost without submitting your score. The new run uses attempt {nextAttemptNumber} of {max}.";
		}

		/// <summary>What a refused restart or RETRY says: when the daily limit for that mode comes back (whole hours).</summary>
		public static string RefusedLine(RunMode mode)
		{
			var nextReset = DailyPlay.NextResetUtc;
			var now = DailyPlay.Clock.UtcNow;
			return mode == RunMode.Practice ? PracticeReturnsIn(nextReset, now) : NewAttemptsIn(nextReset, now);
		}

		/// <summary>Game Over, under RETRY: "2 attempts left today", "1 attempt left today".</summary>
		public static string RetryNote(int left) => left == 1 ? "1 attempt left today" : $"{left} attempts left today";

		/// <summary>Game Over, under LEADERBOARD once the last attempt is used: "new attempts in 7h".</summary>
		public static string NewAttemptsNote(DateTime nextResetUtc, DateTime utcNow) => $"new attempts in {ResetHours(nextResetUtc, utcNow)}";

		/// <summary>Game Over, under RETRY in a practice run with time left: "28:14 left today".</summary>
		public static string PracticeLeftNote(float seconds) => $"{PracticeClock(seconds)} left today";

		/// <summary>Game Over, under a greyed RETRY in a practice run: "practice returns in 7h".</summary>
		public static string PracticeReturnsNote(DateTime nextResetUtc, DateTime utcNow) => $"practice returns in {ResetHours(nextResetUtc, utcNow)}";

		/// <summary>
		/// Status after the rank chip's divider. The weekly rank is never locked (others can pass it until Monday), so it only
		/// says how many attempts remain today.
		/// </summary>
		public static string RankStatus(int attemptsLeft) => attemptsLeft > 0 ? $"THIS WEEK · {attemptsLeft} LEFT TODAY" : "THIS WEEK · DONE TODAY";

		/// <summary>The PLAY sub-label with no attempts left.</summary>
		public static string NewAttemptsIn(DateTime nextResetUtc, DateTime utcNow) => $"NEW ATTEMPTS IN {ResetHours(nextResetUtc, utcNow)}";

		/// <summary>The PLAY sub-label with no practice time left.</summary>
		public static string PracticeReturnsIn(DateTime nextResetUtc, DateTime utcNow) => $"PRACTICE RETURNS IN {ResetHours(nextResetUtc, utcNow)}";
	}
}
