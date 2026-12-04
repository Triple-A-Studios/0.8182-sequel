using System;
using Alchemy.Inspector;
using Opoint8182.Common;
using Opoint8182.Game;
using Opoint8182.Spawning;
using TripleA.Utils.Observables.Primaries;
using UnityEngine;

namespace Opoint8182.Score
{
    public class ScoreSystem : MonoBehaviour
    {
        [Title("Combo")]
        [FoldoutGroup("Combo")] [SerializeField] private float m_comboWindow = 3f;
        [FoldoutGroup("Combo")] [SerializeField] private int[] m_comboStepSizes = { 1, 2, 3, 3, 4, 4, 5, 5, 6 };
        [FoldoutGroup("Combo")] [SerializeField] private float m_hazardTimerPenalty = 1.5f;
        [FoldoutGroup("Combo")] [SerializeField] private float m_missedBuildingTimerPenalty = 1.5f;

        public int CurrentScore => Score.Value;
        public int CurrentMultiplier => Multiplier.Value;

        /// <summary>
        /// Buildings crashed in a row for the combo without a mistake: counts every crash that feeds the combo, back to 0 on a hazard hit
        /// (damage taken, a mistimed tough hit included) or a missed building, whether or not the combo timer is running. The combo window
        /// lapsing does not reset it (that only steps the multiplier down). Unlike the multiplier it has no cap.
        /// </summary>
        public int ComboStreak { get; private set; }

        private int m_chainCrashCount;
        private GameManager m_gameManager;

        // The score and combo are fixed once the run ends: the run stats are already recorded by then. This matters within one
        // hit too: a mistimed tough crash raises DamageDealt (which can end the run) before it raises Crashed.
        private bool RunHasEnded => m_gameManager != null && !m_gameManager.IsRunActive;

        private ObservableInt m_score;
        private ObservableInt m_multiplier;
        private ObservableFloat m_comboTimer;

        // Lazily constructed for the same reason as FuelSystem.Fuel/HealthSystem.Health -
        // Unity doesn't guarantee Awake order across different GameObjects.
        private ObservableInt Score => m_score ??= new ObservableInt(0);
        private ObservableInt Multiplier => m_multiplier ??= new ObservableInt(1);
        private ObservableFloat ComboTimer => m_comboTimer ??= new ObservableFloat(0f);

        public ObservableInt ScoreValue => Score;
        public ObservableInt MultiplierValue => Multiplier;
        public ObservableFloat ComboTimerValue => ComboTimer;
        public float ComboTimerFraction => m_comboWindow > 0f ? Mathf.Clamp01(ComboTimer.Value / m_comboWindow) : 0f;

        /// <summary>Raised after each crash is scored: points added (multiplier included), what was crashed (its WorldPosition is the impact point), and whether it was a perfect (quality 1) crash.</summary>
        public event Action<int, ICrashSource, bool> PointsAwarded;

        /// <summary>Raised when <see cref="ComboStreak"/> changes (a crash adds one, a disruption resets it to 0).</summary>
        public event Action<int> ComboStreakChanged;

        /// <summary>
        /// Raised on every mistake that ends a streak: damage taken or a missed Normal or Tough building, whether or not there was a
        /// streak to end. The perfect streak (<c>RunStatsTracker</c>) ends on the same mistakes as the combo streak.
        /// </summary>
        public event Action StreakBroken;

        private void OnEnable()
        {
            CombatEvents.Crashed += HandleCrashed;
            CombatEvents.DamageDealt += HandleHazardHit;
            SpawnEvents.EntityCulled += HandleEntityCulled;
        }

        private void OnDisable()
        {
            CombatEvents.Crashed -= HandleCrashed;
            CombatEvents.DamageDealt -= HandleHazardHit;
            SpawnEvents.EntityCulled -= HandleEntityCulled;
        }

        private void Start()
        {
            // From Start, like the other GameManager users: its singleton is only set once every Awake has run.
            m_gameManager = GameManager.TryGetInstance();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void HandleCrashed(ICrashSource source, float quality, bool countsForCombo)
        {
            if (RunHasEnded) return;

            var scoreValue = source.ScoreValue;
            var bonus = Mathf.RoundToInt(quality * scoreValue);
            var crashScore = (scoreValue + bonus) * Multiplier.Value;
            Score.Set(Score.Value + crashScore);
            PointsAwarded?.Invoke(crashScore, source, quality >= 1f);

            if (!countsForCombo) return;

            m_chainCrashCount++;
            SetComboStreak(ComboStreak + 1);
            ComboTimer.Set(m_comboWindow);

            var tierIndex = Multiplier.Value - 1;
            if (tierIndex < m_comboStepSizes.Length && m_chainCrashCount >= m_comboStepSizes[tierIndex])
            {
                m_chainCrashCount = 0;
                Multiplier.Set(Multiplier.Value + 1);
            }
        }

        private void HandleHazardHit(IDamageDealer source, float damage)
        {
            if (RunHasEnded) return;

            BreakStreak();
            if (ComboTimer.Value <= 0f) return;

            Tick(m_hazardTimerPenalty);
        }

        private void HandleEntityCulled(SpawnedEntity entity)
        {
            if (RunHasEnded) return;
            if (entity.Kind != SpawnKind.BuildingNormal && entity.Kind != SpawnKind.BuildingTough) return;
            BreakStreak();
            if (ComboTimer.Value <= 0f) return;

            Debug.LogWarning($"[ScoreSystem] Missed {entity.Kind} - combo timer {ComboTimer.Value:0.00} -{m_missedBuildingTimerPenalty:0.00}");
            Tick(m_missedBuildingTimerPenalty);
        }

        private void BreakStreak()
        {
            SetComboStreak(0);
            StreakBroken?.Invoke();
        }

        private void SetComboStreak(int value)
        {
            if (value == ComboStreak) return;

            ComboStreak = value;
            ComboStreakChanged?.Invoke(value);
        }

        // Shared by the per-frame decay and the hazard-hit timer penalty, so the zero-crossing
        // step-down logic isn't duplicated between them. Drops the multiplier one tier at a time,
        // restarting the window each time until it bottoms out at x1 - not a single step down
        // followed by parking at 0.
        private void Tick(float deltaSeconds)
        {
            if (ComboTimer.Value <= 0f) return;

            var remaining = ComboTimer.Value - deltaSeconds;
            if (remaining > 0f)
            {
                ComboTimer.Set(remaining);
                return;
            }

            m_chainCrashCount = 0;

            if (Multiplier.Value > 1)
            {
                Multiplier.Set(Multiplier.Value - 1);

                // Still above the floor - restart the countdown so decay keeps going one tier per
                // window until it bottoms out, instead of parking at 0 after a single step-down.
                ComboTimer.Set(Multiplier.Value > 1 ? m_comboWindow : 0f);
            }
            else
            {
                ComboTimer.Set(0f);
            }
        }
    }
}
