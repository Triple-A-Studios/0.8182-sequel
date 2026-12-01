using Opoint8182.Coins;
using Opoint8182.Stats;
using UnityEditor;
using UnityEngine;

namespace Opoint8182.CoinsEditor
{
	/// <summary>Editor shortcuts for checking the coins, and for the tuning asset (<c>Resources/CoinTuning.asset</c>).</summary>
	public static class CoinMenu
	{
		private const string k_AssetPath = "Assets/_Project/Resources/CoinTuning.asset";

		[MenuItem("Tools/Coins/Log Coins")]
		private static void LogCoins() => Debug.Log($"[Coins] balance {CoinWallet.Balance}, lifetime collected {PlayerStats.CoinsCollected}");

		[MenuItem("Tools/Coins/Reset Coins")]
		private static void ResetCoins()
		{
			CoinWallet.Reset();
			PlayerStats.ResetCoinsCollected();
			Debug.Log("[Coins] balance and lifetime total reset (the other stats and the badges are untouched).");
			LogCoins();
		}

		[MenuItem("Tools/Coins/Select Tuning")]
		private static void SelectTuning()
		{
			Selection.activeObject = CreateTuningIfMissing();
			EditorGUIUtility.PingObject(Selection.activeObject);
		}

		/// <summary>Returns the tuning asset, creating it with the default values only when it is missing (tuned values are kept).</summary>
		public static CoinTuning CreateTuningIfMissing()
		{
			var asset = AssetDatabase.LoadAssetAtPath<CoinTuning>(k_AssetPath);
			if (asset != null) return asset;

			asset = ScriptableObject.CreateInstance<CoinTuning>();
			AssetDatabase.CreateAsset(asset, k_AssetPath);
			AssetDatabase.SaveAssets();
			Debug.Log($"[Coins] created {k_AssetPath}");
			return asset;
		}
	}
}
