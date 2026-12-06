namespace Opoint8182.UI
{
	/// <summary>
	/// The shop's fixed copy. There is no ownership or unlock system yet, so nothing can be bought or equipped: the
	/// PLANES tab shows the equipped plane (real, from its <see cref="PlaneDefinition"/>) and teaser cards for the planes
	/// the Beta shop milestone will bring.
	/// </summary>
	public static class ShopPlaceholderData
	{
		public const string FOOTNOTE =
			"Earn coins in practice and competitive runs, come back here for new gear (Skins available only for apps)";

		public const string BETA_TITLE = "COMING IN BETA";
		public const string BETA_BODY = "Hoard your coins, shop will open soon";

		/// <summary>Teaser cards next to the equipped one.</summary>
		public const int TEASER_COUNT = 3;
		public const string TEASER_NAME = "enter name here";
		public const string TEASER_LINE = "enter teaser line here";
		public const string TEASER_PILL = "patience is a virtue";
	}
}
