namespace Opoint8182.Account
{
	/// <summary>What a sync has to do, see <see cref="SyncPlanner.Decide"/>.</summary>
	public enum SyncAction
	{
		/// <summary>Both sides already hold the same progress (nothing changed, or both changed to the same); the last-synced record is brought up to date.</summary>
		InSync,

		/// <summary>Only this device changed (or the cloud has no save): send the local progress.</summary>
		Upload,

		/// <summary>Only the cloud changed (or this device has nothing to lose): replace the local progress.</summary>
		Download,

		/// <summary>Both changed, or this device has progress that never met the cloud save: the player picks one.</summary>
		Conflict,

		/// <summary>The cloud save was written by a newer build: leave both sides alone.</summary>
		Blocked,
	}

	/// <summary>The outcome of <see cref="SyncPlanner.Decide"/> with the snapshots it read, so the caller does not parse twice.</summary>
	public readonly struct SyncPlan
	{
		public readonly SyncAction Action;

		/// <summary>The local progress and its canonical JSON.</summary>
		public readonly SaveSnapshot Local;
		public readonly string LocalJson;

		/// <summary>The cloud progress and its canonical JSON; both null when the cloud has no readable save.</summary>
		public readonly SaveSnapshot Cloud;
		public readonly string CloudJson;

		public SyncPlan(SyncAction action, SaveSnapshot local, string localJson, SaveSnapshot cloud, string cloudJson)
		{
			Action = action;
			Local = local;
			LocalJson = localJson;
			Cloud = cloud;
			CloudJson = cloudJson;
		}
	}

	/// <summary>
	/// The decision a sync makes, with no I/O so it can be checked on its own. It compares three snapshots as canonical JSON (an export
	/// is deterministic): the local progress, the cloud save and the last-synced one (the base, the save both sides agreed on last time).
	/// The cloud save and the base are parsed and written again first (<see cref="SaveSnapshot.FromJson"/>), never compared as received.
	/// <list type="bullet">
	/// <item>No readable cloud save: upload.</item>
	/// <item>Cloud save from a newer build: blocked, nothing is touched.</item>
	/// <item>Same progress on both sides: in sync.</item>
	/// <item>No base yet (this device has not met this cloud save): download when this device has nothing, upload when the cloud has nothing,
	/// else conflict.</item>
	/// <item>With a base: only local changed uploads, only cloud changed downloads, both changed is a conflict.</item>
	/// </list>
	/// </summary>
	public static class SyncPlanner
	{
		/// <param name="baseJson">The canonical JSON both sides agreed on at the last sync, or null when this device has never synced with this account.</param>
		/// <param name="local">The progress on this device.</param>
		/// <param name="cloudRaw">What the cloud save holds, or null when it has none.</param>
		public static SyncPlan Decide(string baseJson, SaveSnapshot local, string cloudRaw)
		{
			var localJson = local.ToJson();
			var cloud = SaveSnapshot.FromJson(cloudRaw);
			if (cloud != null && cloud.version < 1) cloud = null; // JSON that is not a snapshot (no format version)

			// A missing, empty or unreadable save is the same as none: the next upload replaces it.
			if (cloud == null) return new SyncPlan(SyncAction.Upload, local, localJson, null, null);
			if (cloud.version > LocalSave.FORMAT_VERSION) return new SyncPlan(SyncAction.Blocked, local, localJson, cloud, null);

			var cloudJson = cloud.ToJson();
			// The base is stored text, so it is written again like the cloud save: only the values count, not how an earlier sync or an
			// older build spelled them.
			baseJson = SaveSnapshot.FromJson(baseJson)?.ToJson();
			SyncAction action;
			if (cloudJson == localJson) action = SyncAction.InSync;
			else if (baseJson == null)
			{
				if (local.IsEmpty) action = SyncAction.Download;
				else if (cloud.IsEmpty) action = SyncAction.Upload;
				else action = SyncAction.Conflict;
			}
			else
			{
				var localChanged = localJson != baseJson;
				var cloudChanged = cloudJson != baseJson;
				if (localChanged && cloudChanged) action = SyncAction.Conflict;
				else if (localChanged) action = SyncAction.Upload;
				else if (cloudChanged) action = SyncAction.Download;
				else action = SyncAction.InSync; // unreachable: neither changed means local, cloud and base are equal
			}

			return new SyncPlan(action, local, localJson, cloud, cloudJson);
		}
	}
}
