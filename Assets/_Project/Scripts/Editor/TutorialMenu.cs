using Opoint8182.Tutorial;
using UnityEditor;
using UnityEngine;

namespace Opoint8182.TutorialEditor
{
	/// <summary>Test helpers for the How to Play offer and taunt.</summary>
	public static class TutorialMenu
	{
		[MenuItem("Tools/Tutorial/Offer On Next PLAY")]
		private static void ForceOffer()
		{
			TutorialProgress.ForceOffer();
			Debug.Log("[Tutorial] The next PLAY offers the tutorial (SKIP then turns the taunt on).");
		}

		[MenuItem("Tools/Tutorial/Reset")]
		private static void Reset()
		{
			TutorialProgress.Reset();
			Debug.Log("[Tutorial] Flags cleared.");
		}
	}
}
