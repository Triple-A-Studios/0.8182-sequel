using Alchemy.Inspector;
using Opoint8182.Altitude;
using Bldng = Opoint8182.Building.Building;
using Opoint8182.Building;
using Opoint8182.CameraFeel;
using Opoint8182.Common;
using Opoint8182.Fuel;
using Opoint8182.Game;
using Opoint8182.Health;
using Opoint8182.Lateral;
using Opoint8182.Spawning;
using Opoint8182.Tutorial;
using Opoint8182.Vfx;
using Unity.Cinemachine;
using UnityEngine;

namespace Opoint8182.Player
{
    [RequireComponent(typeof(PlaneController))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(FuelSystem))]
    [RequireComponent(typeof(HealthSystem))]
    [RequireComponent(typeof(AltitudeSystem))]
    [RequireComponent(typeof(LateralSystem))]
    public class PlayerManager : MonoBehaviour
    {
        [Title("References")]
        [FoldoutGroup("References")] [SerializeField] private CinemachineFollow m_followCamera;
        // Scene-only reference (HUD isn't a Plane-prefab sibling) - left empty on Plane.prefab,
        // set via a PrefabInstance modification in Prototype.unity, same pattern as
        // m_followCamera. Gated the same way as PlaneController/FuelSystem/SpawnManager below -
        // without this, the HUD (sharing the same UI Toolkit PanelSettings as MainMenu's own UI)
        // renders on top of the menu the instant both scenes are loaded, before Play is pressed.
        [FoldoutGroup("References")] [SerializeField] private GameObject m_hud;
        // Scene-only reference, same PrefabInstance-modification pattern as m_hud - CameraJuice
        // lives on the CM Plane Follow Cam GameObject, not a Plane-prefab sibling.
        [FoldoutGroup("References")] [SerializeField] private CameraJuice m_cameraJuice;

        private bool m_isRunEnded;

        /// <summary>This plane's run is over: it was stopped or flew off. Set during the hit that ends it.</summary>
        public bool IsRunEnded => m_isRunEnded;

        private PlaneVfx m_planeVfx;
        private PlaneController m_planeController;
        private Rigidbody m_rigidbody;
        private FuelSystem m_fuelSystem;
        private HealthSystem m_healthSystem;
        private AltitudeSystem m_altitudeSystem;
        private LateralSystem m_lateralSystem;
        private GameManager m_gameManager;
        private SpawnManager m_spawnManager;

        private void Awake()
        {
            m_planeController = GetComponent<PlaneController>();
            m_planeVfx = GetComponent<PlaneVfx>();
            m_rigidbody = GetComponent<Rigidbody>();
            m_fuelSystem = GetComponent<FuelSystem>();
            m_healthSystem = GetComponent<HealthSystem>();
            m_altitudeSystem = GetComponent<AltitudeSystem>();
            m_lateralSystem = GetComponent<LateralSystem>();
        }

        private void Start()
        {
            // Same Awake-before-Start safety reasoning GameOverUI.cs documents - GenericSingleton
            // sets its instance in Awake, so subscribing from OnEnable risks running before
            // GameManager's own Awake if this object happens to be processed first.
            m_gameManager = GameManager.TryGetInstance();
            m_spawnManager = SpawnManager.TryGetInstance();
            if (m_gameManager == null) return;

            m_gameManager.RunStarted += HandleRunStarted;
            m_gameManager.ReturnedToMenu += HandleReturnedToMenu;

            // Don't just wait to catch a live event - Start() ordering between GameManager and
            // this object isn't guaranteed, so sync to whatever state it's already in too.
            if (m_gameManager.IsPlaying) HandleRunStarted();
            else HandleReturnedToMenu();
        }

        private void OnEnable()
        {
            CombatEvents.Crashed += HandleCrashed;
            CombatEvents.DamageDealt += HandleDamageDealt;
            CombatEvents.Restored += HandleRestored;
            m_fuelSystem.Depleted += HandleDepleted;
            m_healthSystem.Depleted += HandleDepleted;
            m_altitudeSystem.GroundHit += HandleDepleted;
            m_altitudeSystem.CeilingExceeded += HandleFlyAway;
            m_lateralSystem.HardBoundExceeded += HandleFlyAway;
        }

        private void OnDisable()
        {
            CombatEvents.Crashed -= HandleCrashed;
            CombatEvents.DamageDealt -= HandleDamageDealt;
            CombatEvents.Restored -= HandleRestored;
            m_fuelSystem.Depleted -= HandleDepleted;
            m_healthSystem.Depleted -= HandleDepleted;
            m_altitudeSystem.GroundHit -= HandleDepleted;
            m_altitudeSystem.CeilingExceeded -= HandleFlyAway;
            m_lateralSystem.HardBoundExceeded -= HandleFlyAway;

            if (m_gameManager != null)
            {
                m_gameManager.RunStarted -= HandleRunStarted;
                m_gameManager.ReturnedToMenu -= HandleReturnedToMenu;
            }
        }

        private void HandleCrashed(ICrashSource source, float quality, bool countsForCombo)
        {
            if (m_isRunEnded) return;

            m_fuelSystem.Refuel(quality);
            m_cameraJuice?.ShakeForCrash(quality);

            // Tough-only: Building_Normal's low reference speed already pins quality at ~1.0 on
            // almost every weak-point hit, boosted or not, so gating on quality alone would fire
            // hit-stop on nearly every Normal crash. Tough's higher reference speed makes a true
            // quality-1 hit a real boost-dependent feat worth punctuating.
            if (countsForCombo && quality >= 1f && source is Bldng building && building.BuildingType == BuildingType.Tough)
            {
                m_cameraJuice?.HitStop();
            }
        }

        private void HandleDamageDealt(IDamageDealer source, float damage)
        {
            if (m_isRunEnded) return;

            // Health first: a hit that empties both (Obstacle_Large) must end the run as WRECKED. Draining fuel first
            // raised FuelSystem.Depleted ahead of HealthSystem.Depleted, so GameManager's first-trigger-wins cause
            // read OUT OF FUEL for a hit that killed the plane.
            m_healthSystem.TakeDamage(damage * source.HealthDamageMultiplier);
            m_fuelSystem.Drain(damage * source.FuelDamageMultiplier);
            m_cameraJuice?.ShakeForHit();
        }

        private void HandleRestored(IRestorer source, float amount)
        {
            if (m_isRunEnded) return;

            m_healthSystem.Heal(amount);
        }

        private void HandleDepleted()
        {
            if (m_isRunEnded) return;

            m_isRunEnded = true;
            m_planeController.enabled = false;
            m_rigidbody.linearVelocity = Vector3.zero;
            m_cameraJuice?.ShakeForDepleted();
            if (m_planeVfx != null) m_planeVfx.PlayRunEnd();
        }

        private void HandleFlyAway()
        {
            if (m_isRunEnded) return;

            m_isRunEnded = true;
            // Unlike HandleDepleted, don't touch linearVelocity - the plane keeps flying off
            // in whatever direction it was last actually moving (no gravity/drag on this
            // Rigidbody, so it drifts on forever once PlaneController stops overwriting it).
            // Shared by AltitudeSystem.CeilingExceeded and LateralSystem.HardBoundExceeded -
            // same "flies off and leaves the camera behind" treatment on every bound.
            m_planeController.enabled = false;
            if (m_followCamera != null) m_followCamera.enabled = false;
        }

        private void HandleRunStarted()
        {
            // Before the systems below are switched on, so a tutorial run is never without it.
            if (m_gameManager.IsTutorialRun && GetComponent<TutorialGuard>() == null)
            {
                gameObject.AddComponent<TutorialGuard>();
                gameObject.AddComponent<TutorialDirector>();
            }

            m_planeController.enabled = true;
            m_fuelSystem.enabled = true;
            if (m_spawnManager != null) m_spawnManager.enabled = true;
            if (m_hud != null) m_hud.SetActive(true);
        }

        private void HandleReturnedToMenu()
        {
            m_planeController.enabled = false;
            m_fuelSystem.enabled = false;
            if (m_spawnManager != null) m_spawnManager.enabled = false;
            if (m_hud != null) m_hud.SetActive(false);
        }
    }
}
