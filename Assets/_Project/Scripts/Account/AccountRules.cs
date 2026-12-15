namespace Opoint8182.Account
{
	/// <summary>Why a username was refused by <see cref="AccountRules.CheckUsername"/>.</summary>
	public enum UsernameCheck
	{
		Ok,
		TooShort,
		TooLong,
		BadCharacter,
	}

	/// <summary>Why a password was refused by <see cref="AccountRules.CheckPassword"/>.</summary>
	public enum PasswordCheck
	{
		Ok,
		TooShort,
		TooLong,
		NeedsLowercase,
		NeedsUppercase,
		NeedsDigit,
		NeedsSymbol,
	}

	/// <summary>
	/// The username and password rules of Unity Authentication, checked on the device first so a mistake does not cost a request and the
	/// form can say what is wrong. The service has the last word (it also refuses a username that is taken). The username is not the
	/// display name: it is private and only used to sign in.
	/// </summary>
	public static class AccountRules
	{
		public const int USERNAME_MIN = 3;
		public const int USERNAME_MAX = 20;
		public const int PASSWORD_MIN = 8;
		public const int PASSWORD_MAX = 30;

		/// <summary>Letters (A to Z), digits and the symbols <c>.</c> <c>-</c> <c>_</c> <c>@</c>, 3 to 20 characters. Unity ignores the case.</summary>
		public static UsernameCheck CheckUsername(string username)
		{
			var length = username?.Length ?? 0;
			if (length < USERNAME_MIN) return UsernameCheck.TooShort;
			if (length > USERNAME_MAX) return UsernameCheck.TooLong;

			foreach (var c in username)
			{
				var letter = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z';
				var digit = c is >= '0' and <= '9';
				if (!letter && !digit && c != '.' && c != '-' && c != '_' && c != '@') return UsernameCheck.BadCharacter;
			}

			return UsernameCheck.Ok;
		}

		/// <summary>8 to 30 characters with a lowercase letter, an uppercase letter, a digit and a symbol (anything that is not a letter, a digit or a space).</summary>
		public static PasswordCheck CheckPassword(string password)
		{
			var length = password?.Length ?? 0;
			if (length < PASSWORD_MIN) return PasswordCheck.TooShort;
			if (length > PASSWORD_MAX) return PasswordCheck.TooLong;

			bool lower = false, upper = false, digit = false, symbol = false;
			foreach (var c in password)
			{
				if (c is >= 'a' and <= 'z') lower = true;
				else if (c is >= 'A' and <= 'Z') upper = true;
				else if (c is >= '0' and <= '9') digit = true;
				else if (!char.IsWhiteSpace(c) && !char.IsLetterOrDigit(c)) symbol = true;
			}

			if (!lower) return PasswordCheck.NeedsLowercase;
			if (!upper) return PasswordCheck.NeedsUppercase;
			if (!digit) return PasswordCheck.NeedsDigit;
			return symbol ? PasswordCheck.Ok : PasswordCheck.NeedsSymbol;
		}
	}
}
