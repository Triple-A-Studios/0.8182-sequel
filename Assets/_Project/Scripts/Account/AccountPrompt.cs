using UnityEngine;

namespace Opoint8182.Account
{
	/// <summary>
	/// The one-time "played before?" question for a fresh install of the app (Cloud save and optional sign-in, Pass 4): a new device with no
	/// progress and no account asks once whether to bring the progress from the web or another device. Never on the web build (a web player
	/// who is new has nothing to bring; <see cref="SignInReminder"/> is the later nudge), and never again once it was shown, an account was made or
	/// signed in to, or the player signed out. The flag is a device pref outside the save snapshot, so a download or a clear never touches it.
	/// </summary>
	public static class AccountPrompt
	{
		private const string k_AskedKey = "account.carry_asked";

		/// <summary>True when the menu should ask now.</summary>
		public static bool ShouldAsk()
		{
			if (Application.platform == RuntimePlatform.WebGLPlayer) return false;
			if (PlayerPrefs.HasKey(k_AskedKey) || AccountService.HasAccount) return false;

			return LocalSave.Export().IsEmpty;
		}

		/// <summary>Remembers that the question was shown (or no longer applies).</summary>
		public static void MarkAsked()
		{
			PlayerPrefs.SetInt(k_AskedKey, 1);
			PlayerPrefs.Save();
		}

		/// <summary>Forgets the answer so the question can be asked again (tests and the dev reset only).</summary>
		public static void Reset()
		{
			PlayerPrefs.DeleteKey(k_AskedKey);
			PlayerPrefs.Save();
		}
	}
}
