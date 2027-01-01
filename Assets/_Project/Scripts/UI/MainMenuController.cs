using System.Collections.Generic;
using Alchemy.Inspector;
using Opoint8182.Account;
using Opoint8182.Badges;
using Opoint8182.Coins;
using Opoint8182.Daily;
using Opoint8182.Game;
using Opoint8182.Menu3D;
using PrimeTween;
using Opoint8182.Share;
using Opoint8182.Stats;
using Opoint8182.Tutorial;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Opoint8182.UI
{
	/// <summary>
	/// Main menu (S02): chips, mode tabs, PLAY, overflow menu, attempt-confirm and quit-confirm popups, built on the
	/// UI foundation (<see cref="ScreenRouter"/>, <see cref="LipBox"/>, <see cref="TabBar"/>).
	/// The attempts, the practice clock and the confirm popup read <see cref="DailyPlay"/>; PLAY begins the run through it.
	/// The coin chip shows the real balance (<c>CoinWallet</c>).
	/// </summary>
	[RequireComponent(typeof(PanelRenderer))]
	public class MainMenuController : MonoBehaviour
	{
		private enum PlayMode
		{
			Competitive,
			Practice,
		}

		private const string k_MenuScreenId = "menu";
		private const string k_SettingsScreenId = "settings";
		private const string k_LeaderboardScreenId = "leaderboard";
		private const string k_ProfileScreenId = "profile";
		private const string k_ShopScreenId = "shop";
		private const string k_CreditsScreenId = "credits";
		private const string k_AchievementsScreenId = "achievements";
		private const string k_AccountScreenId = "account";
		private const string k_PickSaveScreenId = "picksave";
		private const long k_CarryOverDelayMs = 900;

		// The screens that show the 3D stage behind them; any other screen keeps the flat backdrop.
		private static readonly HashSet<string> m_S_StageScreenIds = new()
		{
			k_MenuScreenId, k_SettingsScreenId, k_LeaderboardScreenId, k_ProfileScreenId, k_ShopScreenId, k_CreditsScreenId,
			k_AchievementsScreenId, k_AccountScreenId, k_PickSaveScreenId,
		};

		// A pending conflict opens the pick-a-save screen by itself once per app session; after that the Profile's pip says it is waiting.
		private static bool m_s_pickShownThisSession;

		// The counters can roll over at UTC midnight while the menu is open: reading them applies the new day, and this
		// refresh makes sure something reads them now and then.
		private const long k_RefreshMilliseconds = 30000;
		private const float k_FetchRetrySeconds = 15f;

		// Takeoff: each piece of the menu leaves by its nearest edge.
		private const float k_SlideSeconds = 0.25f;
		private const float k_SlideStaggerSeconds = 0.04f;
		private const float k_SlideDistance = 1000f;
		private static readonly (string name, Vector2 direction)[] m_S_SlideOut =
		{
			("top-left-cluster", new Vector2(-1f, 0f)),
			("logo-block", new Vector2(0f, -1f)),
			("top-right-cluster", new Vector2(1f, 0f)),
			("left-icon-column", new Vector2(-1f, 0f)),
			("play-cluster", new Vector2(0f, 1f)),
		};

		[Title("References")]
		[FoldoutGroup("References")] [SerializeField] private float m_baseSafeAreaPadding = 24f;

		private PanelRenderer m_panelRenderer;
		private VisualElement m_loadedRoot;
		private ScreenRouter m_router;
		private SettingsScreen m_settingsScreen;
		private LeaderboardScreen m_leaderboardScreen;
		private ProfileScreen m_profileScreen;
		private ShopScreen m_shopScreen;
		private CreditsScreen m_creditsScreen;
		private AchievementsScreen m_achievementsScreen;
		private AccountScreen m_accountScreen;
		private PickSaveScreen m_pickSaveScreen;
		private VisualElement m_popupConfirm;
		private VisualElement m_popupCarryOver;
		private VisualElement m_popupSignInReminder;
		private VisualElement m_popupTutorialOffer;
		private VisualElement m_popupTutorialTaunt;
		private VisualElement m_popupTutorialHelp;
		private System.Action m_confirmAction;
		private Label m_profileNameLabel;

		private VisualElement m_statusCompetitive;
		private VisualElement m_statusPractice;
		private Label m_playSublabel;
		private VisualElement m_playPips;
		private VisualElement m_playButton;
		private Label m_statusCount;
		private Label m_statusClock;
		private Label m_attemptBody;
		private VisualElement m_statusPips;
		private VisualElement m_attemptPips;
		private bool m_refreshing;
		private bool m_fetching;
		// The fetch in flight was asked for with a tap: it shows as busy for the minimum network wait, then answers.
		private bool m_userFetch;
		private NetworkWait m_fetchWait;
		private System.Action<bool> m_fetchAnswered;
		private Shimmer m_sublabelShimmer;
		private Shimmer m_countShimmer;
		private bool m_starting;
		private bool m_takingOff;
		private readonly List<Tween> m_slideTweens = new();
		private VisualElement m_backdrop;
		private VisualElement m_backdropStripes;
		private bool m_seeThrough;
		private float m_nextAutoFetch;
		private VisualElement m_popupAttempt;
		private VisualElement m_popupQuit;
		private VisualElement m_popupOverflow;
		private VisualElement m_popupBadge;
		private BadgePopup m_badgePopup;
		private VisualElement m_profilePip;
		private Toggle m_dontAskToggle;
		private TabBar m_modeTabs;
		private UiToast m_toast;

		private PlayMode m_playMode = PlayMode.Competitive;

		/// <summary>Set by <see cref="Opoint8182.Bootstrap.BootstrapLoader.ReturnToLeaderboard"/>; the next menu to build opens the leaderboard screen and clears it.</summary>
		public static bool OpenLeaderboardOnLoad;

		/// <summary>Set by <c>TutorialDirector</c> when it gives up on a player: the next menu shows the popup with this line (empty for none) and clears it.</summary>
		public static string TutorialHelpOnLoad;

		private void Awake()
		{
			m_panelRenderer = GetComponent<PanelRenderer>();
		}

		private void OnEnable()
		{
			m_panelRenderer.RegisterUIReloadCallback(OnUIReload);
			DailyPlay.Changed += OnDailyChanged;
			AccountService.SaveApplied += OnSaveApplied;
			AccountService.Changed += OnAccountChanged;
		}

		private void OnDisable()
		{
			DailyPlay.Changed -= OnDailyChanged;
			AccountService.SaveApplied -= OnSaveApplied;
			AccountService.Changed -= OnAccountChanged;
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReload);

			// A skipped takeoff unloads the menu mid-slide: a tween must not write to an element of a dead panel.
			foreach (var tween in m_slideTweens) tween.Stop();
			m_slideTweens.Clear();
			m_loadedRoot = null;
			m_leaderboardScreen?.Close();
			m_profileScreen?.Close();
			m_achievementsScreen?.Close();
			m_accountScreen?.Close();
			m_accountScreen = null;
			m_pickSaveScreen = null;
			m_confirmAction = null;
			m_router = null;
			m_settingsScreen = null;
			m_leaderboardScreen = null;
			m_profileScreen = null;
			m_shopScreen = null;
			m_creditsScreen = null;
			m_achievementsScreen = null;
			m_profileNameLabel = null;
		}

		private void Update()
		{
			if (m_router == null) return;

			UpdateBackdrop();

			// The takeoff only answers to a tap (skip).
			if (m_takingOff) return;

			// Escape doubles as the Android back button in the Input System. Closes an open popup; nothing at the root.
			var keyboard = Keyboard.current;
			if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

			// Escape while renaming only leaves the text field; the screen stays.
			if (m_router.CurrentScreenId == k_ProfileScreenId && m_profileScreen.CancelEdit()) return;

			// Likewise while picking badges: the first Escape drops the ticks, the next one goes back.
			if (m_router.CurrentScreenId == k_AchievementsScreenId && !m_router.HasOpenPopup && m_achievementsScreen.CancelPick()) return;

			m_router.HandleBackRequested();
		}

		// Can fire more than once per enable (live asset reload); a repeat call on the same tree must not double-register.
		// A new tree replaces the old elements, so nothing needs unregistering.
		private void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
		{
			if (m_loadedRoot == root) return;
			m_loadedRoot = root;
			m_backdrop = root.Q<VisualElement>(className: "screen-bg");
			m_backdropStripes = root.Q<VisualElement>(className: "screen-stripes");
			m_seeThrough = false;

			SafeAreaHelper.Apply(root.Q<VisualElement>("safe-area"), m_baseSafeAreaPadding);

			m_router = new ScreenRouter(root.Q<VisualElement>("popup-layer"));
			m_router.Register(k_MenuScreenId, root.Q<VisualElement>("screen-menu"));
			m_router.Register(k_SettingsScreenId, root.Q<VisualElement>("screen-settings"));
			m_router.Register(k_LeaderboardScreenId, root.Q<VisualElement>("screen-leaderboard"));
			m_router.Register(k_ProfileScreenId, root.Q<VisualElement>("screen-profile"));
			m_router.Register(k_ShopScreenId, root.Q<VisualElement>("screen-shop"));
			m_router.Register(k_CreditsScreenId, root.Q<VisualElement>("screen-credits"));
			m_router.Register(k_AchievementsScreenId, root.Q<VisualElement>("screen-achievements"));
			m_router.Register(k_AccountScreenId, root.Q<VisualElement>("screen-account"));
			m_router.Register(k_PickSaveScreenId, root.Q<VisualElement>("screen-picksave"));
			m_router.SetRoot(k_MenuScreenId);

			m_settingsScreen = new SettingsScreen(root.Q<VisualElement>("screen-settings"));
			m_settingsScreen.BackRequested += () => m_router.Back();

			m_leaderboardScreen = new LeaderboardScreen(root.Q<VisualElement>("screen-leaderboard"));
			m_leaderboardScreen.BackRequested += () => m_router.Back();
			m_leaderboardScreen.ShareRequested += OnLeaderboardShare;
			m_leaderboardScreen.FlyNowRequested += OnLeaderboardFlyNow;

			m_profileScreen = new ProfileScreen(root.Q<VisualElement>("screen-profile"));
			m_profileScreen.BackRequested += () => m_router.Back();
			m_profileScreen.ShareRequested += OnProfileShare;
			m_profileScreen.BadgeRequested += OnBadgeRequested;
			m_profileScreen.AchievementsRequested += () => m_router.Show(k_AchievementsScreenId);
			m_profileScreen.AccountRequested += () => m_router.Show(k_AccountScreenId);

			m_accountScreen = new AccountScreen(root.Q<VisualElement>("screen-account"));
			m_accountScreen.BackRequested += () => m_router.Back();
			m_accountScreen.PickSaveRequested += () => m_router.Show(k_PickSaveScreenId);
			m_accountScreen.SignOutRequested += OnSignOutRequested;
			m_accountScreen.DeleteRequested += OnDeleteRequested;
			m_accountScreen.PrivacyPolicyRequested += () => Application.OpenURL(AccountLinks.PRIVACY_POLICY_URL);
			m_accountScreen.MessageRequested += message => m_toast.Show(message);

			m_pickSaveScreen = new PickSaveScreen(root.Q<VisualElement>("screen-picksave"));
			m_pickSaveScreen.BackRequested += () => m_router.Back();
			m_pickSaveScreen.KeepRequested += OnKeepRequested;
			m_pickSaveScreen.MessageRequested += message => m_toast.Show(message);
			// Leaving from inside the screen's own Open (nothing left to pick) must wait for the router to finish showing it.
			m_pickSaveScreen.Resolved += () => root.schedule.Execute(() => { if (m_router != null && m_router.CurrentScreenId == k_PickSaveScreenId) m_router.Back(); });

			m_achievementsScreen = new AchievementsScreen(root.Q<VisualElement>("screen-achievements"));
			m_achievementsScreen.BackRequested += () => m_router.Back();
			m_achievementsScreen.BadgeRequested += OnBadgeRequested;

			m_shopScreen = new ShopScreen(root.Q<VisualElement>("screen-shop"));
			m_shopScreen.BackRequested += () => m_router.Back();
			m_shopScreen.ActionRequested += () => m_toast.Show(GameOverPlaceholderData.ArrivesLaterMessage);

			m_creditsScreen = new CreditsScreen(root.Q<VisualElement>("screen-credits"));
			m_creditsScreen.BackRequested += () => m_router.Back();
			m_creditsScreen.LinkRequested += OnCreditsLink;
			m_router.ScreenChanged += OnScreenChanged;

			m_statusCompetitive = root.Q<VisualElement>("status-competitive");
			m_statusPractice = root.Q<VisualElement>("status-practice");
			m_playSublabel = root.Q<Label>("play-sublabel");
			m_playPips = root.Q<VisualElement>("play-pips");
			m_playButton = root.Q<VisualElement>("play-button");
			m_statusCount = root.Q<Label>("status-count");
			m_statusClock = root.Q<Label>("status-clock");
			m_attemptBody = root.Q<Label>("attempt-body");
			m_statusPips = root.Q<VisualElement>("status-pips");
			m_attemptPips = root.Q<VisualElement>("attempt-pips");
			m_popupAttempt = root.Q<VisualElement>("popup-attempt");
			m_popupQuit = root.Q<VisualElement>("popup-quit");
			m_popupOverflow = root.Q<VisualElement>("popup-overflow");
			m_dontAskToggle = root.Q<Toggle>("toggle-dont-ask");
			m_modeTabs = root.Q<TabBar>("mode-tabs");
			m_sublabelShimmer = new Shimmer(m_playSublabel);
			m_countShimmer = new Shimmer(m_statusCount);
			// A rebuilt tree starts with no tap waiting for an answer.
			m_userFetch = false;
			m_fetchAnswered = null;

			// The router only hides the popup it closes; all three start hidden inside the (hidden) layer.
			m_popupAttempt.style.display = DisplayStyle.None;
			m_popupQuit.style.display = DisplayStyle.None;
			m_popupOverflow.style.display = DisplayStyle.None;

			m_popupBadge = root.Q<VisualElement>("popup-badge");
			m_popupBadge.style.display = DisplayStyle.None;
			m_badgePopup = new BadgePopup(m_popupBadge);

			m_popupConfirm = root.Q<VisualElement>("popup-confirm");
			m_popupConfirm.style.display = DisplayStyle.None;
			m_popupCarryOver = root.Q<VisualElement>("popup-carryover");
			m_popupCarryOver.style.display = DisplayStyle.None;
			m_popupSignInReminder = root.Q<VisualElement>("popup-signin-reminder");
			m_popupSignInReminder.style.display = DisplayStyle.None;
			m_popupTutorialOffer = root.Q<VisualElement>("popup-tutorial-offer");
			m_popupTutorialOffer.style.display = DisplayStyle.None;
			m_popupTutorialTaunt = root.Q<VisualElement>("popup-tutorial-taunt");
			m_popupTutorialTaunt.style.display = DisplayStyle.None;
			m_popupTutorialHelp = root.Q<VisualElement>("popup-tutorial-help");
			m_popupTutorialHelp.style.display = DisplayStyle.None;

			m_toast = new UiToast(root.Q<VisualElement>("root"));

			PopulateStaticData(root);
			WireHeader(root);
			WireTiles(root);
			WirePlay(root);
			WirePopups(root);

			// Back from a practice run, the menu comes back on the Practice tab.
			var practice = DailyPlay.LastMode == RunMode.Practice;
			m_playMode = practice ? PlayMode.Practice : PlayMode.Competitive;
			m_modeTabs.SetSelectedIndexWithoutNotify(practice ? 1 : 0);
			RefreshDaily();
			root.schedule.Execute(DailyTick).Every(k_RefreshMilliseconds);

			// The attempts live on the server: show the last known count now and ask again at every menu visit.
			FetchDailyState();

			// A sign-in lost while the menu was not loaded (a run's upload) is said now; the popups must be wired first.
			root.schedule.Execute(AnnounceLostSession).StartingIn(k_CarryOverDelayMs);

			// With an account, bring this device and the cloud save together (at most every two minutes); a save from another device shows at once.
			SyncAccount();
			ScheduleCarryOverPrompt(root);

			// Game Over's LEADERBOARD / rank chip: land on the leaderboard screen, with the menu one back press behind it.
			if (OpenLeaderboardOnLoad)
			{
				OpenLeaderboardOnLoad = false;
				m_router.Show(k_LeaderboardScreenId);
			}

			if (TutorialHelpOnLoad != null)
			{
				var line = root.Q<Label>("tutorial-help-line");
				line.text = TutorialHelpOnLoad;
				line.style.display = TutorialHelpOnLoad.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
				TutorialHelpOnLoad = null;
				m_router.ShowPopup(m_popupTutorialHelp);
			}

			// After the popups above, which go first: the reminder waits for a menu with nothing over it.
			ScheduleSignInReminder();
		}

		private Label m_currencyLabel;

		private async void SyncAccount()
		{
			var root = m_loadedRoot;
			var outcome = await AccountService.SyncIfStaleAsync();
			if (m_loadedRoot != root || m_router == null) return;

			// A download is shown by OnSaveApplied. Two saves that differ open the pick screen once per session, from the menu only (never
			// over a screen the player went to meanwhile); after that the Profile's pip and the Account card say it is waiting.
			if (outcome == SyncOutcome.Conflict && !m_s_pickShownThisSession && m_router.CurrentScreenId == k_MenuScreenId && !m_router.HasOpenPopup)
			{
				m_s_pickShownThisSession = true;
				m_router.Show(k_PickSaveScreenId);
			}
		}

		// The cloud save replaced the progress after this screen was built: every number the menu keeps is read again.
		private void OnSaveApplied()
		{
			if (m_loadedRoot == null || m_router == null) return;

			RefreshMenuFromStores();
			switch (m_router.CurrentScreenId)
			{
				case k_ProfileScreenId:
					m_profileScreen.Open();
					break;
				case k_AchievementsScreenId:
					m_achievementsScreen.Open();
					break;
				case k_ShopScreenId:
					m_shopScreen.Open();
					break;
			}
		}

		// The chips on the menu: the name, the coins and the cue on the Profile chip.
		private void RefreshMenuFromStores()
		{
			if (m_profileNameLabel == null || m_profileNameLabel.panel == null) return;

			m_profileNameLabel.text = UiProfileState.DisplayName;
			m_currencyLabel.text = RunStatsFormat.Count(CoinWallet.Balance);
			RefreshProfilePip();
		}

		// A pending conflict turns the Profile chip's pip on and off.
		private void OnAccountChanged()
		{
			if (m_loadedRoot == null || m_router == null) return;

			RefreshProfilePip();
			AnnounceLostSession();
		}

		// The device was signed out because its session no longer belongs to the account. Said once, on the menu with nothing over it;
		// otherwise it waits for the next time the menu is shown.
		private void AnnounceLostSession()
		{
			if (m_loadedRoot == null || m_router == null || m_starting || m_takingOff) return;
			if (m_router.CurrentScreenId != k_MenuScreenId || m_router.HasOpenPopup) return;
			if (!AccountService.TakeSessionLostNotice()) return;

			ShowSignInPopup("SIGNED OUT", "This device is no longer signed in to your account. Your progress here is kept. Sign in again to go on saving it.");
		}

		private void ShowSignInPopup(string title, string body)
		{
			m_loadedRoot.Q<Label>("carryover-title").text = title;
			m_loadedRoot.Q<Label>("carryover-body").text = body;
			m_router.ShowPopup(m_popupCarryOver);
		}

		// "Played before?" on a fresh install of the app, once, a moment after the menu shows; never over a run starting or another popup.
		private void ScheduleCarryOverPrompt(VisualElement root)
		{
			if (!AccountPrompt.ShouldAsk()) return;

			root.schedule.Execute(() =>
			{
				if (m_loadedRoot != root || m_router == null || m_starting || m_takingOff) return;
				if (m_router.CurrentScreenId != k_MenuScreenId || m_router.HasOpenPopup) return;
				if (!AccountPrompt.ShouldAsk()) return;

				AccountPrompt.MarkAsked();
				ShowSignInPopup("PLAYED BEFORE?", "Sign in to bring your progress from the web or another device. You can also do it later from Profile.");
			}).StartingIn(k_CarryOverDelayMs);
		}

		// A moment after the menu shows, on the menu itself with nothing over it; otherwise it waits for the next time.
		private void ScheduleSignInReminder()
		{
			var root = m_loadedRoot;
			if (!SignInReminder.ShouldShow()) return;

			root.schedule.Execute(() =>
			{
				if (m_loadedRoot != root || m_router == null || m_starting || m_takingOff) return;
				if (m_router.CurrentScreenId != k_MenuScreenId || m_router.HasOpenPopup) return;
				if (!SignInReminder.ShouldShow()) return;

				SignInReminder.MarkShown();
				var place = Application.platform == RuntimePlatform.WebGLPlayer
					? "only in this browser. Clear it, or play somewhere else,"
					: "only on this phone. Uninstall the game";
				root.Q<Label>("signin-reminder-body").text = $"Your progress is saved {place} and you start from zero. A free account keeps it safe, no email needed.";
				m_router.ShowPopup(m_popupSignInReminder);
			}).StartingIn(k_CarryOverDelayMs);
		}

		private void OnSignOutRequested()
		{
			ShowConfirm("SIGN OUT?", "Your progress is saved to your account first, then cleared from this device. Sign in again any time to get it back.", "SIGN OUT", () => m_accountScreen.SignOutAsync());
		}

		private void OnDeleteRequested()
		{
			ShowConfirm("DELETE YOUR ACCOUNT?", "This permanently deletes your account and your cloud save, and your leaderboard scores lose your name. Progress on this device stays. This can't be undone.", "DELETE ACCOUNT", () => m_accountScreen.DeleteAccountAsync());
		}

		private void OnKeepRequested(bool keepCloud)
		{
			if (keepCloud)
			{
				ShowConfirm("USE YOUR ACCOUNT'S SAVE?", "This device's progress is replaced by the save from your account. It can't be brought back.", "USE ACCOUNT SAVE", () => m_pickSaveScreen.ResolveAsync(true));
			}
			else
			{
				var body = "Your account's save is replaced by this device's progress. It can't be brought back.";
				var name = AccountService.NameKeptOnUpload;
				if (name != null && name != UiProfileState.DisplayName) body += $" Your name stays {name}, as on your account.";
				ShowConfirm("USE THIS DEVICE'S SAVE?", body, "USE THIS DEVICE", () => m_pickSaveScreen.ResolveAsync(false));
			}
		}

		private void ShowConfirm(string title, string body, string yes, System.Action action)
		{
			m_loadedRoot.Q<Label>("confirm-title").text = title;
			m_loadedRoot.Q<Label>("confirm-body").text = body;
			m_loadedRoot.Q<LipButton>("confirm-yes").text = yes;
			m_confirmAction = action;
			m_router.ShowPopup(m_popupConfirm);
		}

		private void PopulateStaticData(VisualElement root)
		{
			m_profileNameLabel = root.Q<Label>("profile-name");
			m_profileNameLabel.text = UiProfileState.DisplayName;
			_ = UiProfileState.SyncToServiceAsync();
			m_profilePip = root.Q<VisualElement>("profile-pip");
			RefreshProfilePip();
			// A run ends in the game scene and the menu is built again afterwards, so reading the balance here is enough.
			m_currencyLabel = root.Q<Label>("currency-value");
			m_currencyLabel.text = RunStatsFormat.Count(CoinWallet.Balance);
		}

		private static void FillPips(VisualElement container, int max, int left)
		{
			container.Clear();
			for (var i = 0; i < max; i++)
			{
				var pip = new VisualElement { pickingMode = PickingMode.Ignore };
				pip.AddToClassList("pip");
				pip.EnableInClassList("pip--off", i >= left);
				container.Add(pip);
			}
		}

		private void OnDailyChanged()
		{
			if (m_loadedRoot != null) RefreshDaily();
		}

		private void WireHeader(VisualElement root)
		{
			var profileChip = root.Q<VisualElement>("profile-chip");
			MakePressable(profileChip);
			profileChip.RegisterCallback<ClickEvent>(_ => m_router.Show(k_ProfileScreenId));

			// Backlog #34: the attempts / practice clock chip says what is left today and when it resets.
			var statusChip = root.Q<VisualElement>("status-chip");
			MakePressable(statusChip);
			statusChip.RegisterCallback<ClickEvent>(_ => OnStatusChipClicked());

			// Coins are earned, never bought, so the chip has no "+": it opens the shop instead.
			var currencyChip = root.Q<VisualElement>("currency-chip");
			MakePressable(currencyChip);
			currencyChip.RegisterCallback<ClickEvent>(_ => m_router.Show(k_ShopScreenId));

			root.Q<LipButton>("menu-button").clicked += () => m_router.ShowPopup(m_popupOverflow);
		}

		private void WireTiles(VisualElement root)
		{
			var shopTile = root.Q<VisualElement>("shop-tile");
			MakePressable(shopTile);
			shopTile.RegisterCallback<ClickEvent>(_ => m_router.Show(k_ShopScreenId));

			var leaderboardTile = root.Q<VisualElement>("leaderboard-tile");
			MakePressable(leaderboardTile);
			leaderboardTile.RegisterCallback<ClickEvent>(_ => m_router.Show(k_LeaderboardScreenId));
		}

		private void WirePlay(VisualElement root)
		{
			var playButton = root.Q<VisualElement>("play-button");
			MakePressable(playButton);
			playButton.RegisterCallback<ClickEvent>(_ => OnPlayClicked());

			m_modeTabs.changed += index =>
			{
				m_playMode = index == 0 ? PlayMode.Competitive : PlayMode.Practice;
				RefreshDaily();
			};
		}

		// The cue for an earned hidden badge nobody has opened yet; a run's end evaluates the badges before the menu is shown again.
		private void RefreshProfilePip()
		{
			m_profilePip?.EnableInClassList("is-on", BadgeService.HasUnseenHidden() || AccountService.PendingConflict != null);
		}

		private void OnBadgeRequested(string badgeId)
		{
			var badge = BadgeCatalog.Find(badgeId);
			if (badge == null) return;

			m_badgePopup.Bind(badge);
			m_router.ShowPopup(m_popupBadge);
		}

		private void WirePopups(VisualElement root)
		{
			root.Q<LipButton>("attempt-yes").clicked += OnAttemptConfirmed;
			root.Q<LipButton>("attempt-no").clicked += () => m_router.ClosePopup();
			root.Q<Label>("attempt-practice-link").RegisterCallback<ClickEvent>(_ =>
			{
				m_router.ClosePopup();
				m_modeTabs.selectedIndex = 1;
			});

			root.Q<LipButton>("quit-yes").clicked += QuitGame;
			root.Q<LipButton>("quit-no").clicked += () => m_router.ClosePopup();
			root.Q<LipButton>("badge-popup-close").clicked += () => m_router.ClosePopup();

			root.Q<LipButton>("confirm-yes").clicked += () =>
			{
				var action = m_confirmAction;
				m_confirmAction = null;
				m_router.ClosePopup();
				action?.Invoke();
			};
			root.Q<LipButton>("confirm-no").clicked += () => m_router.ClosePopup();
			root.Q<LipButton>("carryover-yes").clicked += () =>
			{
				m_router.ClosePopup();
				m_accountScreen.RequestMode(AccountScreen.FormMode.SignIn);
				m_router.Show(k_AccountScreenId);
			};
			root.Q<LipButton>("carryover-no").clicked += () => m_router.ClosePopup();
			root.Q<LipButton>("signin-reminder-yes").clicked += () =>
			{
				m_router.ClosePopup();
				m_accountScreen.RequestMode(AccountScreen.FormMode.Create);
				m_router.Show(k_AccountScreenId);
			};
			root.Q<LipButton>("signin-reminder-no").clicked += () => m_router.ClosePopup();
			root.Q<LipButton>("tutorial-offer-yes").clicked += () =>
			{
				TutorialProgress.MarkAccepted();
				StartTutorial();
			};
			root.Q<LipButton>("tutorial-offer-no").clicked += () =>
			{
				TutorialProgress.MarkSkipped();
				m_router.ClosePopup();
				// Carry on with the PLAY that was tapped.
				OnPlayClicked();
			};
			root.Q<LipButton>("tutorial-taunt-go").clicked += StartTutorial;
			root.Q<LipButton>("tutorial-help-ok").clicked += () => m_router.ClosePopup();

			WireOverflowRow(root, "overflow-settings", () => m_router.Show(k_SettingsScreenId));
			WireOverflowRow(root, "overflow-howto", OnHowToPlayClicked);
			WireOverflowRow(root, "overflow-credits", () => m_router.Show(k_CreditsScreenId));
			WireOverflowRow(root, "overflow-quit", () => m_router.ShowPopup(m_popupQuit));

			// No quitting a browser tab: the Quit entry does not exist on WebGL.
			if (Application.platform == RuntimePlatform.WebGLPlayer) root.Q<VisualElement>("overflow-quit").style.display = DisplayStyle.None;
		}

		private void WireOverflowRow(VisualElement root, string rowName, System.Action onClick)
		{
			var row = root.Q<VisualElement>(rowName);
			MakePressable(row);
			row.RegisterCallback<ClickEvent>(_ => onClick());
		}

		private static void MakePressable(VisualElement element)
		{
			element.AddManipulator(new PressedClassManipulator());
		}

		// The leaderboard loads when it becomes the visible screen and drops its request when it is left.
		private void OnScreenChanged(string screenId)
		{
			if (screenId == k_LeaderboardScreenId) m_leaderboardScreen.Open();
			else m_leaderboardScreen.Close();

			if (screenId == k_ProfileScreenId) m_profileScreen.Open();
			else m_profileScreen.Close();

			if (screenId == k_ShopScreenId) m_shopScreen.Open();

			if (screenId == k_AchievementsScreenId) m_achievementsScreen.Open();
			else m_achievementsScreen.Close();

			if (screenId == k_AccountScreenId) m_accountScreen.Open();
			else m_accountScreen.Close();

			if (screenId == k_PickSaveScreenId) m_pickSaveScreen.Open();

			// The profile screen may have renamed the player; the chip follows when the menu is shown again. A name the leaderboards
			// have not accepted yet (renamed offline, or the first launch) is sent now; a no-op once it is.
			if (screenId == k_MenuScreenId)
			{
				// Also after the Account screen: a sign out cleared the progress, so the coins read again too.
				RefreshMenuFromStores();
				_ = UiProfileState.SyncToServiceAsync();
				AnnounceLostSession();
				ScheduleSignInReminder();
			}
		}

		// An empty URL is a placeholder chip that is not filled in yet: nothing to open.
		private static void OnCreditsLink(CreditsLink link)
		{
			if (string.IsNullOrEmpty(link.Url)) return;

			Application.OpenURL(link.Url);
		}

		// FLY NOW on an empty board is the same path as PLAY, in competitive mode (the board only counts those runs).
		private void OnLeaderboardFlyNow()
		{
			m_router.Back();
			m_modeTabs.selectedIndex = 0;
			OnPlayClicked();
		}

		private RunMode CurrentRunMode => m_playMode == PlayMode.Competitive ? RunMode.Competitive : RunMode.Practice;

		// Fills every chip, pip, label and the PLAY state from the daily counters and the selected mode. Reading the counters
		// applies a new UTC day first, which raises Changed and comes back here, hence the guard.
		private void RefreshDaily()
		{
			if (m_refreshing || m_loadedRoot == null) return;

			m_refreshing = true;
			try
			{
				var max = DailyPlay.ATTEMPTS_MAX;
				// A check the player asked for reads as checking until its minimum wait is over, whatever has arrived.
				var asking = m_fetching && m_userFetch;
				var known = DailyPlay.IsServerStateKnown && !asking;
				var left = DailyPlay.AttemptsLeft;
				var practiceLeft = DailyPlay.PracticeRemainingSeconds;
				var nextReset = DailyPlay.NextResetUtc;
				var now = DailyPlay.Clock.UtcNow;
				var competitive = m_playMode == PlayMode.Competitive;

				m_statusCount.text = known ? DailyPlayText.AttemptsCount(left, max) : DailyPlayText.AttemptsUnknown(max);
				m_statusClock.text = DailyPlayText.PracticeClock(practiceLeft);
				FillPips(m_statusPips, max, left);
				FillPips(m_playPips, max, left);
				FillPips(m_attemptPips, max, left);
				m_attemptBody.text = DailyPlayText.ConfirmBody(left, max);

				m_statusCompetitive.style.display = competitive ? DisplayStyle.Flex : DisplayStyle.None;
				m_statusPractice.style.display = competitive ? DisplayStyle.None : DisplayStyle.Flex;
				m_playPips.style.display = competitive ? DisplayStyle.Flex : DisplayStyle.None;

				// Nothing left, or the server not answering: PLAY is greyed and inert and says so (when it comes back in plain hours, no red,
				// no countdown). While the attempts are unknown a press of PLAY asks again.
				var locked = DailyPlay.CanBeginRun(CurrentRunMode) != BeginRunResult.Started || m_starting || (competitive && !known);
				m_playButton.EnableInClassList("menu-play--locked", locked);

				// The pulse: whatever is waiting on the server (a start, or the attempts being fetched).
				m_sublabelShimmer.Active = m_starting || (competitive && m_fetching);
				m_countShimmer.Active = m_fetching;
				if (m_starting)
				{
					m_playSublabel.text = DailyPlayText.Starting;
				}
				else if (competitive)
				{
					if (!known) m_playSublabel.text = m_fetching ? DailyPlayText.Checking : DailyPlayText.ServerUnreachable;
					else m_playSublabel.text = left > 0 ? DailyPlayText.AttemptsLeft(left) : DailyPlayText.NewAttemptsIn(nextReset, now);
				}
				else
				{
					m_playSublabel.text = practiceLeft > 0f ? DailyPlayText.PracticeLeft(practiceLeft) : DailyPlayText.PracticeReturnsIn(nextReset, now);
				}
			}
			finally
			{
				m_refreshing = false;
			}
		}

		private void OnPlayClicked()
		{
			if (m_starting || m_takingOff) return;

			// A new player is offered the tutorial first, once. It needs no server and spends nothing, so this comes before the checks below.
			if (TutorialProgress.ShouldOffer)
			{
				m_router.ShowPopup(m_popupTutorialOffer, dismissOnBackdrop: false);
				return;
			}

			// Competitive needs the server's count: until it is known a press asks again instead of starting.
			if (m_playMode == PlayMode.Competitive && (!DailyPlay.IsServerStateKnown || (m_fetching && m_userFetch)))
			{
				FetchDailyState(true);
				return;
			}

			// A locked PLAY (no attempts or practice time left) does nothing; the sub-label says when it returns.
			if (DailyPlay.CanBeginRun(CurrentRunMode) != BeginRunResult.Started)
			{
				RefreshDaily();
				return;
			}

			// Practice never confirms; competitive confirms unless the player opted out earlier today.
			if (m_playMode == PlayMode.Competitive && !DailyPlay.DontAskAgainToday)
			{
				m_dontAskToggle.SetValueWithoutNotify(false);
				m_router.ShowPopup(m_popupAttempt);
				return;
			}

			StartRun();
		}

		private void OnAttemptConfirmed()
		{
			if (m_dontAskToggle.value) DailyPlay.DontAskAgainToday = true;
			m_router.ClosePopup();
			StartRun();
		}

		// Says how much is left today and when it resets, in whole hours. While the attempts are unknown the tap asks the server
		// first and then says that, or that it cannot be reached.
		private void OnStatusChipClicked()
		{
			if (m_takingOff) return;

			if (m_playMode == PlayMode.Competitive && (!DailyPlay.IsServerStateKnown || (m_fetching && m_userFetch)))
			{
				FetchDailyState(true, ok => m_toast.Show(ok ? DailyInfoLine() : DailyPlayText.ServerUnreachable));
				return;
			}

			m_toast.Show(DailyInfoLine());
		}

		private string DailyInfoLine()
		{
			var nextReset = DailyPlay.NextResetUtc;
			var now = DailyPlay.Clock.UtcNow;
			return m_playMode == PlayMode.Competitive
				? DailyPlayText.AttemptsInfo(DailyPlay.AttemptsLeft, DailyPlay.ATTEMPTS_MAX, nextReset, now)
				: DailyPlayText.PracticeInfo(DailyPlay.PracticeRemainingSeconds, nextReset, now);
		}

		// Fetches the attempts from the server, one request at a time (the menu shows the last known count meanwhile). Asked for with
		// a tap, even one that lands while a fetch is already out, it stays busy for the minimum network wait (backlog #35) and then
		// reports to answered. A timed retry after a failure waits k_FetchRetrySeconds; a tap is not rate limited.
		private async void FetchDailyState(bool asked = false, System.Action<bool> answered = null, bool timed = false)
		{
			if (m_loadedRoot == null) return;
			if (timed && Time.unscaledTime < m_nextAutoFetch) return;

			if (asked && !m_userFetch)
			{
				m_userFetch = true;
				m_fetchWait = NetworkWait.Begin();
			}

			if (answered != null) m_fetchAnswered = answered;
			if (m_fetching)
			{
				RefreshDaily();
				return;
			}

			m_fetching = true;
			RefreshDaily();
			var ok = false;
			try
			{
				ok = await DailyPlay.RefreshFromServerAsync();
				if (m_userFetch) await m_fetchWait.HoldAsync();
			}
			finally
			{
				m_fetching = false;
				m_userFetch = false;
			}

			var report = m_fetchAnswered;
			m_fetchAnswered = null;
			if (this == null || m_loadedRoot == null) return;

			if (!ok) m_nextAutoFetch = Time.unscaledTime + k_FetchRetrySeconds;
			RefreshDaily();
			report?.Invoke(ok);
		}

		// The scheduled refresh: redraws, and asks the server again when the count is unknown (a failed fetch, or the UTC day rolled).
		private void DailyTick()
		{
			RefreshDaily();
			if (!DailyPlay.IsServerStateKnown) FetchDailyState(timed: true);
		}

		// SHARE on the Profile screen and on the leaderboard: renders the card and hands it to the platform (Android share sheet, WebGL
		// download, an Editor PNG). Only ever on a tap; a second tap while one runs is ignored, a failure says so neutrally.
		private void OnProfileShare() => ShareCard(ShareCardData.ForProfile());

		// SHARE MY RANK: the board on show (this week, a closed week or all-time) with the player's own finish, as an image.
		private void OnLeaderboardShare()
		{
			if (m_leaderboardScreen.TryBuildShareCard(out var card)) ShareCard(card);
		}

		private async void ShareCard(ShareCardData card)
		{
			var result = await ShareService.ShareAsync(card);
			var message = ShareService.ToastFor(result);
			if (message != null && this != null && m_toast != null) m_toast.Show(message);
		}

		private async void StartRun()
		{
			if (m_starting) return;

			var mode = CurrentRunMode;
			Debug.Log($"[MainMenu] PLAY pressed ({m_playMode})");

			// The attempt is spent here (a competitive one by the server, which issues the run's ticket), before the run starts, so the HUD
			// builds with the right mode. Taps are ignored while the request is out. Refused (UTC midnight, another device) the menu just
			// refreshes; unreachable it says so and nothing was spent.
			m_starting = true;
			RefreshDaily();
			BeginRunResult result;
			var wait = NetworkWait.Begin();
			try
			{
				result = await DailyPlay.BeginRunAsync(mode);
				// A refusal at once would look like the press did nothing; a start shows itself.
				if (result != BeginRunResult.Started) await wait.HoldAsync();
			}
			finally
			{
				m_starting = false;
			}

			if (this == null || m_loadedRoot == null) return;

			if (result != BeginRunResult.Started)
			{
				RefreshDaily();
				if (result == BeginRunResult.ServerUnavailable) m_toast.Show(DailyPlayText.ServerUnreachable);
				return;
			}

			LaunchRun();
		}

		// HOW TO PLAY. Coming here at all earns a hidden badge, announced when the tutorial starts. A player who skipped the offer gets
		// a popup before it does.
		private void OnHowToPlayClicked()
		{
			if (m_starting || m_takingOff) return;

			m_router.ClosePopup();
			if (BadgeService.Unlock(BadgeCatalog.NOT_SO_SMART)) RefreshProfilePip();
			if (TutorialProgress.ShouldShowTauntPopup)
			{
				m_router.ShowPopup(m_popupTutorialTaunt);
				return;
			}

			StartTutorial();
		}

		// A tutorial run. It spends nothing and needs no server, so it starts on whichever tab is selected, locked or not.
		private void StartTutorial()
		{
			if (m_starting || m_takingOff) return;

			m_router.ClosePopup();
			if (DailyPlay.BeginRun(RunMode.Tutorial) != BeginRunResult.Started) return;

			TutorialProgress.BeginWatch();
			LaunchRun();
		}

		// The run has begun (DailyPlay holds its mode): take off from the rooftop, or go straight in when there is no stage.
		private void LaunchRun()
		{
			var stage = MenuStage.Instance;
			if (stage != null && stage.IsShowing)
			{
				BeginTakeoff(stage);
				return;
			}

			EnterRun();
		}

		// The screens in m_S_StageScreenIds show the 3D stage behind them; the others, and a menu with no stage (the scene opened on
		// its own), keep the flat backdrop. Checked every frame because the game scene may finish loading after this one.
		private void UpdateBackdrop()
		{
			var stage = MenuStage.Instance;
			var seeThrough = stage != null && stage.IsShowing && m_S_StageScreenIds.Contains(m_router.CurrentScreenId);
			if (seeThrough == m_seeThrough) return;

			m_seeThrough = seeThrough;
			var display = seeThrough ? DisplayStyle.None : DisplayStyle.Flex;
			if (m_backdrop != null) m_backdrop.style.display = display;
			if (m_backdropStripes != null) m_backdropStripes.style.display = display;
			m_loadedRoot.Q<VisualElement>("root")?.EnableInClassList("menu-root--stage", seeThrough);
		}

		// The run is already paid for here. The menu slides away, the stage flies the plane off the roof, and the run starts when it
		// arrives. A tap anywhere skips to the end.
		private void BeginTakeoff(MenuStage stage)
		{
			m_takingOff = true;

			// The player may have opened another screen while the server was answering.
			while (m_router.Back()) { }
			m_router.ClosePopup();
			UpdateBackdrop();

			var catcher = new VisualElement { name = "takeoff-skip" };
			catcher.AddToClassList("menu-takeoff-skip");
			catcher.RegisterCallback<PointerDownEvent>(_ => stage.Skip());
			(m_loadedRoot.Q<VisualElement>("root") ?? m_loadedRoot).Add(catcher);

			for (var i = 0; i < m_S_SlideOut.Length; i++)
			{
				var (elementName, direction) = m_S_SlideOut[i];
				var element = m_loadedRoot.Q<VisualElement>(elementName);
				if (element == null) continue;

				var offset = direction * k_SlideDistance;
				m_slideTweens.Add(Tween.Custom(element, 0f, 1f, k_SlideSeconds, (target, t) => target.style.translate = new Translate(offset.x * t, offset.y * t),
					Ease.InCubic, startDelay: i * k_SlideStaggerSeconds, useUnscaledTime: true));
			}

			stage.PlayTakeoff(() =>
			{
				if (this != null && m_loadedRoot != null) EnterRun();
			});
		}

		private void EnterRun()
		{
			// Hide immediately so there's no chance of a leftover-menu flash once gameplay
			// resumes - GameManager.EnterPlayingState only takes effect next frame (see
			// GameManager's own comment on why), unloading MainMenu is fire-and-forget.
			m_loadedRoot.style.display = DisplayStyle.None;
			GameManager.TryGetInstance()?.EnterPlayingState();
			_ = SceneManager.UnloadSceneAsync(gameObject.scene);
		}

		private static void QuitGame()
		{
#if UNITY_EDITOR
			EditorApplication.isPlaying = false;
#else
			Application.Quit();
#endif
		}
	}
}
