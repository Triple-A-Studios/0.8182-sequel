namespace Opoint8182.UI
{
	/// <summary>
	/// Static stand-ins for what the profile screen cannot get yet (UI/art pass, Pass 6c): the id.
	/// Nothing here is saved or earned. The coins are real since the Coin economy milestone (<see cref="Opoint8182.Coins.CoinWallet"/>).
	/// The equipped plane and the crash effect are real since the 3D art pass.
	/// The six stat tiles are real since that milestone's Pass 3 (<see cref="Opoint8182.Stats.PlayerStats"/>) and the badges since Pass 5 (<see cref="Opoint8182.Badges.BadgeCatalog"/>).
	/// The display name is the one live part, see <see cref="UiProfileState"/>.
	/// </summary>
	public static class ProfilePlaceholderData
	{
		public const string ID_LINE = "ID #2VULYCQUJ · no account";
	}
}
