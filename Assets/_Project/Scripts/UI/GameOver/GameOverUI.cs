using System.Collections.Generic;
using Alchemy.Inspector;
using Opoint8182.Badges;
using Opoint8182.Bootstrap;
using Opoint8182.Daily;
using Opoint8182.Game;
using Opoint8182.Leaderboard;
using Opoint8182.Score;
using Opoint8182.Share;
using Opoint8182.Stats;
using PrimeTween;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Opoint8182.UI
{
	/// <summary>
	/// Presenter for the Game Over screen: shows it when the run ends (with the real end cause and score), submits the
	/// score to the leaderboard and reports the rank, and handles the buttons. Layout and styling live in
	/// <see cref="GameOverView"/> / <c>GameOver.uxml</c>.
	/// </summary>
	public class GameOverUI : GameOverHost
	{
		[Title("References")]
		[FoldoutGroup("References")] [SerializeField] private ScoreSystem m_scoreSystem;

		[Title("Tunables")]
		// How long the run-end blast has the screen to itself before the panel covers it.
		[FoldoutGroup("Tunables")] [SerializeField] [Min(0f)] private float m_blastDelaySeconds = 1f;

		private const string k_UnavailableText = "Leaderboard unavailable";
		private const string k_SubmitFailedText = "Couldn't submit score";
		private const string k_NotAcceptedText = "Score not accepted";
		private const float k_BadgeToastDelaySeconds = 0.6f;
		private const long k_BadgeToastLongMs = 4000;

		private GameManager m_gameManager;
		private int m_submitToken;
		private int m_lastScore;
		private GameOverRow m_row;
		private bool m_retrying;
		private Tween m_presentDelay;
		private Tween m_toastDelay;
		private string m_badgeToast;
		private long m_badgeToastMs;

		// What the share card needs about the run that just ended (set at run end, the rank once the submit answers).
		private RunEndCause m_lastCause;
		private int m_lastRank;
		private int m_bestBefore;
		private bool m_lastNewBest;
		private bool m_lastPractice;
		private RunStats m_lastRun;

		protected override void OnEnable()
		{
			base.OnEnable();

			// The HUD object (this object's parent) gets SetActive(false)/(true) across the Bootstrap menu <-> play
			// transition, which re-fires OnEnable/OnDisable on every toggle but only ever fires Start() once. Subscribing
			// here too (once m_gameManager is cached, see Start() below) is what makes the second and later re-enables
			// still receive RunEnded; Start() alone missed a real bug where the menu round-trip silently dropped the
			// subscription and Game Over never showed.
			if (m_gameManager != null) m_gameManager.RunEnded += HandleRunEnded;
		}

		private void Start()
		{
			// Unity only guarantees every object's Awake() runs before any object's Start(), NOT before every other
			// object's OnEnable(). GenericSingleton<T> sets its instance in Awake, so subscribing from OnEnable risked
			// running before GameManager's own Awake and silently never subscribing. TryGetInstance() (not Instance) so a
			// missing GameManager fails quietly instead of auto-instantiating a stand-in that never receives RunEnded.
			m_gameManager = GameManager.TryGetInstance();
			if (m_gameManager != null) m_gameManager.RunEnded += HandleRunEnded;
		}

		protected override void OnDisable()
		{
			if (m_gameManager != null) m_gameManager.RunEnded -= HandleRunEnded;
			// The scene can go away during the blast or badge toast delay; a delay left running would report an error.
			m_presentDelay.Stop();
			m_toastDelay.Stop();
			base.OnDisable();
		}

		protected override void OnViewReady(GameOverView view)
		{
			view.SetNewBest(false);
			view.SetStats(GameOverPlaceholderData.Distance, GameOverPlaceholderData.Flattened, 0, 0, 0);
			view.ApplyAttemptState(GameOverAttemptState.Competitive);

			view.ActionClicked += HandleActionClicked;
			view.RankRetryClicked += HandleRankRetryClicked;
			view.RankClicked += OpenLeaderboard;
			view.EntryFinished += ShowPendingBadgeToast;
		}

		private void HandleRunEnded(RunEndCause cause)
		{
			// The run's score is the final one (crash score plus the end-of-run bonus), as recorded; the HUD's crash score is the
			// fallback for a scene without a GameManager.
			m_lastRun = m_gameManager != null ? m_gameManager.LastRun : default;
			var score = 0;
			if (m_gameManager != null) score = m_lastRun.Score;
			else if (m_scoreSystem != null) score = m_scoreSystem.CurrentScore;
			m_lastScore = score;
			m_lastCause = cause;
			m_lastPractice = m_gameManager != null && m_gameManager.IsPracticeRun;

			// NEW BEST! when a competitive run beats the player's best: the larger of the stored all-time best (read before the submit
			// updates it) and the local high score as it stood before this run (the run itself is already recorded). Otherwise YOUR
			// BEST with that best. A practice run reaches no board, so it never counts as a new best.
			m_bestBefore = PlayerBest.Of(m_gameManager != null ? m_gameManager.PreviousHighScore : 0);
			m_lastNewBest = !m_lastPractice && score > m_bestBefore;

			// Attempts are spent at run start, so what is left now is what the row and the rank status report.
			m_row = GameOverRow.Derive(DailyPlay.Mode, m_gameManager != null && m_gameManager.IsPracticeRun, DailyPlay.AttemptsLeft,
				DailyPlay.PracticeRemainingSeconds, DailyPlay.NextResetUtc, DailyPlay.Clock.UtcNow);

			// Everything about the run is read above, at the moment it ended; only the showing waits for the blast.
			if (HasBlast(cause) && m_blastDelaySeconds > 0f)
			{
				m_presentDelay = Tween.Delay(this, m_blastDelaySeconds, target => target.PresentResult(), useUnscaledTime: true);
				return;
			}

			PresentResult();
		}

		// The endings that stop the plane. Flying too high or out of bounds just flies off, with nothing to wait for.
		private static bool HasBlast(RunEndCause cause) =>
			cause == RunEndCause.OutOfFuel || cause == RunEndCause.Wrecked || cause == RunEndCause.HitTheDeck;

		private void PresentResult()
		{
			if (View != null)
			{
				View.ApplyAttemptState(m_row);
				View.SetStats(RunStatsFormat.Distance(m_lastRun.DistanceMeters), RunStatsFormat.Count(m_lastRun.BuildingsDestroyed),
					m_lastRun.Coins, m_lastRun.BestCombo, m_lastRun.BestPerfectStreak);
				View.SetCause(m_lastCause);
				View.SetScore(m_lastScore);
				View.SetNewBest(m_lastNewBest);
				View.SetYourBest(!m_lastNewBest && m_bestBefore > 0 ? m_bestBefore.ToString("N0") : null);
				AnnounceBadges();
				View.Show();
			}

			SubmitAndShowRank(m_lastScore);
		}

		// A neutral toast for the badges this run earned, held until the entry animation has finished or been skipped. One toast,
		// however many: see BadgeToastText.
		private void AnnounceBadges()
		{
			m_badgeToast = null;
			if (m_gameManager == null || m_gameManager.LastUnlocks.Count == 0) return;

			m_badgeToast = BadgeToastText(m_gameManager.LastUnlocks, out var badgeCount);
			m_badgeToastMs = badgeCount > 1 ? k_BadgeToastLongMs : UiToast.DEFAULT_DURATION_MS;
		}

		private void ShowPendingBadgeToast()
		{
			if (m_badgeToast == null) return;

			var text = m_badgeToast;
			var duration = m_badgeToastMs;
			m_badgeToast = null;
			m_toastDelay = Tween.Delay(this, k_BadgeToastDelaySeconds, target => target.View?.ShowToast(text, duration), useUnscaledTime: true);
		}

		/// <summary>
		/// The toast line for a run's unlocks. A badge that gained several tiers at once counts once, at its best tier. One badge reads
		/// "BADGE UNLOCKED · DEMO CREW TIER 3", two name both, more name the first two and add "+N MORE" (the Profile has the rest).
		/// </summary>
		public static string BadgeToastText(IReadOnlyList<BadgeUnlock> unlocks, out int badgeCount)
		{
			var names = new List<string>();
			var best = new Dictionary<string, int>();
			var order = new List<BadgeDefinition>();
			foreach (var unlock in unlocks)
			{
				if (!best.TryGetValue(unlock.Badge.Id, out var tier))
				{
					order.Add(unlock.Badge);
					best[unlock.Badge.Id] = unlock.Tier;
				}
				else if (unlock.Tier < tier)
				{
					best[unlock.Badge.Id] = unlock.Tier;
				}
			}

			foreach (var badge in order)
			{
				names.Add(badge.Hidden ? badge.SingleLineTitle : $"{badge.SingleLineTitle} TIER {best[badge.Id]}");
			}

			badgeCount = names.Count;
			if (names.Count == 0) return string.Empty;
			if (names.Count == 1) return "BADGE UNLOCKED · " + names[0];
			if (names.Count == 2) return "BADGES UNLOCKED · " + names[0] + ", " + names[1];
			return "BADGES UNLOCKED · " + names[0] + ", " + names[1] + " +" + (names.Count - 2) + " MORE";
		}

		private void HandleRankRetryClicked()
		{
			SubmitAndShowRank(m_lastScore, true);
		}

		// asked: the player tapped the chip's RETRY, so the RANKING state stays up for the minimum network wait (backlog #35).
		private async void SubmitAndShowRank(int score, bool asked = false)
		{
			// Each run end (or retry) bumps the token so a result that lands after a newer attempt (or after the scene
			// reloaded under it) is dropped instead of overwriting the chip.
			var token = ++m_submitToken;
			m_lastRank = 0;
			View?.HideRank();

			if (score <= 0) return;

			// A practice run never reaches a board and has no rank to show (IsPracticeRun follows the run's DailyPlay mode).
			if (m_gameManager != null && m_gameManager.IsPracticeRun) return;

			var service = LeaderboardService.TryGetInstance();
			if (service == null)
			{
				View?.ShowRankMessage(k_UnavailableText, false);
				return;
			}

			// RANKING skeleton: the chip holds this state until the server answers; the buttons never wait for it.
			View?.ShowRanking();
			var wait = NetworkWait.Begin();
			var result = await service.SubmitScoreAsync(score);
			if (asked) await wait.HoldAsync();
			if (this == null || token != m_submitToken || View == null) return;

			// Retry is only offered when it can help: the server refusing the score for good, or there being no ticket to send it with
			// (a game scene opened on its own), cannot be fixed by sending it again.
			if (!result.Success)
			{
				switch (result.Failure)
				{
					case SubmitFailure.NotAccepted:
						View.ShowRankMessage(k_NotAcceptedText, false);
						break;
					case SubmitFailure.Unavailable:
						View.ShowRankMessage(k_UnavailableText, false);
						break;
					default:
						View.ShowRankMessage(k_SubmitFailedText, true);
						break;
				}

				return;
			}

			// A run that did not beat the weekly best was not sent: it shows the last known weekly rank, or nothing when
			// there is none (a cleared device).
			if (result.Skipped && result.Rank <= 0)
			{
				View.HideRank();
				return;
			}

			m_lastRank = result.Rank;

			// The chip starts as just the number. A better rank counts down to it, then the chip widens to bring in the
			// arrow (no place count, the service does not report one) and the attempts status ("THIS WEEK · 2 LEFT TODAY");
			// same or worse: the rank alone (no red, no loss framing).
			View.ShowRankResult(result.Rank, result.Trend == RankTrend.Up, 0, GameOverView.DefaultRankCaption, m_row.RankStatus, RankChipStyle.Amber, true);
		}

		// RETRY reloads the scene; MAIN MENU reloads it into the menu. PRACTICE starts a practice run, LEADERBOARD (and the rank chip) reload into the menu on the leaderboard screen; SHARE shares the run as an image.
		private void HandleActionClicked(GameOverAction action)
		{
			if (action == GameOverAction.Share)
			{
				ShareRun();
				return;
			}

			if (action == GameOverAction.Retry)
			{
				if (m_gameManager == null) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
				else Retry();
				return;
			}

			// PRACTICE starts a practice run at once, no confirm; refused (the day's practice time is gone) it says when that returns.
			if (action == GameOverAction.Practice && m_gameManager != null)
			{
				if (!m_gameManager.StartPracticeRun()) View?.ShowToast(DailyPlayText.RefusedLine(RunMode.Practice));
				return;
			}

			// Without a Bootstrap loader (the game scene opened on its own) there is no menu: fall through to the toast.
			if (BootstrapLoader.Instance != null)
			{
				if (action == GameOverAction.MainMenu)
				{
					BootstrapLoader.Instance.ReturnToMenu();
					return;
				}

				if (action == GameOverAction.Leaderboard)
				{
					OpenLeaderboard();
					return;
				}
			}

			ShowArrivesLaterToast();
		}

		// SHARE: the Game Over screen as an image (the run's score, cause, rank chip with the player's name, NEW BEST! / YOUR BEST), only on this tap.
		// A second tap while one runs is ignored; a failure says so neutrally.
		private async void ShareRun()
		{
			var card = ShareCardData.ForRun(m_lastScore, m_lastCause, m_lastPractice, m_lastRank, m_lastNewBest, m_bestBefore, null, m_lastRun);
			var result = await ShareService.ShareAsync(card);
			var message = ShareService.ToastFor(result);
			if (message != null && this != null && View != null) View.ShowToast(message);
		}

		// A competitive RETRY spends the next attempt on the server (so it takes a moment; taps are ignored meanwhile), a practice one
		// needs practice time; refused or unreachable, nothing is spent or reloaded and a neutral line says why.
		private async void Retry()
		{
			if (m_retrying) return;

			m_retrying = true;
			try
			{
				var mode = DailyPlay.Mode;

				// A competitive RETRY waits for the server, and the button says so.
				if (mode == RunMode.Competitive) View?.SetPrimaryBusy(true);

				var wait = NetworkWait.Begin();
				var result = await m_gameManager.RestartRunAsync();
				if (result == BeginRunResult.Started) return;

				if (mode == RunMode.Competitive) await wait.HoldAsync();
				if (this == null || View == null) return;

				View.SetPrimaryBusy(false);
				View.ShowToast(DailyPlayText.StartRefusedLine(result, mode));
			}
			finally
			{
				m_retrying = false;
			}
		}

		// The leaderboard screen lives in the menu scene: go back to the menu and land on it.
		private void OpenLeaderboard()
		{
			if (BootstrapLoader.Instance != null) BootstrapLoader.Instance.ReturnToLeaderboard();
			else ShowArrivesLaterToast();
		}

		private void ShowArrivesLaterToast()
		{
			View?.ShowToast(GameOverPlaceholderData.ArrivesLaterMessage);
		}
	}
}
