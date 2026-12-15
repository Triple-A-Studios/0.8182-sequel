using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Opoint8182.Common
{
	/// <summary>
	/// The C# half of keeping a web save across uploads (Cloud save Pass 1; the copy itself is
	/// <c>Plugins/WebGL/KeepWebSave.jspre</c>, which runs before Unity reads PlayerPrefs). It marks the save folder as this
	/// game's, so a later upload may copy it, and drops a save that was copied from the other kind of build: a test save
	/// must not reach a release build. The marker reads <c>time|kind|folder</c>.
	/// </summary>
	public static class WebSaveMarker
	{
		private const string k_MarkerFile = "opoint8182.save";

		/// <summary>What happened at this launch, for the log and the dev spike overlay.</summary>
		public static string LastResult { get; private set; } = "not a web player";

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void RunAtLaunch()
		{
#if UNITY_WEBGL && !UNITY_EDITOR
			try
			{
				var kind = Debug.isDebugBuild ? "dev" : "release";
				LastResult = Stamp(Application.persistentDataPath, kind, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), out var drop);
				if (drop)
				{
					PlayerPrefs.DeleteAll();
					PlayerPrefs.Save();
				}
			}
			catch (Exception e)
			{
				LastResult = $"failed: {e.GetType().Name}: {e.Message}";
			}

			Debug.Log($"[WebSaveMarker] {LastResult} ({Application.persistentDataPath})");
#endif
		}

		/// <summary>
		/// Reads <paramref name="folder"/>'s marker, then stamps it for this launch. <paramref name="drop"/> is true when the
		/// save there was copied from a build of another kind. Plain file work, so the Editor can check it.
		/// </summary>
		public static string Stamp(string folder, string kind, long nowUnixMs, out bool drop)
		{
			Directory.CreateDirectory(folder);
			var marker = Path.Combine(folder, k_MarkerFile);
			var name = Path.GetFileName(folder.TrimEnd('/', '\\'));
			var result = "new address, no earlier save";
			drop = false;

			if (File.Exists(marker))
			{
				var parts = File.ReadAllText(marker).Split('|');
				var copied = parts.Length == 3 && parts[2] != name;
				drop = copied && parts[1] != kind;

				if (!copied) result = "same address as before";
				else if (drop) result = $"new address, a {parts[1]} save was copied and dropped";
				else result = $"new address, save copied from {parts[2]}";
			}

			File.WriteAllText(marker, string.Join("|", nowUnixMs.ToString(CultureInfo.InvariantCulture), kind, name));
			return result;
		}
	}
}
