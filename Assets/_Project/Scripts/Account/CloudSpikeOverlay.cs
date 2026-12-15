using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Opoint8182.Common;
using Opoint8182.Leaderboard;
using Opoint8182.Perf;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;
using UnityEngine.UIElements;

namespace Opoint8182.Account
{
	/// <summary>
	/// Throwaway dev panel for the Cloud save spike (Pass 1), to be deleted in Pass 3: username and password sign-in,
	/// Cloud Save with a write lock, masked text fields on a phone and whether a web save outlives a new upload.
	/// Opened with the hidden <c>cloud_on</c> command typed into the Profile name field, in development builds only.
	/// The password is never logged or stored.
	/// </summary>
	public static class CloudSpikeOverlay
	{
		private const string k_FirstSeenKey = "spike.first_seen";
		private const string k_DataKey = "spike";
		private const string k_LogPrefix = "[CloudSpike] ";
		private const int k_LogLines = 7;

		private static readonly List<string> m_s_log = new();

		private static VisualElement m_s_panel;
		private static TextField m_s_username;
		private static TextField m_s_password;
		private static Label m_s_status;
		private static Label m_s_logLabel;
		private static string m_s_lock;
		private static string m_s_staleLock;
		private static string m_s_linkedName = "?";
		private static bool m_s_busy;

		/// <summary>Shows the panel on the perf overlay's layer. False when this scene setup has none.</summary>
		public static bool Open()
		{
			if (!Debug.isDebugBuild) return false;

			var root = PerfOverlay.PanelRoot;
			if (root == null) return false;

			if (m_s_panel == null) Build();
			if (m_s_panel.parent != root) root.Add(m_s_panel);
			m_s_panel.style.display = DisplayStyle.Flex;
			Run("open", RefreshAccountAsync);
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
			style.width = 1500;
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
			account.Add(Action("CREATE", () => Run("create", CreateAsync)));
			account.Add(Action("SIGN IN", () => Run("sign in", SignInAsync)));
			account.Add(Action("SIGN OUT", () => Run("sign out", SignOutAsync)));
			m_s_panel.Add(account);

			var data = Row();
			data.Add(Action("SAVE", () => Run("save", SaveAsync)));
			data.Add(Action("LOAD", () => Run("load", LoadAsync)));
			data.Add(Action("STALE SAVE", () => Run("stale save", StaleSaveAsync)));
			data.Add(Action("CLOSE", () => m_s_panel.style.display = DisplayStyle.None));
			m_s_panel.Add(data);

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
			var field = new TextField(label) { isPasswordField = password, maxLength = password ? 30 : 20 };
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
			var label = new Label { style = { fontSize = size, whiteSpace = WhiteSpace.Normal, marginBottom = 10, color = Color.white } };
			return label;
		}

		private static async void Run(string what, Func<Task> operation)
		{
			if (m_s_busy) return;
			m_s_busy = true;
			Refresh();
			try
			{
				var service = LeaderboardService.TryGetInstance();
				if (service == null) throw new InvalidOperationException("no LeaderboardService; play from Bootstrap");
				await service.EnsureReadyAsync();
				await operation();
			}
			catch (Exception e)
			{
				Log($"{what} FAILED: {e.GetType().Name}: {e.Message}");
			}
			finally
			{
				m_s_busy = false;
				Refresh();
			}
		}

		private static async Task RefreshAccountAsync()
		{
			var info = await AuthenticationService.Instance.GetPlayerInfoAsync();
			m_s_linkedName = string.IsNullOrEmpty(info.Username) ? "(anonymous)" : info.Username;
		}

		// Adds a username and password to the player this device is already signed in as: the id must not change.
		private static async Task CreateAsync()
		{
			var before = AuthenticationService.Instance.PlayerId;
			await AuthenticationService.Instance.AddUsernamePasswordAsync(m_s_username.value, m_s_password.value);
			await RefreshAccountAsync();
			Log($"create ok, same player: {before == AuthenticationService.Instance.PlayerId}");
		}

		// Signs out keeping the cached session, so a wrong password can fall back to the very same anonymous player.
		private static async Task SignInAsync()
		{
			var auth = AuthenticationService.Instance;
			var before = auth.PlayerId;
			auth.SignOut();
			try
			{
				await auth.SignInWithUsernamePasswordAsync(m_s_username.value, m_s_password.value);
				Log($"sign in ok, same player as before: {before == auth.PlayerId}");
			}
			catch (Exception e)
			{
				Log($"sign in refused: {e.Message}");
				await auth.SignInAnonymouslyAsync();
				Log($"fell back, same player as before: {before == auth.PlayerId}");
			}

			m_s_lock = m_s_staleLock = null;
			await RefreshAccountAsync();
		}

		private static async Task SignOutAsync()
		{
			await RefreshAccountAsync();
			if (m_s_linkedName == "(anonymous)")
			{
				Log("sign out refused: an anonymous player would be lost");
				return;
			}

			var auth = AuthenticationService.Instance;
			auth.SignOut(true);
			await auth.SignInAnonymouslyAsync();
			m_s_lock = m_s_staleLock = null;
			await RefreshAccountAsync();
			Log("signed out, now a new anonymous player");
		}

		private static async Task SaveAsync()
		{
			var value = $"saved {DateTime.UtcNow:HH:mm:ss} UTC on {Application.platform}";
			var item = new SaveItem(value, m_s_lock);
			var locks = await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, SaveItem> { { k_DataKey, item } });
			m_s_staleLock = m_s_lock;
			m_s_lock = locks[k_DataKey];
			Log($"save ok: {value} (lock {m_s_lock})");
		}

		private static async Task LoadAsync()
		{
			var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { k_DataKey });
			if (!items.TryGetValue(k_DataKey, out var item))
			{
				m_s_lock = null;
				Log("load: nothing saved for this player");
				return;
			}

			m_s_lock = item.WriteLock;
			Log($"load: {item.Value.GetAsString()} (lock {m_s_lock})");
		}

		// Writes with the lock from before the last save: the service must refuse it.
		private static async Task StaleSaveAsync()
		{
			if (m_s_staleLock == null)
			{
				Log("stale save needs two saves (or a load and a save) first");
				return;
			}

			try
			{
				var item = new SaveItem("stale", m_s_staleLock);
				await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, SaveItem> { { k_DataKey, item } });
				Log("stale save ACCEPTED: the write lock does not work");
			}
			catch (CloudSaveConflictException)
			{
				Log("stale save refused with a conflict: the write lock works");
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
			var auth = service != null && service.State == ServiceState.Ready ? AuthenticationService.Instance : null;
			m_s_status.text =
				$"{(m_s_busy ? "WORKING" : "READY")} · env {(service != null ? service.EnvironmentName : "?")} · player {auth?.PlayerId ?? "-"} · {m_s_linkedName}\n" +
				$"build {ShortBuildId()} · save first written {PlayerPrefs.GetString(k_FirstSeenKey)}\n" +
				$"web save: {WebSaveMarker.LastResult}\n{Application.persistentDataPath}";
			m_s_logLabel.text = string.Join("\n", m_s_log);
		}

		private static string ShortBuildId()
		{
			var id = Application.buildGUID;
			return string.IsNullOrEmpty(id) ? "editor" : id.Substring(0, Mathf.Min(8, id.Length));
		}
	}
}
