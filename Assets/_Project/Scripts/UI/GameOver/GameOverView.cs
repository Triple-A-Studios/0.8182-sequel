using System;
using Opoint8182.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Opoint8182.UI
{
	/// <summary>How the rank chip is dressed: amber (a rank in play) or plain (unranked, messages).</summary>
	public enum RankChipStyle
	{
		Amber,
		Neutral
	}

	/// <summary>What a Game Over button does. The view only reports which one was tapped; the presenter decides what it means.</summary>
	public enum GameOverAction
	{
		Retry,
		MainMenu,
		Leaderboard,
		Practice,
		Share
	}

	/// <summary>
	/// The attempt-driven variants of the button row (mockup S05, reworked in Daily play structure Pass 6: no BANK IT or
	/// RETRY NOW, see design-doc). <see cref="GameOverRow"/> picks one from the real attempts data.
	/// </summary>
	public enum GameOverAttemptState
	{
		/// <summary>Attempts left (or a standalone scene): RETRY is primary.</summary>
		Competitive,

		/// <summary>The last attempt is used: LEADERBOARD is primary, PRACTICE is the second secondary.</summary>
		FinalAttempt,

		/// <summary>Practice: the attempt row is dropped and SHARE keeps a "practice" tag.</summary>
		Practice
	}

	/// <summary>
	/// Pure UI for the Game Over screen (mockup S05): takes plain values through setters and knows nothing about the
	/// game systems, so the same view runs in play (driven by <see cref="GameOverUI"/>) and in the GameOverGallery
	/// (driven by <see cref="GameOverStateDriver"/>).
	/// </summary>
	public class GameOverView
	{
		public const string DefaultRankCaption = "RANK";

		private const long k_SkeletonPulseMs = 520;
		private const long k_CascadeTickMs = 16;
		private const string k_RankNeutralClass = "go-rank-chip--neutral";
		private const string k_RankWordClass = "go-rank-value--word";
		private const string k_SkeletonDimClass = "go-rank-skeleton--dim";
		private const string k_PrimaryLongClass = "go-primary--long";
		// The stat chips in screen order; the last two are also the end-of-run bonus that is added to the score.
		private const int k_StatChipCount = 5;
		private const int k_EarnedChip = 2;
		private const int k_ComboChip = 3;
		private const int k_PerfectChip = 4;

		// Cascade timeline in seconds: the score slams in and counts up the crash score, then the stat chips pop one by one,
		// BEST COMBO and PERFECT STREAK each sending a "+N" to the score. The rank chip fades up once the final total is shown;
		// the buttons rise early on their own schedule and never wait for any of it.
		private const float k_HeadDelay = 0f;
		private const float k_HeadDuration = 0.2f;
		private const float k_ScoreDelay = 0.05f;
		private const float k_ScoreDuration = 0.25f;
		private const float k_ScoreFromScale = 1.3f;
		private const float k_ScoreCountDuration = 0.75f;
		private const float k_StatsDelay = 0.75f;
		private const float k_StatsStagger = 0.18f;
		private const float k_StatDuration = 0.22f;
		private const float k_EarnedCountDuration = 0.4f;
		// A bonus chip: it pops, its "+N" leaves after the launch delay, flies, and the score counts it as it lands.
		private const float k_BonusLaunch = 0.18f;
		private const float k_BonusFlight = 0.4f;
		private const float k_BonusCount = 0.2f;
		private const float k_BonusBeat = 0.8f;
		private const float k_BonusPunchDuration = 0.25f;
		private const float k_BonusPunchScale = 0.08f;
		private const float k_RankDuration = 0.3f;
		private const float k_RankRise = 24f;
		private const float k_ActionsDelay = 0.6f;
		private const float k_ActionsDuration = 0.35f;
		private const float k_ActionsRise = 150f;

		// After the cascade: the NEW BEST! sticker slams in once the rank has settled (or after a wait), and the rank chip
		// counts down to the player's rank, holds briefly, then widens to show the caption, arrow and status.
		private const float k_SlamDuration = 0.2f;
		private const float k_SlamFromScale = 2.4f;
		private const float k_SlamMaxWait = 2.5f;
		private const float k_RankCountDuration = 1.0f;
		private const float k_RankHoldDuration = 0.12f;
		private const float k_RankRevealDuration = 0.38f;

		private readonly Label m_title;
		private readonly VisualElement m_cause;
		private readonly Label m_causeLabel;
		private readonly Label m_score;
		private readonly VisualElement m_newBest;
		private readonly VisualElement m_yourBest;
		private readonly Label m_yourBestValue;
		private readonly VisualElement[] m_statChips = new VisualElement[k_StatChipCount];
		private readonly Label m_distance;
		private readonly Label m_flattened;
		private readonly Label m_combo;
		private readonly Label m_earned;
		private readonly Label m_perfectStreak;
		private readonly Label m_bonus;
		private readonly VisualElement m_rankChip;
		private readonly VisualElement m_rankLead;
		private readonly VisualElement m_rankTail;
		private readonly Label m_rankCaption;
		private readonly Label m_rankValue;
		private readonly VisualElement m_rankDelta;
		private readonly Label m_rankDeltaText;
		private readonly VisualElement m_rankSeparator;
		private readonly Label m_rankStatus;
		private readonly VisualElement m_rankSkeleton;
		private readonly Label m_rankMessage;
		private readonly LipButton m_rankRetry;
		private readonly IVisualElementScheduledItem m_skeletonPulse;
		private readonly IVisualElementScheduledItem m_rankAnim;
		private readonly VisualElement m_actions;
		private readonly LipButton m_primary;
		private readonly Label m_primaryNote;
		private readonly Shimmer m_primaryShimmer;
		private readonly LipButton m_secondaryA;
		private readonly LipButton m_secondaryB;
		private readonly Label m_shareTag;
		private readonly UiToast m_toast;
		private readonly IVisualElementScheduledItem m_cascade;

		private GameOverAction m_primaryAction = GameOverAction.Retry;
		private GameOverAction m_secondaryAAction = GameOverAction.MainMenu;
		private GameOverAction m_secondaryBAction = GameOverAction.Leaderboard;
		private int m_earnedTarget;
		private int m_scoreTarget;
		private int m_comboBonus;
		private int m_perfectBonus;
		private bool m_cascadeActive;
		private float m_cascadeStart;
		private float m_cascadeTime;
		// Set from the run's values when the cascade starts: a bonus of 0 takes no counting time.
		private float m_comboStart;
		private float m_perfectStart;
		private float m_totalShownAt;
		private float m_cascadeTotal;
		private bool m_swallowClick;
		private int m_skipPointer = PointerId.invalidPointerId;
		private float m_slamStart = float.NaN;
		private bool m_newBestShown;

		private enum RankPhase
		{
			None,
			Waiting,
			Counting,
			Hold,
			Revealing
		}

		private RankPhase m_rankPhase;
		private bool m_rankCountsDown;
		private float m_rankPhaseStart;
		private int m_rankCountFrom;
		private int m_rankCountTo;
		private float m_rankLeadTarget;
		private float m_rankTailTarget;

		public VisualElement Root { get; }

		public bool IsVisible => Root.resolvedStyle.display == DisplayStyle.Flex;

		/// <summary>A button in the row was tapped.</summary>
		public event Action<GameOverAction> ActionClicked;

		/// <summary>The rank chip itself was tapped (opens the leaderboard at the player's row once that screen exists).</summary>
		public event Action RankClicked;

		/// <summary>The rank chip's own retry (a failed score submit): send the score again.</summary>
		public event Action RankRetryClicked;

		/// <summary>The entry animation ran to its end or was skipped with a tap; once per animated <see cref="Show"/>.</summary>
		public event Action EntryFinished;

		/// <param name="applySafeArea">False for the share card, which is rendered to a texture and must not inset by the device's notch.</param>
		public GameOverView(VisualElement root, bool applySafeArea = true)
		{
			Root = root;

			m_title = root.Q<Label>("go-title");
			m_cause = root.Q<VisualElement>("go-cause");
			m_causeLabel = root.Q<Label>("go-cause-label");
			m_score = root.Q<Label>("go-score");
			m_newBest = root.Q<VisualElement>("go-new-best");
			m_yourBest = root.Q<VisualElement>("go-your-best");
			m_yourBestValue = root.Q<Label>("go-best-value");
			m_distance = root.Q<Label>("go-stat-distance");
			m_flattened = root.Q<Label>("go-stat-flattened");
			m_combo = root.Q<Label>("go-stat-combo");
			m_earned = root.Q<Label>("go-stat-earned");
			m_perfectStreak = root.Q<Label>("go-stat-perfect");
			m_bonus = root.Q<Label>("go-bonus");
			m_rankChip = root.Q<VisualElement>("go-rank-chip");
			m_rankLead = root.Q<VisualElement>("go-rank-lead");
			m_rankTail = root.Q<VisualElement>("go-rank-tail");
			m_rankCaption = root.Q<Label>("go-rank-caption");
			m_rankValue = root.Q<Label>("go-rank-value");
			m_rankDelta = root.Q<VisualElement>("go-rank-delta");
			m_rankDeltaText = root.Q<Label>("go-rank-delta-text");
			m_rankSeparator = root.Q<VisualElement>("go-rank-sep");
			m_rankStatus = root.Q<Label>("go-rank-status");
			m_rankSkeleton = root.Q<VisualElement>("go-rank-skeleton");
			m_rankMessage = root.Q<Label>("go-rank-message");
			m_rankRetry = root.Q<LipButton>("go-rank-retry");
			m_actions = root.Q<VisualElement>("go-actions");
			m_primary = root.Q<LipButton>("go-primary");
			m_primaryNote = root.Q<Label>("go-primary-note");
			m_primaryShimmer = new Shimmer(m_primary);
			m_secondaryA = root.Q<LipButton>("go-secondary-a");
			m_secondaryB = root.Q<LipButton>("go-secondary-b");
			m_shareTag = root.Q<Label>("go-share-tag");
			m_toast = new UiToast(root, 24f);

			var chips = root.Query<VisualElement>(className: "go-stat").ToList();
			for (var i = 0; i < k_StatChipCount && i < chips.Count; i++) m_statChips[i] = chips[i];

			// No base padding: positions in GameOver.uss are measured from the screen edge like the mockup; the helper only adds device insets.
			if (applySafeArea) SafeAreaHelper.Apply(root.Q<VisualElement>("go-safe"), 0f);

			m_primary.clicked += () => ActionClicked?.Invoke(m_primaryAction);
			m_secondaryA.clicked += () => ActionClicked?.Invoke(m_secondaryAAction);
			m_secondaryB.clicked += () => ActionClicked?.Invoke(m_secondaryBAction);
			root.Q<LipButton>("go-share").clicked += () => ActionClicked?.Invoke(GameOverAction.Share);
			m_rankRetry.clicked += () => RankRetryClicked?.Invoke();
			m_rankChip.RegisterCallback<ClickEvent>(OnRankChipClicked);

			// Tap to skip: caught on the way down, before anything under the finger sees it.
			root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			root.RegisterCallback<ClickEvent>(OnClickAfterSkip, TrickleDown.TrickleDown);
			root.RegisterCallback<PointerUpEvent>(OnPointerLifted, TrickleDown.TrickleDown);
			root.RegisterCallback<PointerCancelEvent>(OnPointerCancelled, TrickleDown.TrickleDown);

			m_skeletonPulse = root.schedule.Execute(PulseSkeleton).Every(k_SkeletonPulseMs);
			m_skeletonPulse.Pause();

			m_rankAnim = root.schedule.Execute(TickRankAnimation).Every(k_CascadeTickMs);
			m_rankAnim.Pause();

			m_cascade = root.schedule.Execute(TickCascade).Every(k_CascadeTickMs);
			m_cascade.Pause();

			Hide();
			HideRank();
			ApplyAttemptState(GameOverAttemptState.Competitive);
		}

		/// <summary>Shows the screen and, unless <paramref name="animate"/> is false, plays the entry cascade.</summary>
		public void Show(bool animate = true)
		{
			Root.style.display = DisplayStyle.Flex;
			if (animate) PlayCascade();
			else StopCascade();
		}

		public void Hide()
		{
			m_skipPointer = PointerId.invalidPointerId;
			StopCascade();
			Root.style.display = DisplayStyle.None;
		}

		/// <summary>The cause chip under GAME OVER.</summary>
		public void SetCause(RunEndCause cause)
		{
			m_causeLabel.text = CauseText(cause);
		}

		public void SetScore(int score)
		{
			m_scoreTarget = score;
			m_score.text = score.ToString("N0");
		}

		/// <summary>NEW BEST! sticker beside the score.</summary>
		public void SetNewBest(bool show)
		{
			m_newBestShown = show;
			m_newBest.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
		}

		/// <summary>YOUR BEST chip beside the score (a run that did not beat it); null or empty hides it.</summary>
		public void SetYourBest(string value)
		{
			var has = !string.IsNullOrEmpty(value);
			m_yourBestValue.text = value;
			m_yourBest.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
		}

		/// <summary>
		/// The five stat chips. <paramref name="bestCombo"/> and <paramref name="perfectStreak"/> are also the end-of-run bonus
		/// already included in the score given to <see cref="SetScore"/>: the cascade counts up the rest first, then adds them.
		/// </summary>
		public void SetStats(string distance, string flattened, int earned, int bestCombo, int perfectStreak)
		{
			m_distance.text = distance;
			m_flattened.text = flattened;
			m_earnedTarget = earned;
			m_earned.text = EarnedText(earned);
			m_comboBonus = Mathf.Max(0, bestCombo);
			m_combo.text = RunStatsFormat.Count(m_comboBonus);
			m_perfectBonus = Mathf.Max(0, perfectStreak);
			m_perfectStreak.text = RunStatsFormat.Count(m_perfectBonus);
		}

		/// <summary>
		/// Jumps the entry animation to the finished screen: final score and chips, NEW BEST! in place, and the rank chip at
		/// its number without the count-down. A rank that arrives afterwards plays as usual.
		/// </summary>
		public void SkipEntry()
		{
			if (m_rankPhase != RankPhase.None) FinishRankAnimation();
			if (m_cascadeActive) FinishCascade();
		}

		/// <summary>A RETRY waiting for the server: the primary button reads STARTING and pulses until the answer.</summary>
		public void SetPrimaryBusy(bool busy)
		{
			m_primary.text = busy ? DailyPlayText.Starting : ActionText(m_primaryAction);
			m_primaryShimmer.Active = busy;
		}

		/// <summary>Dresses the button row from a derived <see cref="GameOverRow"/>.</summary>
		public void ApplyAttemptState(GameOverRow row) => ApplyAttemptState(row.State, row.Note, row.PrimaryEnabled, row.SecondaryBEnabled);

		/// <summary>
		/// Dresses the button row for an attempt state: which button is primary, the line under it, the two secondary
		/// buttons, the "practice" tag on SHARE, and whether the primary and the second secondary (PRACTICE on the final
		/// attempt) can be used.
		/// </summary>
		public void ApplyAttemptState(GameOverAttemptState state, string note = "", bool primaryEnabled = true, bool secondaryBEnabled = true)
		{
			switch (state)
			{
				case GameOverAttemptState.FinalAttempt:
					SetActions(GameOverAction.Leaderboard, note, GameOverAction.MainMenu, GameOverAction.Practice);
					break;
				default:
					SetActions(GameOverAction.Retry, note, GameOverAction.MainMenu, GameOverAction.Leaderboard);
					break;
			}

			m_shareTag.style.display = state == GameOverAttemptState.Practice ? DisplayStyle.Flex : DisplayStyle.None;
			m_primary.SetEnabled(primaryEnabled);
			m_secondaryB.SetEnabled(secondaryBEnabled);
		}

		/// <summary>Hides the whole rank chip (no score to rank).</summary>
		public void HideRank()
		{
			ResetRankChip();
			m_rankChip.style.display = DisplayStyle.None;
		}

		/// <summary>
		/// RANKING state: the same chip with pulsing grey bars while the submit is in flight. It never blocks the buttons,
		/// they are independent of it.
		/// </summary>
		public void ShowRanking()
		{
			ResetRankChip();
			m_rankChip.style.display = DisplayStyle.Flex;
			m_rankCaption.text = DefaultRankCaption;
			m_rankLead.style.display = DisplayStyle.Flex;
			m_rankSkeleton.style.display = DisplayStyle.Flex;
			m_rankSkeleton.RemoveFromClassList(k_SkeletonDimClass);
			m_skeletonPulse.Resume();
		}

		/// <summary>
		/// A rank: "#N", an up arrow image when it improved (with <paramref name="delta"/> places when known, 0 = arrow
		/// only), and an optional status after a divider. A worse or equal rank shows the number alone: no red, no down
		/// arrow (S05 note: a bad day must not read as a punishment).
		/// <para>With <paramref name="animate"/> the chip starts as just the number: an improved rank counts down from a
		/// larger number to <paramref name="rank"/>, then the chip widens to bring in the caption, arrow and status.</para>
		/// </summary>
		public void ShowRankResult(int rank, bool improved, int delta = 0, string caption = DefaultRankCaption, string status = "", RankChipStyle style = RankChipStyle.Amber, bool animate = false)
		{
			ResetRankChip();
			m_rankChip.style.display = DisplayStyle.Flex;
			ApplyRankStyle(style);

			m_rankCaption.text = caption;
			m_rankValue.text = $"#{rank:N0}";
			m_rankValue.style.display = DisplayStyle.Flex;

			if (improved)
			{
				m_rankDelta.style.display = DisplayStyle.Flex;
				m_rankDeltaText.text = delta > 0 ? delta.ToString("N0") : string.Empty;
				m_rankDeltaText.style.display = delta > 0 ? DisplayStyle.Flex : DisplayStyle.None;
			}

			ShowRankStatus(status);

			m_rankLead.style.display = DisplayStyle.Flex;
			m_rankTail.style.display = improved || !string.IsNullOrEmpty(status) ? DisplayStyle.Flex : DisplayStyle.None;
			if (animate) BeginRankAnimation(rank, improved);
		}

		/// <summary>"UNRANKED" with a status after a divider (the gap to the next threshold), in the plain style.</summary>
		public void ShowRankUnranked(string status, string caption = DefaultRankCaption)
		{
			ResetRankChip();
			m_rankChip.style.display = DisplayStyle.Flex;
			ApplyRankStyle(RankChipStyle.Neutral);

			m_rankCaption.text = caption;
			m_rankValue.text = "UNRANKED";
			m_rankValue.EnableInClassList(k_RankWordClass, true);
			m_rankValue.style.display = DisplayStyle.Flex;

			ShowRankStatus(status);
			m_rankLead.style.display = DisplayStyle.Flex;
			m_rankTail.style.display = DisplayStyle.Flex;
		}

		/// <summary>A message in the chip (submit failed, leaderboard unavailable), optionally with the chip's own RETRY.</summary>
		public void ShowRankMessage(string message, bool showRetry)
		{
			ResetRankChip();
			m_rankChip.style.display = DisplayStyle.Flex;
			ApplyRankStyle(RankChipStyle.Neutral);

			m_rankCaption.text = DefaultRankCaption;
			m_rankLead.style.display = DisplayStyle.Flex;
			m_rankMessage.text = message;
			m_rankMessage.style.display = DisplayStyle.Flex;
			m_rankRetry.style.display = showRetry ? DisplayStyle.Flex : DisplayStyle.None;
		}

		public void ShowToast(string message, long durationMs = UiToast.DEFAULT_DURATION_MS)
		{
			m_toast.Show(message, durationMs);
		}

		public static string CauseText(RunEndCause cause)
		{
			return cause switch
			{
				RunEndCause.OutOfFuel => "OUT OF FUEL",
				RunEndCause.Wrecked => "WRECKED",
				RunEndCause.FlewTooHigh => "FLEW TOO HIGH",
				RunEndCause.HitTheDeck => "HIT THE DECK",
				RunEndCause.OutOfBounds => "OUT OF BOUNDS",
				_ => string.Empty
			};
		}

		public static string ActionText(GameOverAction action)
		{
			return action switch
			{
				GameOverAction.Retry => "RETRY",
				GameOverAction.MainMenu => "MAIN MENU",
				GameOverAction.Leaderboard => "LEADERBOARD",
				GameOverAction.Practice => "PRACTICE",
				_ => string.Empty
			};
		}

		private void SetActions(GameOverAction primary, string note, GameOverAction secondaryA, GameOverAction secondaryB)
		{
			m_primaryAction = primary;
			m_secondaryAAction = secondaryA;
			m_secondaryBAction = secondaryB;

			m_primary.text = ActionText(primary);
			m_primary.EnableInClassList(k_PrimaryLongClass, primary == GameOverAction.Leaderboard);
			m_secondaryA.text = ActionText(secondaryA);
			m_secondaryB.text = ActionText(secondaryB);

			m_primaryNote.text = note;
			m_primaryNote.style.display = string.IsNullOrEmpty(note) ? DisplayStyle.None : DisplayStyle.Flex;
		}

		// Every state starts from a blank chip so a previous state's parts cannot leak into the next one.
		private void ResetRankChip()
		{
			m_skeletonPulse.Pause();
			m_rankAnim.Pause();
			m_rankPhase = RankPhase.None;
			m_rankLead.style.maxWidth = StyleKeyword.None;
			m_rankTail.style.maxWidth = StyleKeyword.None;
			m_rankLead.style.opacity = 1f;
			m_rankTail.style.opacity = 1f;
			m_rankLead.style.display = DisplayStyle.None;
			m_rankTail.style.display = DisplayStyle.None;
			m_rankChip.RemoveFromClassList(k_RankNeutralClass);
			m_rankValue.EnableInClassList(k_RankWordClass, false);

			m_rankValue.style.display = DisplayStyle.None;
			m_rankDelta.style.display = DisplayStyle.None;
			m_rankSeparator.style.display = DisplayStyle.None;
			m_rankStatus.style.display = DisplayStyle.None;
			m_rankSkeleton.style.display = DisplayStyle.None;
			m_rankMessage.style.display = DisplayStyle.None;
			m_rankRetry.style.display = DisplayStyle.None;
		}

		private void ApplyRankStyle(RankChipStyle style)
		{
			m_rankChip.EnableInClassList(k_RankNeutralClass, style == RankChipStyle.Neutral);
		}

		private void ShowRankStatus(string status)
		{
			var has = !string.IsNullOrEmpty(status);
			m_rankStatus.text = status;
			m_rankStatus.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
			m_rankSeparator.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
		}

		// The chip starts as just the number (lead and tail clipped to zero width). An improved rank counts down from an
		// arbitrary larger number, holds, then the lead / tail containers grow to their measured content width.
		private void BeginRankAnimation(int rank, bool count)
		{
			m_rankCountTo = rank;
			m_rankCountFrom = rank + Mathf.Clamp(rank * 2, 25, 400);
			// 1 px, not 0: a zero-width container makes UITK wrap its labels one character per line, which blew the
			// chip up to the height of the whole column. Invisible until the reveal starts.
			m_rankLead.style.maxWidth = 1f;
			m_rankTail.style.maxWidth = 1f;
			m_rankLead.style.opacity = 0f;
			m_rankTail.style.opacity = 0f;
			m_rankValue.text = $"#{(count ? m_rankCountFrom : rank):N0}";
			m_rankCountsDown = count;
			m_rankPhase = RankPhase.Waiting;
			m_rankPhaseStart = float.NaN;
			m_rankAnim.Resume();
		}

		private void TickRankAnimation()
		{
			var now = Time.unscaledTime;
			if (float.IsNaN(m_rankPhaseStart)) m_rankPhaseStart = now;
			var t = now - m_rankPhaseStart;

			switch (m_rankPhase)
			{
				case RankPhase.Waiting:
				{
					// Hold the count-down until the cascade has faded the chip in; otherwise the whole count-down runs
					// while the chip is still invisible and the player only ever sees the final number.
					var chipVisibleAt = m_totalShownAt + k_RankDuration;
					if (m_cascadeActive && (float.IsNaN(m_cascadeStart) || now - m_cascadeStart < chipVisibleAt)) break;

					m_rankPhase = m_rankCountsDown ? RankPhase.Counting : RankPhase.Hold;
					m_rankPhaseStart = now;
					break;
				}
				case RankPhase.Counting:
				{
					var p = Mathf.Clamp01(t / k_RankCountDuration);
					var value = Mathf.RoundToInt(Mathf.Lerp(m_rankCountFrom, m_rankCountTo, EaseOut(p)));
					m_rankValue.text = $"#{value:N0}";
					if (p >= 1f)
					{
						m_rankPhase = RankPhase.Hold;
						m_rankPhaseStart = now;
					}

					break;
				}
				case RankPhase.Hold:
				{
					if (t < k_RankHoldDuration) break;

					m_rankLeadTarget = ContentWidth(m_rankLead);
					m_rankTailTarget = ContentWidth(m_rankTail);
					m_rankLead.style.opacity = 1f;
					m_rankTail.style.opacity = 1f;
					m_rankPhase = RankPhase.Revealing;
					m_rankPhaseStart = now;
					break;
				}
				case RankPhase.Revealing:
				{
					var p = Mathf.Clamp01(t / k_RankRevealDuration);
					var ease = EaseOut(p);
					m_rankLead.style.maxWidth = Mathf.Lerp(0f, m_rankLeadTarget, ease);
					m_rankTail.style.maxWidth = Mathf.Lerp(0f, m_rankTailTarget, ease);
					if (p >= 1f)
					{
						m_rankLead.style.maxWidth = StyleKeyword.None;
						m_rankTail.style.maxWidth = StyleKeyword.None;
						m_rankPhase = RankPhase.None;
						m_rankAnim.Pause();
					}

					break;
				}
				default:
					m_rankAnim.Pause();
					break;
			}
		}

		// Natural width of a row of children (margins included). The container is clipped to 1 px while this runs, which
		// squeezes the labels' laid-out widths, so text is measured directly instead of read back from the layout: the
		// reveal then ends exactly at the width the chip settles on, with no jump when the clamp is removed.
		private static float ContentWidth(VisualElement container)
		{
			var width = 0f;
			foreach (var child in container.Children())
			{
				if (child.resolvedStyle.display == DisplayStyle.None) continue;
				width += NaturalWidth(child);
			}

			return width;
		}

		private static float NaturalWidth(VisualElement element)
		{
			float own;
			if (element is TextElement text)
			{
				// Over-estimating is safe (the container never grows past its content); under-estimating is the visible
				// jump when the clamp comes off, and the text measure does not fully include letter-spacing.
				var spacing = text.resolvedStyle.letterSpacing;
				if (float.IsNaN(spacing)) spacing = 0f;
				own = text.MeasureTextSize(text.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x
				      + spacing * text.text.Length + 2f;
			}
			else if (element.childCount > 0)
			{
				own = ContentWidth(element);
			}
			else
			{
				own = element.resolvedStyle.width;
				if (float.IsNaN(own)) own = 0f;
			}

			return own + element.resolvedStyle.marginLeft + element.resolvedStyle.marginRight;
		}

		// True once the rank chip has nothing left to do (no submit in flight, no count-down or widening running).
		private bool RankSettled()
		{
			return m_rankPhase == RankPhase.None && m_rankSkeleton.resolvedStyle.display != DisplayStyle.Flex;
		}

		private void PulseSkeleton()
		{
			m_rankSkeleton.ToggleInClassList(k_SkeletonDimClass);
		}

		// The retry button sits inside the chip, so its click bubbles here too; it must not count as a tap on the chip.
		private void OnRankChipClicked(ClickEvent evt)
		{
			if (evt.target is VisualElement target && (target == m_rankRetry || m_rankRetry.Contains(target))) return;
			RankClicked?.Invoke();
		}

		private static string EarnedText(int earned) => $"+{earned:N0}";

		// ---- Entry cascade -------------------------------------------------------------------------------------------
		// One scheduled item (created once, paused when idle) drives every piece from elapsed unscaled time: no per-piece
		// tweens or allocations, and the same code path for play and the gallery. Inline styles are cleared at the end so
		// the USS values apply again.

		// The clock starts on the first tick, not here: a long frame between the run ending and the first UI update (a
		// hitch, a hit-stop, a slow editor frame) would otherwise eat the animation and the screen would just appear.
		private void PlayCascade()
		{
			m_cascadeActive = true;
			m_cascadeStart = float.NaN;
			m_cascadeTime = 0f;
			m_slamStart = float.NaN;

			m_comboStart = k_StatsDelay + k_StatsStagger * k_ComboChip;
			m_perfectStart = m_comboStart + (m_comboBonus > 0 ? k_BonusBeat : k_StatsStagger);
			m_totalShownAt = m_perfectStart + (m_perfectBonus > 0 ? k_BonusBeat : k_StatDuration);
			m_cascadeTotal = Mathf.Max(m_totalShownAt + k_RankDuration, k_ActionsDelay + k_ActionsDuration);

			// The score counts up, so pin the label to the width of the final number: otherwise the centred text
			// shifts sideways every time it gains a digit.
			var finalWidth = m_score.MeasureTextSize(m_scoreTarget.ToString("N0"), 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
			m_score.style.width = Mathf.Ceil(finalWidth) + 3f;
			ApplyCascade(0f);
			m_cascade.Resume();
		}

		private void StopCascade()
		{
			m_cascadeActive = false;
			m_cascade.Pause();
			ClearCascadeStyles();
		}

		private void TickCascade()
		{
			var now = Time.unscaledTime;
			if (float.IsNaN(m_cascadeStart)) m_cascadeStart = now;

			var t = now - m_cascadeStart;
			m_cascadeTime = t;
			if (t < m_cascadeTotal)
			{
				ApplyCascade(t);
				return;
			}

			// The cascade is over. With nothing to slam in we are done; otherwise hold the finished pose until the rank
			// has settled (or a timeout), then slam NEW BEST! in beside the score, which stays where it is.
			if (!m_newBestShown)
			{
				FinishCascade();
				return;
			}

			if (float.IsNaN(m_slamStart))
			{
				if (!RankSettled() && t < m_cascadeTotal + k_SlamMaxWait)
				{
					ApplyCascade(m_cascadeTotal);
					return;
				}

				m_slamStart = now;
			}

			var p = Progress(now, m_slamStart, k_SlamDuration);
			SetPop(m_newBest, Mathf.Lerp(k_SlamFromScale, 1f, EaseOut(p)), Mathf.Min(1f, p * 5f));
			if (p >= 1f) FinishCascade();
		}

		private void FinishCascade()
		{
			StopCascade();
			EntryFinished?.Invoke();
		}

		private void ApplyCascade(float t)
		{
			var head = Progress(t, k_HeadDelay, k_HeadDuration);
			SetPop(m_title, Mathf.Lerp(1.15f, 1f, EaseOut(head)), Mathf.Min(1f, head * 3f));
			SetPop(m_cause, Mathf.Lerp(1.15f, 1f, EaseOut(head)), Mathf.Min(1f, head * 3f));

			var score = Progress(t, k_ScoreDelay, k_ScoreDuration);
			var punch = BonusPunch(t, m_comboStart, m_comboBonus) + BonusPunch(t, m_perfectStart, m_perfectBonus);
			SetPop(m_score, Mathf.Lerp(k_ScoreFromScale, 1f, EaseOut(score)) + punch, Mathf.Min(1f, score * 4f));
			m_yourBest.style.opacity = Mathf.Min(1f, score * 4f);

			// The crash score counts up, then each bonus as its "+N" lands.
			var crashScore = Mathf.Max(0, m_scoreTarget - m_comboBonus - m_perfectBonus);
			var shown = Mathf.RoundToInt(crashScore * EaseOut(Progress(t, k_ScoreDelay, k_ScoreCountDuration)))
			            + BonusCounted(t, m_comboStart, m_comboBonus)
			            + BonusCounted(t, m_perfectStart, m_perfectBonus);
			m_score.text = Mathf.Min(shown, m_scoreTarget).ToString("N0");

			// NEW BEST! waits for the end of the cascade (see TickCascade); the score is centred without it.
			if (m_newBestShown) m_newBest.style.opacity = 0f;

			for (var i = 0; i < k_StatChipCount; i++)
			{
				if (m_statChips[i] == null) continue;

				var p = Progress(t, ChipStart(i), k_StatDuration);
				var scale = p < 0.6f ? Mathf.Lerp(0.6f, 1.1f, p / 0.6f) : Mathf.Lerp(1.1f, 1f, (p - 0.6f) / 0.4f);
				SetPop(m_statChips[i], scale, Mathf.Min(1f, p * 4f));
			}

			var count = Progress(t, ChipStart(k_EarnedChip), k_EarnedCountDuration);
			m_earned.text = EarnedText(Mathf.RoundToInt(m_earnedTarget * EaseOut(count)));

			if (!ApplyBonusFlight(t, m_comboStart, m_comboBonus, k_ComboChip) && !ApplyBonusFlight(t, m_perfectStart, m_perfectBonus, k_PerfectChip))
				m_bonus.style.display = DisplayStyle.None;

			var rank = Progress(t, m_totalShownAt, k_RankDuration);
			m_rankChip.style.opacity = rank;
			m_rankChip.style.translate = new StyleTranslate(new Translate(0f, Mathf.Lerp(k_RankRise, 0f, EaseOut(rank))));

			var actions = Progress(t, k_ActionsDelay, k_ActionsDuration);
			var ease = EaseOut(actions);
			m_actions.style.opacity = Mathf.Min(1f, actions * 3f);
			m_actions.style.translate = new StyleTranslate(new Translate(0f, Mathf.Lerp(k_ActionsRise, 0f, ease)));
		}

		// The first three chips pop at an even step; the bonus chips wait for their turn to count onto the score.
		private float ChipStart(int index)
		{
			return index switch
			{
				k_ComboChip => m_comboStart,
				k_PerfectChip => m_perfectStart,
				_ => k_StatsDelay + k_StatsStagger * index
			};
		}

		private static int BonusCounted(float t, float start, int bonus) =>
			bonus <= 0 ? 0 : Mathf.RoundToInt(bonus * Progress(t, start + k_BonusLaunch + k_BonusFlight, k_BonusCount));

		// A short swell of the score as a bonus lands.
		private static float BonusPunch(float t, float start, int bonus)
		{
			if (bonus <= 0) return 0f;

			return Mathf.Sin(Progress(t, start + k_BonusLaunch + k_BonusFlight, k_BonusPunchDuration) * Mathf.PI) * k_BonusPunchScale;
		}

		// The "+N" leaves its chip, grows on the way and fades as it reaches the score. False when this bonus has nothing in
		// flight at t.
		private bool ApplyBonusFlight(float t, float start, int bonus, int chip)
		{
			var launch = start + k_BonusLaunch;
			if (bonus <= 0 || t < launch || t >= launch + k_BonusFlight || m_statChips[chip] == null) return false;

			var p = Progress(t, launch, k_BonusFlight);
			var from = Root.WorldToLocal(m_statChips[chip].worldBound.center);
			var to = Root.WorldToLocal(m_score.worldBound.center);
			var position = Vector2.Lerp(from, to, p * p * (3f - 2f * p));

			m_bonus.text = "+" + RunStatsFormat.Count(bonus);
			m_bonus.style.left = position.x;
			m_bonus.style.top = position.y;
			SetPop(m_bonus, Mathf.Lerp(0.8f, 1.3f, p), Mathf.Min(1f, (1f - p) * 4f));
			m_bonus.style.display = DisplayStyle.Flex;
			return true;
		}

		// ---- Tap to skip (backlog #54) -------------------------------------------------------------------------------
		// A button that has finished rising works as usual. Any other tap while something is still animating only skips: the
		// press never reaches what is under the finger, and neither does the click that follows it.

		private void OnPointerDown(PointerDownEvent evt)
		{
			// A touch that starts to move is sent a second press (see HudTouchControls): still the tap that skipped.
			if (evt.pointerId == m_skipPointer)
			{
				evt.StopImmediatePropagation();
				return;
			}

			m_swallowClick = false;
			if (!m_cascadeActive && m_rankPhase == RankPhase.None) return;

			var target = evt.target as VisualElement;
			if (IsRisenButton(target)) return;

			// After the cascade only the rank chip may still be moving, and a tap on it opens the leaderboard as usual.
			if (!m_cascadeActive && IsWithin(target, m_rankChip)) return;

			m_swallowClick = true;
			m_skipPointer = evt.pointerId;
			evt.StopImmediatePropagation();
			SkipEntry();
		}

		private void OnPointerLifted(PointerUpEvent evt) => ForgetSkipPointer(evt.pointerId);

		private void OnPointerCancelled(PointerCancelEvent evt) => ForgetSkipPointer(evt.pointerId);

		private void ForgetSkipPointer(int pointerId)
		{
			if (pointerId == m_skipPointer) m_skipPointer = PointerId.invalidPointerId;
		}

		private void OnClickAfterSkip(ClickEvent evt)
		{
			if (!m_swallowClick) return;

			m_swallowClick = false;
			evt.StopImmediatePropagation();
		}

		private bool IsRisenButton(VisualElement target)
		{
			if (m_cascadeActive && m_cascadeTime < k_ActionsDelay + k_ActionsDuration) return false;
			if (!IsWithin(target, m_actions)) return false;

			for (var element = target; element != null && element != m_actions; element = element.parent)
			{
				if (element is LipButton) return true;
			}

			return false;
		}

		private static bool IsWithin(VisualElement element, VisualElement container) =>
			element != null && (element == container || container.Contains(element));

		private void FinishRankAnimation()
		{
			m_rankValue.text = $"#{m_rankCountTo:N0}";
			m_rankLead.style.maxWidth = StyleKeyword.None;
			m_rankTail.style.maxWidth = StyleKeyword.None;
			m_rankLead.style.opacity = 1f;
			m_rankTail.style.opacity = 1f;
			m_rankPhase = RankPhase.None;
			m_rankAnim.Pause();
		}

		private void ClearCascadeStyles()
		{
			ClearPop(m_title);
			ClearPop(m_cause);
			ClearPop(m_score);
			m_score.style.width = StyleKeyword.Null;
			m_score.text = m_scoreTarget.ToString("N0");
			ClearPop(m_newBest);
			m_yourBest.style.opacity = 1f;
			for (var i = 0; i < k_StatChipCount; i++)
			{
				if (m_statChips[i] != null) ClearPop(m_statChips[i]);
			}

			ClearPop(m_rankChip);
			ClearPop(m_actions);
			m_bonus.style.display = DisplayStyle.None;
			m_earned.text = EarnedText(m_earnedTarget);
		}

		private static void SetPop(VisualElement element, float scale, float opacity)
		{
			element.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
			element.style.opacity = opacity;
		}

		// The resting pose as explicit values, not StyleKeyword.Null: clearing an inline value here can leave the old one in
		// effect, which a skip (or a hide) in the middle of the cascade would show. None of these elements get opacity,
		// scale or translate from USS.
		private static void ClearPop(VisualElement element)
		{
			element.style.scale = new StyleScale(new Scale(Vector3.one));
			element.style.opacity = 1f;
			element.style.translate = new StyleTranslate(new Translate(0f, 0f));
		}

		private static float Progress(float t, float delay, float duration) => Mathf.Clamp01((t - delay) / duration);

		private static float EaseOut(float x) => 1f - (1f - x) * (1f - x) * (1f - x);
	}
}
