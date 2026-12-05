using Opoint8182.Building;
using UnityEditor;
using UnityEngine;

namespace Opoint8182.BuildingEditor
{
	/// <summary>Editor shortcut for the building collapse tuning asset (<c>Resources/BuildingCollapseTuning.asset</c>).</summary>
	public static class BuildingCollapseMenu
	{
		private const string k_AssetPath = "Assets/_Project/Resources/BuildingCollapseTuning.asset";

		[MenuItem("Tools/Building Collapse/Select Tuning")]
		private static void SelectTuning()
		{
			Selection.activeObject = CreateTuningIfMissing();
			EditorGUIUtility.PingObject(Selection.activeObject);
		}

		/// <summary>Returns the tuning asset, creating it with the default values only when it is missing (tuned values are kept).</summary>
		public static BuildingCollapseTuning CreateTuningIfMissing()
		{
			var asset = AssetDatabase.LoadAssetAtPath<BuildingCollapseTuning>(k_AssetPath);
			if (asset != null) return asset;

			asset = ScriptableObject.CreateInstance<BuildingCollapseTuning>();
			AssetDatabase.CreateAsset(asset, k_AssetPath);
			AssetDatabase.SaveAssets();
			Debug.Log($"[Collapse] created {k_AssetPath}");
			return asset;
		}
	}
}
