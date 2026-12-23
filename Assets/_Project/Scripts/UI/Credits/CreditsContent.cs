using Opoint8182.Share;
using UnityEngine;

namespace Opoint8182.UI
{
	public enum CreditsLinkKind
	{
		Normal,
		Support,
	}

	/// <summary>One link chip on the credits screen. An empty <see cref="Url"/> leaves the chip visible but inert.</summary>
	public readonly struct CreditsLink
	{
		public readonly string Label;
		public readonly string Url;
		public readonly CreditsLinkKind Kind;

		public CreditsLink(string label, string url, CreditsLinkKind kind = CreditsLinkKind.Normal)
		{
			Label = label;
			Url = url;
			Kind = kind;
		}
	}

	/// <summary>
	/// Everything the credits screen (mockup S10) shows, in one place, filled in for the Alpha release (Backlog and Alpha
	/// close-out Pass 5a). The version line is real. A link with an empty URL stays visible and does nothing when tapped; a
	/// link with an empty label is not shown.
	/// Use full URLs, or <c>mailto:</c> for the email chip.
	/// </summary>
	public static class CreditsContent
	{
		public const string HEADLINE = "MADE BY ONE PERSON";

		/// <summary>Shown as big lines, one label per entry.</summary>
		public static readonly string[] NameLines = { "TRIPLE A", "STUDIOS" };

		public const string BLURB = "Design, code, art, sound and every questionable physics decision.";

		// SUPPORT THE DEV points at the game's page on purpose: when the paid app exists, the page links to it, so this build never
		// needs to change. Swap in a store URL here only if the page stops being the hub. No email chip, by choice.
		public static readonly CreditsLink[] Links =
		{
			new("itch.io", "https://studio-triple-a.itch.io/"),
			new("Instagram", "https://www.instagram.com/studio_triple_a/"),
			new("YouTube", "https://www.youtube.com/@Studio_Triple_A"),
			new("X", "https://x.com/Studio_Triple_A"),
			new("PRIVACY POLICY", Opoint8182.Account.AccountLinks.PRIVACY_POLICY_URL),
			new("SUPPORT THE DEV", ShareCardData.GAME_URL, CreditsLinkKind.Support),
		};

		public const string THANKS_TITLE = "THANKS TO THE CRASH TEST CREW";

		public static readonly string[] Thanks =
		{
			"Captain Nemo · poy517us · Rudy",
			"samprusti · CypherPlays",
			"and everyone who asked \"How do I control this thing?\"",
		};

		public const string BUILT_WITH_TITLE = "BUILT WITH";

		// The two biggest art packs by name, the rest under one line. The sound effects are generated stand-ins (no music, by design).
		public static readonly string[] BuiltWith =
		{
			"Unity 6 · Unity Gaming Services (Leaderboards)",
			"Art: Mellow Fox Studios, Alstra Infinite",
			"and more from the Unity Asset Store",
			"Baloo 2 + Nunito (SIL Open Font License)",
			"Sound effects are placeholders for now",
		};

		public static string VersionLine => $"v{Application.version}";
	}
}
