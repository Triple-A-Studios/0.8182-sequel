using System;
using System.Collections;
using Opoint8182.Badges;
using Opoint8182.Bootstrap;
using Opoint8182.Building;
using Opoint8182.Coins;
using Opoint8182.Common;
using Opoint8182.Fuel;
using Opoint8182.Game;
using Opoint8182.Health;
using Opoint8182.Pickup;
using Opoint8182.Player;
using Opoint8182.Spawning;
using Opoint8182.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using Bldng = Opoint8182.Building.Building;

namespace Opoint8182.Tutorial
{
	/// <summary>
	/// Flies the lessons of the tutorial one after another. Each attempt places its own things ahead of the plane (the random spawner
	/// stays off), is judged once the plane has passed the last of them, and repeats until it succeeds. Added to the plane by
	/// <see cref="PlayerManager"/> when a tutorial run starts; all its waits stop while the game is paused.
	/// </summary>
	[RequireComponent(typeof(PlaneController))]
	public class TutorialDirector : MonoBehaviour
	{
		private const float k_StartDelay = 1.5f;
		private const float k_StepGap = 1.5f;

		// How long the game stands still behind a lesson's panel, and how long a press is ignored at first (a player already
		// tapping BOOST or a key would otherwise dismiss a panel they have not seen).
		private const float k_BriefingSeconds = 5f;
		private const float k_InputGraceSeconds = 0.4f;

		// How far ahead the first thing of an attempt is placed: about five seconds of cruising.
		private const float k_Ahead = 100f;

		// How far past the last thing the plane has to be before the attempt is judged.
		private const float k_PassMargin = 10f;

		// Seconds the stick or keys have to be held each way in the steering lesson.
		private const float k_SteerSeconds = 0.4f;
		private const float k_SteerThreshold = 0.5f;

		// What fuel and health are brought down to, so a refuel or heal can be seen.
		private const float k_LowFuel = 0.5f;
		private const float k_LowHealth = 0.5f;

		// A teased player who misses this many times in one run is sent back to the menu.
		private const int k_GiveUpMisses = 9;

		private const int k_CoinsNeeded = 2;
		private const int k_ComboBuildings = 3;

		private GameManager m_gameManager;
		private PlaneController m_planeController;
		private FuelSystem m_fuelSystem;
		private HealthSystem m_healthSystem;
		private SpawnManager m_spawnManager;

		private float m_lastZ;
		private bool m_taunt; // skipped the tutorial or watched it before: misses are counted against them
		private int m_misses; // missed attempts in this run, over all lessons

		// What happened during the running attempt.
		private int m_refuels;
		private int m_toughBreaks;
		private int m_hits;
		private int m_healthPickups;
		private int m_heals;
		private int m_coins;
		private int m_crashes;

		private void Awake()
		{
			m_planeController = GetComponent<PlaneController>();
			m_fuelSystem = GetComponent<FuelSystem>();
			m_healthSystem = GetComponent<HealthSystem>();
		}

		private void OnEnable()
		{
			CombatEvents.Crashed += HandleCrashed;
			CombatEvents.DamageDealt += HandleDamageDealt;
			CombatEvents.Restored += HandleRestored;
			CoinEvents.PickupCollected += HandleCoinCollected;
		}

		private void OnDisable()
		{
			CombatEvents.Crashed -= HandleCrashed;
			CombatEvents.DamageDealt -= HandleDamageDealt;
			CombatEvents.Restored -= HandleRestored;
			CoinEvents.PickupCollected -= HandleCoinCollected;
		}

		private IEnumerator Start()
		{
			m_gameManager = GameManager.TryGetInstance();
			m_spawnManager = SpawnManager.TryGetInstance();
			if (m_spawnManager == null)
			{
				Debug.LogError("[Tutorial] No SpawnManager in the scene: the lessons cannot run.");
				yield break;
			}

			m_taunt = TutorialProgress.IsTauntRun;

			yield return new WaitForSeconds(k_StartDelay);

			foreach (TutorialStep step in Enum.GetValues(typeof(TutorialStep)))
			{
				var isRetry = false;
				var passed = false;
				while (!passed)
				{
					ResetAttempt();
					Debug.Log($"[Tutorial] {step}{(isRetry ? " again" : string.Empty)}");

					if (step != TutorialStep.Steer)
					{
						// The first time round the panel waits for buildings to finish rising, so what it talks about is on screen.
						// Everything is placed that much further out, to leave the same distance once the panel is gone.
						var wait = isRetry ? 0f : BuildingCollapseTuning.Current.RiseSeconds;
						Place(step, m_planeController.ForwardSpeed * wait);
						if (wait > 0f) yield return new WaitForSeconds(wait);
					}

					TutorialEvents.RaiseStepStarted(step, isRetry, m_misses);

					// The first time round the game stands still behind the panel; a repeat flies straight on.
					if (!isRetry) yield return Brief();

					if (step == TutorialStep.Steer)
					{
						yield return Steer();
					}
					else
					{
						while (transform.position.z < m_lastZ + k_PassMargin) yield return null;
					}

					passed = Passed(step);
					isRetry = !passed;
					if (!passed) m_misses++;
					if (m_taunt && m_misses >= k_GiveUpMisses && GiveUp()) yield break;
					yield return new WaitForSeconds(k_StepGap);
				}
			}

			Debug.Log("[Tutorial] Finished");
			TutorialProgress.MarkFinished();
			// The HUD shows the end popup, whose button goes back to the menu; the plane flies on behind it.
			if (m_gameManager != null) m_gameManager.IsTutorialComplete = true;
			TutorialEvents.RaiseFinished();
		}

		// Back to the menu with a popup and a hidden badge. False with no loader (the game scene opened on its own): the lessons go on.
		private bool GiveUp()
		{
			var loader = BootstrapLoader.Instance;
			if (loader == null) return false;

			Debug.Log($"[Tutorial] Gave up after {m_misses} misses");
			var isNew = BadgeService.Unlock(BadgeCatalog.CERTIFIED_GENIUS);
			// Announced by the popup, so the next Game Over must not announce it again.
			BadgeService.TakeNewUnlocks();
			MainMenuController.TutorialHelpOnLoad = isNew ? "BADGE UNLOCKED · CERTIFIED GENIUS" : string.Empty;
			loader.ReturnToMenu();
			return true;
		}

		// Freezes the clock until a touch, click or key, or for k_BriefingSeconds. A pause in the meantime holds the count.
		private IEnumerator Brief()
		{
			var shown = 0f;
			while (shown < k_BriefingSeconds)
			{
				if (!IsPaused)
				{
					// Every frame: resuming from a pause (or a hit-stop ending) sets the clock running again.
					Time.timeScale = 0f;
					if (shown > k_InputGraceSeconds && AnyPress()) break;

					shown += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
				}

				yield return null;
			}

			// A pause asked for by that same press keeps the clock stopped.
			if (!IsPaused) Time.timeScale = 1f;
			TutorialEvents.RaiseBriefingEnded();
		}

		private bool IsPaused => m_gameManager != null && m_gameManager.IsPaused;

		// Escape is left out: it opens the pause popup.
		private static bool AnyPress()
		{
			var keyboard = Keyboard.current;
			if (keyboard != null && keyboard.anyKey.wasPressedThisFrame && !keyboard.escapeKey.wasPressedThisFrame) return true;

			if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;

			if (Touchscreen.current == null) return false;

			foreach (var touch in Touchscreen.current.touches)
			{
				if (touch.press.wasPressedThisFrame) return true;
			}

			return false;
		}

		private IEnumerator Steer()
		{
			float left = 0f, right = 0f, up = 0f, down = 0f;
			while (left < k_SteerSeconds || right < k_SteerSeconds || up < k_SteerSeconds || down < k_SteerSeconds)
			{
				var steer = m_planeController.SteerInput;
				if (steer.x < -k_SteerThreshold) left += Time.deltaTime;
				if (steer.x > k_SteerThreshold) right += Time.deltaTime;
				if (steer.y > k_SteerThreshold) up += Time.deltaTime;
				if (steer.y < -k_SteerThreshold) down += Time.deltaTime;
				yield return null;
			}
		}

		// Offsets are sideways, height and distance beyond the first thing. Buildings and the large obstacle stand on the ground (height 0).
		private void Place(TutorialStep step, float lead)
		{
			var start = transform.position.z + k_Ahead + lead;
			m_lastZ = start;

			switch (step)
			{
				case TutorialStep.Refuel:
					m_fuelSystem.Drain(Mathf.Max(0f, m_fuelSystem.FuelFraction - k_LowFuel) * m_fuelSystem.MaxFuel);
					Spawn(SpawnKind.BuildingNormal, 4f, 0f, start);
					break;

				case TutorialStep.ToughBuilding:
					Spawn(SpawnKind.BuildingTough, -4f, 0f, start);
					break;

				case TutorialStep.Avoid:
					Spawn(SpawnKind.ObstacleLarge, 0f, 0f, start);
					Spawn(SpawnKind.BirdSmall, 0f, 10f, start + 40f);
					break;

				case TutorialStep.HealthPickup:
					LowerHealth();
					Spawn(SpawnKind.HealthPickup, 3f, 12f, start);
					break;

				case TutorialStep.HealBuilding:
					LowerHealth();
					Spawn(SpawnKind.BuildingHeal, -3f, 0f, start);
					break;

				case TutorialStep.Coins:
					Spawn(SpawnKind.CoinPickup, -4f, 10f, start);
					Spawn(SpawnKind.CoinPickup, 0f, 12f, start + 20f);
					Spawn(SpawnKind.CoinPickup, 4f, 10f, start + 40f);
					break;

				case TutorialStep.Combo:
					Spawn(SpawnKind.BuildingNormal, -3f, 0f, start);
					Spawn(SpawnKind.BuildingNormal, 3f, 0f, start + 35f);
					Spawn(SpawnKind.BuildingNormal, -3f, 0f, start + 70f);
					break;
			}
		}

		private void Spawn(SpawnKind kind, float sideways, float height, float z)
		{
			m_spawnManager.SpawnScripted(kind, new Vector3(sideways, height, z));
			m_lastZ = Mathf.Max(m_lastZ, z);
		}

		private void LowerHealth()
		{
			TutorialEvents.IsSettingUp = true;
			m_healthSystem.TakeDamage(Mathf.Max(0f, m_healthSystem.HealthFraction - k_LowHealth) * m_healthSystem.MaxHealth);
			TutorialEvents.IsSettingUp = false;
		}

		private bool Passed(TutorialStep step)
		{
			return step switch
			{
				TutorialStep.Refuel => m_refuels > 0,
				TutorialStep.ToughBuilding => m_toughBreaks > 0,
				TutorialStep.Avoid => m_hits == 0,
				TutorialStep.HealthPickup => m_healthPickups > 0,
				TutorialStep.HealBuilding => m_heals > 0,
				TutorialStep.Coins => m_coins >= k_CoinsNeeded,
				TutorialStep.Combo => m_crashes >= k_ComboBuildings,
				_ => true
			};
		}

		private void ResetAttempt()
		{
			m_refuels = m_toughBreaks = m_hits = m_healthPickups = m_heals = m_coins = m_crashes = 0;
		}

		private void HandleCrashed(ICrashSource source, float quality, bool countsForCombo)
		{
			// A tough building hit too slowly comes through here too, without counting.
			if (!countsForCombo || source is not Bldng building) return;

			m_crashes++;
			if (building.BuildingType == BuildingType.Tough) m_toughBreaks++;
			else if (quality > 0f) m_refuels++;
		}

		private void HandleDamageDealt(IDamageDealer source, float damage) => m_hits++;

		private void HandleRestored(IRestorer source, float amount)
		{
			if (source is HealthPickup) m_healthPickups++;
			else if (source is HealBuilding && amount > 0f) m_heals++;
		}

		private void HandleCoinCollected(int value, Vector3 position) => m_coins++;
	}
}
