namespace Opoint8182.UI
{
	/// <summary>
	/// Game Over values whose real systems arrive in later milestones (UI shell only, see the UI scope rule in plan.md).
	/// One place so the placeholders are easy to find and replace. Shown on every run until then: they are not real.
	/// </summary>
	public static class GameOverPlaceholderData
	{
		/// <summary>DISTANCE chip. Real value: "Player profile and run stats".</summary>
		public const string Distance = "2.4 km";

		/// <summary>FLATTENED chip (buildings destroyed). Real value: "Player profile and run stats".</summary>
		public const string Flattened = "38";

		/// <summary>BEST COMBO chip (longest combo streak this run, in buildings). Real since Player profile and run stats Pass 2; gallery / sample fallback only.</summary>
		public const int BestCombo = 7;

		/// <summary>PERFECT STREAK chip (most perfect crashes in a row this run). Real in play; gallery / sample fallback only.</summary>
		public const int PerfectStreak = 3;

		/// <summary>EARNED chip amount (the run's coins). Real in play since the Coin economy milestone; gallery / sample fallback only.</summary>
		public const int Earned = 286;

		/// <summary>Gallery only: the YOUR BEST chip value (S05 b). Real value: "Player profile and run stats".</summary>
		public const string SampleBest = "184,920";

		/// <summary>Gallery only: places gained shown next to the up arrow ("38"). The score service reports no such number, so play shows the arrow alone.</summary>
		public const int SampleRankDelta = 38;

		/// <summary>Gallery only: gap shown beside UNRANKED (a run that did not place).</summary>
		public const string SampleGapStatus = "143,690 TO TOP 500";

		/// <summary>Shown by the buttons whose flow does not exist yet (MAIN MENU, LEADERBOARD, SHARE).</summary>
		public const string ArrivesLaterMessage = "ARRIVES IN A LATER UPDATE";
	}
}
