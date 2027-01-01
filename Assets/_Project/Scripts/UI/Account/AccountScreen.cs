using System;
using Opoint8182.Account;
using UnityEngine;
using UnityEngine.UIElements;

namespace Opoint8182.UI
{
	/// <summary>
	/// The Account screen (Cloud save and optional sign-in, Pass 4): a plain class over the instance's root, like <see cref="SettingsScreen"/>.
	/// Signed out it is the create / sign-in form, with the rules ticking off as the player types and the "no password reset" warning above
	/// the button on both tabs; CREATE also waits for its I UNDERSTAND tick. Signed in it shows the account, how the cloud save stands, SYNC NOW (or PICK A SAVE while two saves wait) and SIGN OUT. Every
	/// call goes through <see cref="AccountService"/>; this class only shows the state and asks. Sign out is confirmed by the owner (it
	/// clears the device), which then calls <see cref="SignOutAsync"/>.
	/// </summary>
	public class AccountScreen
	{
		/// <summary>Which form the signed-out screen shows.</summary>
		public enum FormMode
		{
			Create,
			SignIn,
		}

		private const string k_OkClass = "is-ok";
		private const string k_OnClass = "is-on";
		private const string k_ErrorClass = "account-message--error";
		private const float k_KeyboardMargin = 24f;
		private const long k_KeyboardPollMs = 100;

		private readonly VisualElement m_root;
		private readonly TabBar m_tabs;
		private readonly VisualElement m_form;
		private readonly VisualElement m_signed;
		private readonly VisualElement m_rules;
		private readonly VisualElement m_signInNote;
		private readonly VisualElement m_understand;
		private readonly VisualElement m_saved;
		private readonly Label m_keyboardHint;
		private readonly TextField m_username;
		private readonly TextField m_password;
		private readonly LipButton m_showButton;
		private readonly LipButton m_submit;
		private readonly Label m_message;
		private readonly Label m_userLabel;
		private readonly VisualElement m_syncDot;
		private readonly Label m_syncText;
		private readonly LipButton m_pickButton;
		private readonly LipButton m_syncButton;
		private readonly LipButton m_signOutButton;
		private readonly LipButton m_deleteButton;
		private readonly Label m_privacyLink;
		private readonly Label m_signedMessage;
		private readonly Shimmer m_submitShimmer;
		private readonly Shimmer m_syncShimmer;

		private FormMode m_mode = FormMode.Create;
		private FormMode m_pendingMode = FormMode.Create;
		private bool m_open;
		private bool m_understood; // the player ticked that there is no password reset
		private bool m_submitting;
		private bool m_syncing;
		private bool m_signingOut;
		private bool m_deleting;
		private TextField m_focused;
		private IVisualElementScheduledItem m_keyboardPoll;
		private float m_keyboardShift;

		/// <summary>The back chevron was tapped (the owner pops the router).</summary>
		public event Action BackRequested;

		/// <summary>Two saves are waiting: the owner opens the pick-a-save screen.</summary>
		public event Action PickSaveRequested;

		/// <summary>SIGN OUT was tapped: the owner asks "are you sure" and then calls <see cref="SignOutAsync"/>.</summary>
		public event Action SignOutRequested;

		/// <summary>DELETE ACCOUNT was tapped: the owner asks "are you sure" and then calls <see cref="DeleteAccountAsync"/>.</summary>
		public event Action DeleteRequested;

		/// <summary>The privacy policy link was tapped (it only exists once <see cref="AccountLinks.PRIVACY_POLICY_URL"/> is set).</summary>
		public event Action PrivacyPolicyRequested;

		/// <summary>A short result to show as a toast (the owner owns the toast).</summary>
		public event Action<string> MessageRequested;

		public AccountScreen(VisualElement root)
		{
			m_root = root;
			m_tabs = root.Q<TabBar>("account-tabs");
			m_form = root.Q<VisualElement>("account-form");
			m_signed = root.Q<VisualElement>("account-signed");
			m_rules = root.Q<VisualElement>("account-rules");
			m_signInNote = root.Q<VisualElement>("account-signin-note");
			m_understand = root.Q<VisualElement>("account-understand");
			m_saved = root.Q<VisualElement>("account-saved");
			m_keyboardHint = root.Q<Label>("account-keyboard-hint");
			m_username = root.Q<TextField>("account-username");
			m_password = root.Q<TextField>("account-password");
			m_showButton = root.Q<LipButton>("account-show");
			m_submit = root.Q<LipButton>("account-submit");
			m_message = root.Q<Label>("account-message");
			m_userLabel = root.Q<Label>("account-user");
			m_syncDot = root.Q<VisualElement>("account-sync-dot");
			m_syncText = root.Q<Label>("account-sync-text");
			m_pickButton = root.Q<LipButton>("account-pick");
			m_syncButton = root.Q<LipButton>("account-sync");
			m_signOutButton = root.Q<LipButton>("account-signout");
			m_deleteButton = root.Q<LipButton>("account-delete");
			m_privacyLink = root.Q<Label>("account-privacy");
			m_signedMessage = root.Q<Label>("account-signed-message");
			m_submitShimmer = new Shimmer(m_submit);
			m_syncShimmer = new Shimmer(m_syncText);

			m_username.maxLength = AccountRules.USERNAME_MAX;
			m_username.autoCorrection = false;
			m_password.maxLength = AccountRules.PASSWORD_MAX;
			m_password.isPasswordField = true;
			m_password.autoCorrection = false;

			m_keyboardHint.text = KeyboardHintText();
			m_keyboardHint.style.display = m_keyboardHint.text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;

			root.Q<LipButton>("account-back").clicked += () => BackRequested?.Invoke();
			m_tabs.changed += OnTabChanged;
			m_showButton.clicked += ToggleShowPassword;
			m_submit.clicked += Submit;
			m_understand.AddManipulator(new PressedClassManipulator());
			m_understand.RegisterCallback<ClickEvent>(_ => SetUnderstood(!m_understood));
			m_pickButton.clicked += () => PickSaveRequested?.Invoke();
			m_syncButton.clicked += SyncNow;
			m_signOutButton.clicked += () => SignOutRequested?.Invoke();
			m_deleteButton.clicked += () => DeleteRequested?.Invoke();

			m_privacyLink.style.display = AccountLinks.PRIVACY_POLICY_URL.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
			m_privacyLink.AddManipulator(new PressedClassManipulator());
			m_privacyLink.RegisterCallback<ClickEvent>(_ => PrivacyPolicyRequested?.Invoke());

			m_username.RegisterValueChangedCallback(_ => OnTextChanged());
			m_password.RegisterValueChangedCallback(_ => OnTextChanged());
			m_username.RegisterCallback<FocusInEvent>(_ => m_focused = m_username);
			m_password.RegisterCallback<FocusInEvent>(_ => m_focused = m_password);
			m_username.RegisterCallback<FocusOutEvent>(_ => { if (m_focused == m_username) m_focused = null; });
			m_password.RegisterCallback<FocusOutEvent>(_ => { if (m_focused == m_password) m_focused = null; });

			// Trickle so Enter is seen before the text field's own handling of the key.
			m_username.RegisterCallback<KeyDownEvent>(OnUsernameKeyDown, TrickleDown.TrickleDown);
			m_password.RegisterCallback<KeyDownEvent>(OnPasswordKeyDown, TrickleDown.TrickleDown);

			Refresh();
		}

		/// <summary>The form tab the next <see cref="Open"/> shows (the "played before?" prompt asks for sign in).</summary>
		public void RequestMode(FormMode mode)
		{
			m_pendingMode = mode;
		}

		/// <summary>Resets the screen to its resting state and starts following the account. Call when the router shows it.</summary>
		public void Open()
		{
			if (!m_open)
			{
				m_open = true;
				AccountService.Changed += OnAccountChanged;
			}

			StartKeyboardPoll();
			m_mode = m_pendingMode;
			m_pendingMode = FormMode.Create;
			m_tabs.SetSelectedIndexWithoutNotify(m_mode == FormMode.Create ? 0 : 1);
			m_username.SetValueWithoutNotify(string.Empty);
			m_password.SetValueWithoutNotify(string.Empty);
			m_password.isPasswordField = true;
			m_showButton.text = "SHOW";
			SetUnderstood(false);
			SetMessage(m_message, string.Empty, false);
			SetMessage(m_signedMessage, string.Empty, false);
			Refresh();
		}

		/// <summary>Stops following the account and forgets what was typed. Call when the router hides the screen.</summary>
		public void Close()
		{
			if (m_open) AccountService.Changed -= OnAccountChanged;
			m_open = false;

			m_password.SetValueWithoutNotify(string.Empty);
			m_focused = null;
			StopKeyboardPoll();
			m_submitShimmer.Active = false;
			m_syncShimmer.Active = false;
		}

		/// <summary>Reads the account state again and shows the right half of the screen.</summary>
		public void Refresh()
		{
			var signedIn = AccountService.HasAccount;
			var create = m_mode == FormMode.Create;

			SetDisplay(m_form, !signedIn);
			SetDisplay(m_rules, !signedIn && create);
			SetDisplay(m_signInNote, !signedIn && !create);
			SetDisplay(m_understand, !signedIn && create);
			SetDisplay(m_keyboardHint, !signedIn && m_keyboardHint.text.Length > 0);
			SetDisplay(m_signed, signedIn);
			SetDisplay(m_saved, signedIn);

			if (signedIn) RefreshSigned();
			else RefreshForm();
		}

		// ---- Signed out ----

		private void RefreshForm()
		{
			var create = m_mode == FormMode.Create;
			var busy = m_submitting || AccountService.IsBusy;

			var userOk = AccountRules.CheckUsername(m_username.value) == UsernameCheck.Ok;
			var password = m_password.value ?? string.Empty;
			var length = password.Length >= AccountRules.PASSWORD_MIN && password.Length <= AccountRules.PASSWORD_MAX;
			var lower = false;
			var upper = false;
			var digit = false;
			var symbol = false;
			foreach (var c in password)
			{
				if (c is >= 'a' and <= 'z') lower = true;
				else if (c is >= 'A' and <= 'Z') upper = true;
				else if (c is >= '0' and <= '9') digit = true;
				else if (!char.IsWhiteSpace(c) && !char.IsLetterOrDigit(c)) symbol = true;
			}

			Tick("rule-user", userOk);
			Tick("rule-length", length);
			Tick("rule-lower", lower);
			Tick("rule-upper", upper);
			Tick("rule-digit", digit);
			Tick("rule-symbol", symbol);

			var ready = create
				? userOk && AccountRules.CheckPassword(password) == PasswordCheck.Ok && m_understood
				: m_username.value.Length > 0 && password.Length > 0;

			m_submit.text = busy ? (create ? "CREATING" : "SIGNING IN") : (create ? "CREATE ACCOUNT" : "SIGN IN");
			m_submit.SetEnabled(ready && !busy);
			m_submitShimmer.Active = busy;
			m_understand.SetEnabled(!busy);
			m_tabs.SetEnabled(!busy);
		}

		private void SetUnderstood(bool understood)
		{
			m_understood = understood;
			m_understand.EnableInClassList(k_OnClass, understood);
			RefreshForm();
		}

		private void Tick(string ruleName, bool ok)
		{
			m_root.Q<VisualElement>(ruleName).EnableInClassList(k_OkClass, ok);
		}

		private void OnTabChanged(int index)
		{
			m_mode = index == 0 ? FormMode.Create : FormMode.SignIn;
			SetMessage(m_message, string.Empty, false);
			Refresh();
		}

		private void OnTextChanged()
		{
			// Typing again answers whatever the last attempt said.
			if (m_message.text.Length > 0 && !m_submitting) SetMessage(m_message, string.Empty, false);
			RefreshForm();
		}

		private void ToggleShowPassword()
		{
			m_password.isPasswordField = !m_password.isPasswordField;
			m_showButton.text = m_password.isPasswordField ? "SHOW" : "HIDE";
		}

		private void OnUsernameKeyDown(KeyDownEvent evt)
		{
			if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;

			m_password.Focus();
			evt.StopPropagation();
		}

		private void OnPasswordKeyDown(KeyDownEvent evt)
		{
			if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;

			Submit();
			evt.StopPropagation();
		}

		private async void Submit()
		{
			if (m_submitting || AccountService.IsBusy || !m_submit.enabledSelf) return;

			var create = m_mode == FormMode.Create;
			var username = m_username.value.Trim();
			var password = m_password.value;

			m_submitting = true;
			SetMessage(m_message, string.Empty, false);
			Refresh();

			var wait = NetworkWait.Begin();
			var result = create ? await AccountService.CreateAsync(username, password) : await AccountService.SignInAsync(username, password);
			await wait.HoldAsync();
			m_submitting = false;

			if (!result.Ok)
			{
				if (m_root.panel == null) return;

				SetMessage(m_message, ErrorText(result.Error), true);
				Refresh();
				return;
			}

			m_password.SetValueWithoutNotify(string.Empty);
			m_username.SetValueWithoutNotify(string.Empty);
			SetUnderstood(false);
			AnnounceSync(result.Sync, create ? "ACCOUNT CREATED" : "SIGNED IN");
			if (m_root.panel != null) Refresh();
		}

		// ---- Signed in ----

		private void RefreshSigned()
		{
			var busy = m_syncing || m_signingOut || m_deleting || AccountService.IsBusy;
			var conflict = AccountService.PendingConflict != null;

			m_userLabel.text = AccountService.Username;
			SetDisplay(m_pickButton, conflict);
			SetDisplay(m_syncButton, !conflict);
			m_pickButton.SetEnabled(!busy);
			m_syncButton.SetEnabled(!busy);
			m_signOutButton.SetEnabled(!busy);
			m_deleteButton.SetEnabled(!busy);

			var dot = "account-dot";
			string text;
			if (busy)
			{
				text = m_deleting ? "DELETING" : m_signingOut ? "SIGNING OUT" : "SYNCING";
				dot += " account-dot--wait";
			}
			else if (conflict)
			{
				text = "TWO SAVES DIFFER · PICK ONE";
				dot += " account-dot--wait";
			}
			else
			{
				switch (AccountService.LastSyncOutcome)
				{
					case SyncOutcome.UpToDate:
					case SyncOutcome.Uploaded:
					case SyncOutcome.Downloaded:
						text = "ALL SAVED";
						break;
					case SyncOutcome.Offline:
						text = "OFFLINE · SAVES WHEN YOU'RE BACK";
						dot += " account-dot--wait";
						break;
					case SyncOutcome.Blocked:
						text = "SAVED GAME NEEDS A NEWER VERSION";
						dot += " account-dot--bad";
						break;
					case SyncOutcome.Failed:
						text = "COULDN'T SAVE · TRY SYNC NOW";
						dot += " account-dot--bad";
						break;
					default:
						text = "WAITING TO SYNC";
						dot += " account-dot--wait";
						break;
				}
			}

			m_syncText.text = text;
			m_syncDot.ClearClassList();
			foreach (var name in dot.Split(' ')) m_syncDot.AddToClassList(name);
			m_syncShimmer.Active = busy;
		}

		private async void SyncNow()
		{
			if (m_syncing || AccountService.IsBusy) return;

			m_syncing = true;
			SetMessage(m_signedMessage, string.Empty, false);
			Refresh();

			var wait = NetworkWait.Begin();
			var outcome = await AccountService.SyncAsync();
			await wait.HoldAsync();
			m_syncing = false;

			if (m_root.panel == null) return;

			switch (outcome)
			{
				case SyncOutcome.Offline:
					SetMessage(m_signedMessage, ErrorText(AccountError.Offline), true);
					break;
				case SyncOutcome.Failed:
					SetMessage(m_signedMessage, ErrorText(AccountError.Failed), true);
					break;
				case SyncOutcome.Blocked:
					SetMessage(m_signedMessage, ErrorText(AccountError.CloudSaveTooNew), true);
					break;
				case SyncOutcome.SessionLost:
					ShowSessionLost();
					break;
				case SyncOutcome.Conflict:
					PickSaveRequested?.Invoke();
					break;
				case SyncOutcome.Downloaded:
					MessageRequested?.Invoke("NEWER SAVE LOADED");
					break;
				case SyncOutcome.Skipped:
				case SyncOutcome.Busy:
					break;
				default:
					MessageRequested?.Invoke("ALL SAVED");
					break;
			}

			Refresh();
		}

		/// <summary>Signs out after the owner's confirmation: uploads, clears this device and starts a new anonymous player (see <see cref="AccountService.SignOutAsync"/>).</summary>
		public async void SignOutAsync()
		{
			if (m_signingOut || AccountService.IsBusy) return;

			m_signingOut = true;
			SetMessage(m_signedMessage, string.Empty, false);
			Refresh();

			var wait = NetworkWait.Begin();
			var result = await AccountService.SignOutAsync();
			await wait.HoldAsync();
			m_signingOut = false;

			if (result.Ok) MessageRequested?.Invoke("SIGNED OUT · PROGRESS IS SAFE IN YOUR ACCOUNT");
			else if (result.Error == AccountError.SessionLost) ShowSessionLost();
			else if (result.Error == AccountError.Failed && AccountService.HasAccount == false) MessageRequested?.Invoke("SIGNED OUT");
			else SetMessage(m_signedMessage, SignOutErrorText(result.Error), true);

			if (m_root.panel != null) Refresh();
		}

		/// <summary>Deletes the account after the owner's confirmation (see <see cref="AccountService.DeleteAccountAsync"/>): the cloud save, the sign-in, a nameless leaderboard row; the progress on this device stays.</summary>
		public async void DeleteAccountAsync()
		{
			if (m_deleting || AccountService.IsBusy) return;

			m_deleting = true;
			SetMessage(m_signedMessage, string.Empty, false);
			Refresh();

			var wait = NetworkWait.Begin();
			var result = await AccountService.DeleteAccountAsync();
			await wait.HoldAsync();
			m_deleting = false;

			if (result.Ok) MessageRequested?.Invoke("ACCOUNT DELETED · PROGRESS ON THIS DEVICE STAYS");
			else if (result.Error == AccountError.SessionLost) ShowSessionLost();
			else SetMessage(m_signedMessage, DeleteErrorText(result.Error), true);

			if (m_root.panel != null) Refresh();
		}

		// Found out on this screen: it has turned into the signed-out form, so the reason goes there and the menu need not say it again.
		private void ShowSessionLost()
		{
			AccountService.TakeSessionLostNotice();
			SetMessage(m_message, ErrorText(AccountError.SessionLost), false);
		}

		// After a create or a sign in: what the sync that followed did, as a toast (or the pick screen).
		private void AnnounceSync(SyncOutcome sync, string lead)
		{
			switch (sync)
			{
				case SyncOutcome.Conflict:
					PickSaveRequested?.Invoke();
					break;
				case SyncOutcome.Downloaded:
					MessageRequested?.Invoke(lead + " · PROGRESS LOADED");
					break;
				case SyncOutcome.Uploaded:
				case SyncOutcome.UpToDate:
					MessageRequested?.Invoke(lead + " · PROGRESS SAVED");
					break;
				case SyncOutcome.Blocked:
					MessageRequested?.Invoke(lead + " · SAVE NEEDS A NEWER VERSION");
					break;
				default:
					MessageRequested?.Invoke(lead + " · SAVING WHEN YOU'RE ONLINE");
					break;
			}
		}

		private void OnAccountChanged()
		{
			if (m_root.panel == null) return;

			Refresh();
		}

		// ---- Words ----

		/// <summary>What the player is told for each way a create, sign in or sync can be refused. Never red for a network problem: it is not their fault.</summary>
		public static string ErrorText(AccountError error)
		{
			switch (error)
			{
				case AccountError.Busy: return "Still working, one moment.";
				case AccountError.Offline: return "No connection. Try again when you're back online.";
				case AccountError.ServiceUnavailable: return "Can't reach the server right now. Try again in a bit.";
				case AccountError.InvalidUsername: return "That username doesn't fit the rules.";
				case AccountError.InvalidPassword: return "That password doesn't fit the rules.";
				case AccountError.UsernameUnavailable: return "That username can't be used. Try another one.";
				case AccountError.WrongCredentials: return "Wrong username or password.";
				case AccountError.TooManyRequests: return "Too many tries. Wait a minute, then try again.";
				case AccountError.AlreadySignedIn: return "You're already signed in.";
				case AccountError.ConflictPending: return "Pick a save first.";
				case AccountError.CloudSaveTooNew: return "This account's save is from a newer version of the game. Update to open it.";
				case AccountError.NotSignedIn: return "You're not signed in.";
				case AccountError.SessionLost: return "You were signed out. Your progress here is kept: sign in again.";
				default: return "Something went wrong. Try again.";
			}
		}

		/// <summary>The wording for a refused sign out: nothing was cleared, and why.</summary>
		public static string SignOutErrorText(AccountError error)
		{
			switch (error)
			{
				case AccountError.Offline: return "Can't sign out without a connection: your progress would be lost. Try again online.";
				case AccountError.ConflictPending: return "Pick a save first, then sign out.";
				case AccountError.CloudSaveTooNew: return "This account's save is from a newer version of the game. Update first.";
				case AccountError.Busy: return "Still working, one moment.";
				default: return "Couldn't save your progress, so you are still signed in. Try again.";
			}
		}

		/// <summary>The wording for a refused delete: the account is still there (a failure after the cloud save went leaves nothing the player needs).</summary>
		public static string DeleteErrorText(AccountError error)
		{
			switch (error)
			{
				case AccountError.Offline: return "Can't delete without a connection. Try again when you're back online.";
				case AccountError.ServiceUnavailable: return "Can't reach the server right now. Your account is still there. Try again in a bit.";
				case AccountError.TooManyRequests: return "Too many tries. Wait a minute, then try again.";
				case AccountError.Busy: return "Still working, one moment.";
				default: return "Couldn't finish deleting, so your account is still there. Try again.";
			}
		}

		private static string KeyboardHintText()
		{
			switch (Application.platform)
			{
				case RuntimePlatform.Android: return "Keyboard not showing? Press SHOW, or turn off your phone's secure keyboard.";
				case RuntimePlatform.WebGLPlayer: return "Tap a field to bring up the keyboard. None for the password? Press SHOW.";
				default: return string.Empty;
			}
		}

		private static void SetMessage(Label label, string text, bool error)
		{
			label.text = text;
			label.EnableInClassList(k_ErrorClass, error);
		}

		private static void SetDisplay(VisualElement element, bool visible)
		{
			element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
		}

		// ---- The phone keyboard ----

		// The phone keyboard covers the bottom of the screen and UI Toolkit does not move anything out of its way: while a field has focus,
		// slide the whole screen up until that field sits above the keyboard (the same as the Profile's rename; the browser pans the page itself).
		private void StartKeyboardPoll()
		{
			m_keyboardPoll ??= m_root.schedule.Execute(AvoidKeyboard).Every(k_KeyboardPollMs);
		}

		private void StopKeyboardPoll()
		{
			m_keyboardPoll?.Pause();
			m_keyboardPoll = null;
			SetKeyboardShift(0f);
		}

		private void AvoidKeyboard()
		{
			if (!m_open || m_root.panel == null || m_focused == null)
			{
				SetKeyboardShift(0f);
				return;
			}

			var shift = 0f;
			var keyboardPixels = ProfileScreen.KeyboardHeightProvider();
			if (keyboardPixels > 0f && Screen.height > 0)
			{
				var panelHeight = m_root.panel.visualTree.layout.height;
				var keyboardTop = panelHeight - keyboardPixels * panelHeight / Screen.height;
				var fieldBottom = m_focused.parent.worldBound.yMax + m_keyboardShift; // where it sits without the shift
				shift = Mathf.Max(0f, fieldBottom + k_KeyboardMargin - keyboardTop);
			}

			SetKeyboardShift(shift);
		}

		private void SetKeyboardShift(float shift)
		{
			if (Mathf.Approximately(shift, m_keyboardShift)) return;

			m_keyboardShift = shift;
			m_root.style.translate = new Translate(new Length(0f), new Length(-shift));
		}
	}
}
