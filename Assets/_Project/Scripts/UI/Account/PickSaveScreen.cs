using System;
using Opoint8182.Account;
using UnityEngine.UIElements;

namespace Opoint8182.UI
{
	/// <summary>
	/// The pick-a-save screen (Cloud save and optional sign-in, Pass 4): the two saves of <see cref="AccountService.PendingConflict"/> side by side,
	/// this device's and the account's, and a button under each to keep it. A button only asks (<see cref="KeepRequested"/>): the owner confirms,
	/// because the other save is replaced for good, then calls <see cref="ResolveAsync"/>. Nothing here changes the save until then.
	/// </summary>
	public class PickSaveScreen
	{
		private readonly VisualElement m_root;
		private readonly VisualElement m_localRows;
		private readonly VisualElement m_cloudRows;
		private readonly Label m_localTag;
		private readonly Label m_cloudTag;
		private readonly LipButton m_localKeep;
		private readonly LipButton m_cloudKeep;
		private readonly Label m_message;
		private readonly Shimmer m_localShimmer;
		private readonly Shimmer m_cloudShimmer;
		private bool m_resolving;

		/// <summary>The back chevron was tapped; the conflict stays pending and syncing stays paused.</summary>
		public event Action BackRequested;

		/// <summary>A KEEP button was tapped: true to keep the account's save, false to keep this device's. The owner confirms.</summary>
		public event Action<bool> KeepRequested;

		/// <summary>The pick was applied (or nothing was left to pick): the owner leaves the screen.</summary>
		public event Action Resolved;

		/// <summary>A short result to show as a toast.</summary>
		public event Action<string> MessageRequested;

		public PickSaveScreen(VisualElement root)
		{
			m_root = root;
			m_localRows = root.Q<VisualElement>("pick-local-rows");
			m_cloudRows = root.Q<VisualElement>("pick-cloud-rows");
			m_localTag = root.Q<Label>("pick-local-tag");
			m_cloudTag = root.Q<Label>("pick-cloud-tag");
			m_localKeep = root.Q<LipButton>("pick-local-keep");
			m_cloudKeep = root.Q<LipButton>("pick-cloud-keep");
			m_message = root.Q<Label>("pick-message");
			m_localShimmer = new Shimmer(m_localKeep);
			m_cloudShimmer = new Shimmer(m_cloudKeep);

			root.Q<LipButton>("pick-back").clicked += () => BackRequested?.Invoke();
			m_localKeep.clicked += () => Ask(false);
			m_cloudKeep.clicked += () => Ask(true);
		}

		/// <summary>Reads the pending conflict and fills both cards. Call when the router shows the screen. With no conflict left it asks the owner to leave.</summary>
		public void Open()
		{
			m_message.text = string.Empty;
			m_resolving = false;
			SetBusy(false, false);

			var conflict = AccountService.PendingConflict;
			if (conflict == null)
			{
				Resolved?.Invoke();
				return;
			}

			Fill(m_localRows, conflict.Local);
			Fill(m_cloudRows, conflict.Cloud);

			var localRuns = conflict.Local.stats.runsFlown;
			var cloudRuns = conflict.Cloud.stats.runsFlown;
			m_localTag.style.display = localRuns > cloudRuns ? DisplayStyle.Flex : DisplayStyle.None;
			m_cloudTag.style.display = cloudRuns > localRuns ? DisplayStyle.Flex : DisplayStyle.None;
		}

		/// <summary>Applies the player's confirmed pick. On a failure nothing changed and the screen says so.</summary>
		public async void ResolveAsync(bool keepCloud)
		{
			if (m_resolving) return;

			m_resolving = true;
			m_message.text = string.Empty;
			SetBusy(true, keepCloud);

			var wait = NetworkWait.Begin();
			var outcome = await AccountService.ResolveConflictAsync(keepCloud);
			await wait.HoldAsync();
			m_resolving = false;

			if (m_root.panel == null) return;

			SetBusy(false, keepCloud);
			switch (outcome)
			{
				case SyncOutcome.Downloaded:
					MessageRequested?.Invoke("ACCOUNT SAVE LOADED");
					Resolved?.Invoke();
					break;
				case SyncOutcome.Uploaded:
				case SyncOutcome.UpToDate:
					MessageRequested?.Invoke("ACCOUNT SAVE REPLACED BY THIS DEVICE");
					Resolved?.Invoke();
					break;
				case SyncOutcome.SessionLost:
					Resolved?.Invoke(); // signed out here, so there is nothing left to pick; the menu says why
					break;
				case SyncOutcome.Offline:
					m_message.text = "No connection, so nothing changed. Try again when you're back online.";
					break;
				case SyncOutcome.Blocked:
					m_message.text = "This account's save is from a newer version of the game. Update to open it.";
					break;
				default:
					m_message.text = "Couldn't reach the server, so nothing changed. Try again.";
					break;
			}
		}

		private void Ask(bool keepCloud)
		{
			if (m_resolving) return;

			KeepRequested?.Invoke(keepCloud);
		}

		private void SetBusy(bool busy, bool keepCloud)
		{
			m_localKeep.SetEnabled(!busy);
			m_cloudKeep.SetEnabled(!busy);
			m_localShimmer.Active = busy && !keepCloud;
			m_cloudShimmer.Active = busy && keepCloud;
		}

		private static void Fill(VisualElement rows, SaveSnapshot save)
		{
			rows.Clear();
			AddRow(rows, "NAME", string.IsNullOrEmpty(save.displayName) ? "-" : save.displayName);
			AddRow(rows, "HIGH SCORE", RunStatsFormat.Count(save.stats.highScore));
			AddRow(rows, "RUNS FLOWN", RunStatsFormat.Count(save.stats.runsFlown));
			AddRow(rows, "BUILDINGS DOWN", RunStatsFormat.Count(save.stats.buildingsDestroyed));
			AddRow(rows, "DISTANCE", RunStatsFormat.TotalDistance((float)save.stats.distanceMeters));
			AddRow(rows, "COINS", RunStatsFormat.Count(save.coinBalance));
			AddRow(rows, "BADGES", RunStatsFormat.Count(save.badges.Count));
		}

		private static void AddRow(VisualElement rows, string label, string value)
		{
			var row = new VisualElement { pickingMode = PickingMode.Ignore };
			row.AddToClassList("pick-row");

			var name = new Label(label) { pickingMode = PickingMode.Ignore };
			name.AddToClassList("pick-row__label");
			row.Add(name);

			var text = new Label(value) { pickingMode = PickingMode.Ignore };
			text.AddToClassList("pick-row__value");
			row.Add(text);

			rows.Add(row);
		}
	}
}
