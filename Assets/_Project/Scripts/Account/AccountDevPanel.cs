using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Opoint8182.Coins;
using Opoint8182.Common;
using Opoint8182.Leaderboard;
using Opoint8182.Perf;
using Unity.Services.Authentication;
using UnityEngine;
using UnityEngine.UIElements;

namespace Opoint8182.Account
{
	/// <summary>
	/// Developer panel for the account and its cloud save (Cloud save and optional sign-in, Pass 3): the real <see cref="AccountService"/>
	/// behind code-built buttons, so the sync can be tried on two devices before the account screens exist. Development builds only,
	/// opened with the hidden <c>cloud_on</c> command typed into the Profile name field. Replaced by the account UI in Pass 4, then deleted.
	/// The password field is masked and the password is never logged or stored.
	/// </summary>
	public static class AccountDevPanel
	{
		private const string k_FirstSeenKey = "spike.first_seen";
		private const string k_LogPrefix = "[AccountDev] ";
		private const int k_LogLines = 6;

		private static readonly List<string> m_s_log = new();

		private static VisualElement m_s_panel;
		private static TextField m_s_username;
		private static TextField m_s_password;
		private static Label m_s_status;
		private static Label m_s_logLabel;
		private static bool m_s_hooked;

		/// <summary>Shows the panel on the perf overlay's layer. False when this scene setup has none.</summary>
		public static bool Open()
		{
			if (!Debug.isDebugBuild) return false;

			var root = PerfOverlay.PanelRoot;
			if (root == null) return false;

			if (m_s_panel == null) Build();
			if (m_s_panel.parent != root) root.Add(m_s_panel);
			m_s_panel.style.display = DisplayStyle.Flex;

			if (!m_s_hooked)
			{
				m_s_hooked = true;
				AccountService.Changed += Refresh;
			}

			Refresh();
			return true;
		}

		private static void Build()
		{
			if (string.IsNullOrEmpty(PlayerPrefs.GetString(k_FirstSeenKey, string.Empty)))
			{
				PlayerPrefs.SetString(k_FirstSeenKey, $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC by build {ShortBuildId()}");
				PlayerPrefs.Save();
			}

			m_s_panel = new VisualElement();
			var style = m_s_panel.style;
			style.position = Position.Absolute;
			style.left = 60;
			style.top = 20;
			style.width = 1700;
			style.paddingLeft = style.paddingRight = style.paddingTop = style.paddingBottom = 20;
			style.backgroundColor = new Color(0.07f, 0.09f, 0.13f, 0.97f);
			style.color = Color.white;

			var fields = Row();
			m_s_username = Field("username", false);
			m_s_password = Field("password", true);
			fields.Add(m_s_username);
			fields.Add(m_s_password);
			m_s_panel.Add(fields);

			var account = Row();
			account.Add(Action("CREATE", () => Run("create", () => AccountService.CreateAsync(m_s_username.value, m_s_password.value))));
			account.Add(Action("SIGN IN", () => Run("sign in", () => AccountService.SignInAsync(m_s_username.value, m_s_password.value))));
			account.Add(Action("SIGN OUT", () => Run("sign out", () => AccountService.SignOutAsync())));
			account.Add(Action("CLOSE", () => m_s_panel.style.display = DisplayStyle.None));
			m_s_panel.Add(account);

			var sync = Row();
			sync.Add(Action("SYNC NOW", () => RunSync("sync", AccountService.SyncAsync)));
			sync.Add(Action("KEEP DEVICE", () => RunSync("keep device", () => AccountService.ResolveConflictAsync(false))));
			sync.Add(Action("KEEP CLOUD", () => RunSync("keep cloud", () => AccountService.ResolveConflictAsync(true))));
			sync.Add(Action("+100 COINS", () =>
			{
				CoinWallet.Add(100);
				Log($"+100 coins, balance {CoinWallet.Balance}; an upload follows in {AccountService.UploadDelaySeconds:0} s");
			}));
			m_s_panel.Add(sync);

			m_s_status = Text(24);
			m_s_logLabel = Text(26);
			m_s_panel.Add(m_s_status);
			m_s_panel.Add(m_s_logLabel);
		}

		private static VisualElement Row()
		{
			var row = new VisualElement();
			row.style.flexDirection = FlexDirection.Row;
			row.style.marginBottom = 12;
			return row;
		}

		private static TextField Field(string label, bool password)
		{
			var field = new TextField(label) { isPasswordField = password, maxLength = password ? AccountRules.PASSWORD_MAX : AccountRules.USERNAME_MAX };
			field.style.width = 720;
			field.style.height = 80;
			field.style.fontSize = 32;
			field.labelElement.style.minWidth = 180;
			field.labelElement.style.color = Color.white;
			return field;
		}

		private static Button Action(string label, Action onClick)
		{
			var button = new Button(onClick) { text = label };
			button.style.height = 80;
			button.style.minWidth = 260;
			button.style.fontSize = 30;
			button.style.marginRight = 16;
			return button;
		}

		private static Label Text(int size)
		{
			return new Label { style = { fontSize = size, whiteSpace = WhiteSpace.Normal, marginBottom = 10, color = Color.white } };
		}

		private static async void Run(string what, Func<Task<AccountResult>> call)
		{
			try
			{
				var result = await call();
				Log($"{what}: {result}");
			}
			catch (Exception e)
			{
				Log($"{what} FAILED: {e.GetType().Name}: {e.Message}");
			}
		}

		private static async void RunSync(string what, Func<Task<SyncOutcome>> call)
		{
			try
			{
				var outcome = await call();
				Log($"{what}: {outcome}");
			}
			catch (Exception e)
			{
				Log($"{what} FAILED: {e.GetType().Name}: {e.Message}");
			}
		}

		private static void Log(string line)
		{
			Debug.Log(k_LogPrefix + line);
			m_s_log.Add(line);
			if (m_s_log.Count > k_LogLines) m_s_log.RemoveAt(0);
			Refresh();
		}

		private static void Refresh()
		{
			if (m_s_status == null) return;

			var service = LeaderboardService.TryGetInstance();
			var ready = service != null && service.State == ServiceState.Ready;
			var playerId = ready ? AuthenticationService.Instance.PlayerId : "-";

			var local = LocalSave.Export();
			var account = AccountService.HasAccount ? $"account \"{AccountService.Username}\"" : "anonymous";
			var conflict = AccountService.PendingConflict;
			var conflictText = conflict == null
				? string.Empty
				: $"\nCONFLICT: device {Describe(conflict.Local)} | cloud {Describe(conflict.Cloud)}";

			m_s_status.text =
				$"{(AccountService.IsBusy ? "WORKING" : "READY")} · env {(service != null ? service.EnvironmentName : "?")} · player {playerId} · {account}\n" +
				$"last sync {AccountService.LastSyncOutcome} · synced before {AccountService.BaseJson != null} · this device {Describe(local)}{conflictText}\n" +
				$"build {ShortBuildId()} · save first written {PlayerPrefs.GetString(k_FirstSeenKey)}\n" +
				$"web save: {WebSaveMarker.LastResult}";
			m_s_logLabel.text = string.Join("\n", m_s_log);
		}

		private static string Describe(SaveSnapshot snapshot)
		{
			return snapshot == null
				? "none"
				: $"{snapshot.displayName}, {snapshot.stats.runsFlown} runs, best {snapshot.stats.highScore}, coins {snapshot.coinBalance}, {snapshot.badges.Count} badges";
		}

		private static string ShortBuildId()
		{
			var id = Application.buildGUID;
			return string.IsNullOrEmpty(id) ? "editor" : id.Substring(0, Mathf.Min(8, id.Length));
		}
	}
}
