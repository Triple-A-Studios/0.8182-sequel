using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Opoint8182.Daily;
using Opoint8182.Server;
using PrimeTween;
using TripleA.Utils.Singletons;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Exceptions;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

namespace Opoint8182.Leaderboard
{
	public enum ServiceState
	{
		Idle,
		Initializing,
		Ready,
		Failed
	}

	/// <summary>The two live boards: the weekly one (resets Monday 00:00 UTC, archived) and the all-time one.</summary>
	public enum LeaderboardBoard
	{
		Weekly,
		AllTime
	}

	/// <summary>Up is a new placement or a better rank. A worse rank is never reported as Down: it shows the rank alone.</summary>
	public enum RankTrend
	{
		Up,
		Same
	}

	/// <summary>Why a submit did not go through, so Game Over can say the right thing and offer a retry only when one can help.</summary>
	/// <summary>How <see cref="LeaderboardService.SetPlayerNameAsync"/> ended.</summary>
	public enum NameSyncResult
	{
		/// <summary>The service now has the name.</summary>
		Synced,

		/// <summary>The service refused the name for good (retrying cannot help).</summary>
		Rejected,

		/// <summary>Offline, timed out or any other error: try again later.</summary>
		Failed,
	}

	public enum SubmitFailure
	{
		None,

		/// <summary>Offline, timed out or a server error: the ticket is still valid, a retry can work.</summary>
		Retryable,

		/// <summary>The server refused the score (ticket missing, used or expired, or an implausible score): a retry cannot help.</summary>
		NotAccepted,

		/// <summary>No ticket to send it with (a game scene opened on its own): there is no leaderboard for this run.</summary>
		Unavailable
	}

	public readonly struct SubmitResult
	{
		public readonly bool Success;
		/// <summary>1-based rank for display (UGS ranks are zero-based).</summary>
		public readonly int Rank;
		public readonly int Score;
		public readonly RankTrend Trend;
		/// <summary>
		/// True when the run did not beat the player's stored weekly best, so nothing was sent for the weekly board:
		/// <see cref="Rank"/> and <see cref="Score"/> are then the last known weekly ones (rank 0 if there are none) and the
		/// trend is Same.
		/// </summary>
		public readonly bool Skipped;

		/// <summary>Why it failed when <see cref="Success"/> is false.</summary>
		public readonly SubmitFailure Failure;

		public SubmitResult(bool success, int rank, int score, RankTrend trend, bool skipped = false, SubmitFailure failure = SubmitFailure.None)
		{
			Success = success;
			Rank = rank;
			Score = score;
			Trend = trend;
			Skipped = skipped;
			Failure = failure;
		}

		public static SubmitResult Failed => new(false, 0, 0, RankTrend.Same, false, SubmitFailure.Retryable);

		public static SubmitResult NotAccepted => new(false, 0, 0, RankTrend.Same, false, SubmitFailure.NotAccepted);

		public static SubmitResult Unavailable => new(false, 0, 0, RankTrend.Same, false, SubmitFailure.Unavailable);
	}

	public readonly struct LeaderboardRow
	{
		/// <summary>1-based rank for display.</summary>
		public readonly int Rank;
		/// <summary>The name without Unity's "#1234" tag, and without angle brackets (the UI draws names as rich text).</summary>
		public readonly string Name;

		/// <summary>Unity's "#1234" uniqueness tag of the name ("" for none); the UI draws it muted beside <see cref="Name"/>.</summary>
		public readonly string Tag;

		public readonly int Score;
		public readonly bool IsSelf;

		public LeaderboardRow(int rank, string name, int score, bool isSelf)
		{
			Rank = rank;
			SplitName(name, out Name, out Tag);
			Score = score;
			IsSelf = isSelf;
		}

		/// <summary>
		/// Unity Authentication appends "#1234" to every player name to keep them unique. Splits a raw name into the name and that tag
		/// (empty when there is none), and drops angle brackets from the name: names are drawn as rich text and come from other players.
		/// </summary>
		public static void SplitName(string raw, out string name, out string tag)
		{
			name = raw ?? string.Empty;
			tag = string.Empty;

			var hash = name.LastIndexOf('#');
			if (hash > 0 && hash < name.Length - 1)
			{
				var digits = true;
				for (var i = hash + 1; i < name.Length; i++)
				{
					if (name[i] < '0' || name[i] > '9') digits = false;
				}

				if (digits)
				{
					tag = name.Substring(hash);
					name = name.Substring(0, hash);
				}
			}

			name = name.Replace("<", string.Empty).Replace(">", string.Empty);
		}
	}

	public readonly struct TopScoresResult
	{
		public readonly bool Success;
		public readonly IReadOnlyList<LeaderboardRow> Rows;
		/// <summary>The player's own row, only when it is not already inside <see cref="Rows"/>; null if they have no entry yet.</summary>
		public readonly LeaderboardRow? Self;
		/// <summary>How many players have an entry on the board (the "of N pilots" number); 0 when the board is empty or the count is unknown.</summary>
		public readonly int Total;

		public TopScoresResult(bool success, IReadOnlyList<LeaderboardRow> rows, LeaderboardRow? self, int total = 0)
		{
			Success = success;
			Rows = rows;
			Self = self;
			Total = total;
		}

		public static TopScoresResult Failed => new(false, Array.Empty<LeaderboardRow>(), null);
	}

	/// <summary>One closed week of the weekly board.</summary>
	public readonly struct ArchivedWeek
	{
		/// <summary>The version ID to pass to the archive calls. Only ever use IDs that came from <see cref="WeeklyVersions"/>.</summary>
		public readonly string Id;
		public readonly DateTime StartUtc;
		public readonly DateTime EndUtc;

		public ArchivedWeek(string id, DateTime startUtc, DateTime endUtc)
		{
			Id = id;
			StartUtc = startUtc;
			EndUtc = endUtc;
		}
	}

	/// <summary>The weekly board's version info from one <c>GetVersionsAsync</c> call: the live version, the next reset and the newest closed weeks.</summary>
	public readonly struct WeeklyVersions
	{
		public readonly bool Success;
		public readonly string LiveVersionId;
		/// <summary>When the live version closes (the Monday 00:00 UTC reset); null if the board reports none.</summary>
		public readonly DateTime? NextResetUtc;
		public readonly int TotalArchived;
		/// <summary>Newest first, at most <see cref="LeaderboardService.ArchivedWeeksLimit"/>.</summary>
		public readonly IReadOnlyList<ArchivedWeek> Archived;

		public WeeklyVersions(bool success, string liveVersionId, DateTime? nextResetUtc, int totalArchived, IReadOnlyList<ArchivedWeek> archived)
		{
			Success = success;
			LiveVersionId = liveVersionId;
			NextResetUtc = nextResetUtc;
			TotalArchived = totalArchived;
			Archived = archived;
		}

		public static WeeklyVersions Failed => new(false, null, null, 0, Array.Empty<ArchivedWeek>());
	}

	/// <summary>
	/// Thin wrapper over Unity Leaderboards (UGS) with anonymous sign-in. Two boards: weekly (Best Score, resets
	/// Monday 00:00 UTC, archived) and all-time. Submits a run's score (skipping boards it cannot improve) and reports
	/// the player's weekly rank plus its trend vs. their previous entry this week, reads the live
	/// boards and the weekly version info, with a short in-memory cache so screens never cost a call per open.
	/// Never throws to callers; failures come back as <see cref="SubmitResult.Success"/> == false.
	/// Look it up with <c>TryGetInstance()</c> so scenes opened without Bootstrap degrade quietly.
	/// </summary>
	public class LeaderboardService : PersistentSingleton<LeaderboardService>
	{
		private const string k_LogPrefix = "[LeaderboardService] ";

		// The local, soft copy of the player's best per board (clearing storage only costs a redundant submit), used to skip
		// submits that cannot improve it. The weekly best is only valid for the version it was set in.
		private const string k_WeeklyBestKey = "lb_weekly_best";
		private const string k_WeeklyVersionKey = "lb_weekly_version";
		private const string k_WeeklyRankKey = "lb_weekly_rank";
		private const string k_AllTimeBestKey = "lb_alltime_best";

		// Keys of the old daily board (rank + UTC date), removed on startup.
		private const string k_OldRankKey = "lb_last_rank";
		private const string k_OldDateKey = "lb_last_utc_date";

		/// <summary>How many closed weeks the leaderboard screen can step back through (a display limit: the archives keep accumulating).</summary>
		public const int ArchivedWeeksLimit = 4;

		/// <summary>How many rows of a closed week are read (the results screen shows the first 5, the leaderboard screen all of them).</summary>
		public const int ArchivedRowsLimit = 10;

		// A device clock running ahead of the server would make the cached versions look stale at once and cost a call on
		// every use; a result fetched after its own reset time already passed locally is reused for this long instead.
		private static readonly TimeSpan m_S_SkewReuse = TimeSpan.FromMinutes(5);

		// Live boards are re-read at most this often; archives never change, so the versions result lives until the next reset.
		private const float k_LiveCacheSeconds = 90f;

		// The Unity Gaming Services environment the game talks to follows the build type (Daily play structure Pass 9b): the Editor and
		// Development Builds use the development one, so testing never touches the real boards, and release builds use the release one.
		// Empty = the project's default environment. Everything (boards, scripts, access policy, Cloud Save data) is per environment.
		[SerializeField] private string m_developmentEnvironmentName = "dev";
		[SerializeField] private string m_releaseEnvironmentName = "production";
		[SerializeField] private string m_weeklyBoardId = "weekly_scores";
		[SerializeField] private string m_allTimeBoardId = "alltime_scores";
		[SerializeField] private float m_requestTimeoutSeconds = 10f;

		private sealed class TopCacheEntry
		{
			public Task<TopScoresResult> Task;
			public float StoredAt;
		}

		private readonly Dictionary<(LeaderboardBoard board, int limit), TopCacheEntry> m_topCache = new();
		private Task<WeeklyVersions> m_versionsTask;
		private DateTime m_versionsFetchedAtUtc;
		// Closed weeks never change, so a read of one lasts the whole session (no TTL, not touched by a submit).
		private readonly Dictionary<string, Task<TopScoresResult>> m_archiveCache = new();
		private Task m_readyTask;

		/// <summary>The Unity Gaming Services environment this build talks to (chosen by <see cref="ResolveEnvironmentName"/>).</summary>
		public string EnvironmentName => ResolveEnvironmentName(Application.isEditor || Debug.isDebugBuild, m_developmentEnvironmentName, m_releaseEnvironmentName);

		/// <summary>The development environment for the Editor and Development Builds, the release one for everything else.</summary>
		public static string ResolveEnvironmentName(bool developmentBuild, string developmentName, string releaseName) =>
			developmentBuild ? developmentName : releaseName;

		public ServiceState State { get; private set; } = ServiceState.Idle;
		public event Action<ServiceState> StateChanged;

		private async void Start()
		{
			PlayerPrefs.DeleteKey(k_OldRankKey);
			PlayerPrefs.DeleteKey(k_OldDateKey);

			try
			{
				await EnsureReadyAsync();
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"Startup sign-in failed, will retry on next use: {e.GetType().Name}: {e.Message}");
			}
		}

		/// <summary>Idempotent: initializes UGS and signs in anonymously. Concurrent callers share one in-flight attempt; a failed attempt is retried on the next call.</summary>
		public Task EnsureReadyAsync()
		{
			if (State == ServiceState.Ready) return Task.CompletedTask;
			if (m_readyTask == null || State == ServiceState.Failed) m_readyTask = InitializeAsync();
			return m_readyTask;
		}

		/// <summary>
		/// Submits a finished competitive run's score through the server (Daily play structure Pass 7): the <c>SubmitScore</c> script checks it
		/// against the ticket <see cref="DailyPlay.BeginRunAsync"/> kept and writes both boards itself; the access policy denies the client's own
		/// writes. The score is only sent when it beats the player's stored weekly best (keyed to the live weekly version, so a new week starts
		/// from none); a run that does not comes back as <see cref="SubmitResult.Skipped"/> with the last known weekly rank, nothing is called
		/// and its ticket stays unused. A failed or refused submit changes nothing stored, so a retry sends it again. With no ticket (a game scene
		/// opened on its own) the result is <see cref="SubmitFailure.Unavailable"/>.
		/// </summary>
		public async Task<SubmitResult> SubmitScoreAsync(int score)
		{
			if (score <= 0) return SubmitResult.Failed;

			var ticketId = DailyPlay.CurrentTicketId;
			if (string.IsNullOrEmpty(ticketId)) return SubmitResult.Unavailable;
			if (IsOffline()) return SubmitResult.Failed;

			try
			{
				// One call per session (and per reset); a failure only means the week check is skipped and the stored values are trusted.
				var versions = await GetWeeklyVersionsAsync();
				string liveVersion = versions.Success ? versions.LiveVersionId : null;
				bool sameWeek = liveVersion == null || PlayerPrefs.GetString(k_WeeklyVersionKey, string.Empty) == liveVersion;
				int weeklyBest = sameWeek ? PlayerPrefs.GetInt(k_WeeklyBestKey, 0) : 0;
				int weeklyRank = sameWeek ? PlayerPrefs.GetInt(k_WeeklyRankKey, 0) : 0;

				if (!ShouldSubmit(score, weeklyBest)) return new SubmitResult(true, weeklyRank, weeklyBest, RankTrend.Same, true);

				var reply = await DailyServer.SubmitScoreAsync(ticketId, score);
				if (reply.Status == SubmitStatus.Rejected) return SubmitResult.NotAccepted;
				if (reply.Status != SubmitStatus.Ok) return SubmitResult.Failed;

				// The server's bests win over the local ones, so a wiped or stale local best corrects itself.
				var trend = Compare(weeklyRank > 0, weeklyRank, reply.WeeklyRank);
				PlayerPrefs.SetInt(k_WeeklyBestKey, reply.WeeklyScore);
				PlayerPrefs.SetInt(k_WeeklyRankKey, reply.WeeklyRank);
				if (liveVersion != null) PlayerPrefs.SetString(k_WeeklyVersionKey, liveVersion);
				if (reply.AllTimeScore > 0) PlayerPrefs.SetInt(k_AllTimeBestKey, reply.AllTimeScore);
				PlayerPrefs.Save();
				InvalidateLiveBoards();
				return new SubmitResult(true, reply.WeeklyRank, reply.WeeklyScore, trend);
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"Submit failed: {e.GetType().Name}: {e.Message}");
				return SubmitResult.Failed;
			}
		}

		/// <summary>
		/// Whether this player has ever submitted a ranked run on this device (a stored best above zero on either board).
		/// Soft like the stored bests themselves: clearing storage resets it.
		/// </summary>
		public static bool HasEverRanked() => PlayerPrefs.GetInt(k_WeeklyBestKey, 0) > 0 || PlayerPrefs.GetInt(k_AllTimeBestKey, 0) > 0;

		/// <summary>
		/// The player's all-time best as last stored on this device (set from the server's reply to a submit), 0 when there is none.
		/// Game Over compares a run with it for NEW BEST! / YOUR BEST. Soft like the other stored bests: clearing storage resets it.
		/// </summary>
		public static int StoredAllTimeBest => PlayerPrefs.GetInt(k_AllTimeBestKey, 0);

		// The player whose all-time entry was already read this session.
		private string m_ownBestReadFor;

		/// <summary>
		/// Reads the signed-in player's own all-time entry and raises <see cref="StoredAllTimeBest"/> to it, once per player per session
		/// (again after <see cref="ClearAccountCaches"/>). For an account signed in on a device that never submitted its best (backlog #72).
		/// True when the stored best went up. Never throws; a failed read is tried again at the next call.
		/// </summary>
		public async Task<bool> RefreshStoredAllTimeBestAsync()
		{
			if (IsOffline()) return false;

			return await WithTimeout(async attempt =>
			{
				try
				{
					await EnsureReadyAsync();
					var playerId = AuthenticationService.Instance.PlayerId;
					if (m_ownBestReadFor == playerId) return false;

					var row = await TryGetOwnRowAsync(m_allTimeBoardId);
					if (attempt.TimedOut || playerId != AuthenticationService.Instance.PlayerId) return false;

					m_ownBestReadFor = playerId;
					if (!row.HasValue || row.Value.Score <= StoredAllTimeBest) return false;

					PlayerPrefs.SetInt(k_AllTimeBestKey, row.Value.Score);
					PlayerPrefs.Save();
					return true;
				}
				catch (Exception e)
				{
					Debug.LogWarning(k_LogPrefix + $"Fetch own best failed: {e.GetType().Name}: {e.Message}");
					return false;
				}
			}, false);
		}

		/// <summary>
		/// Forgets the stored bests and rank (and the old daily board's keys). They belong to the signed-in player and gate which scores are
		/// sent, so they must go when the player changes: left behind they would stop a new account's scores from ever being submitted.
		/// </summary>
		public static void ClearStoredBests()
		{
			PlayerPrefs.DeleteKey(k_WeeklyBestKey);
			PlayerPrefs.DeleteKey(k_WeeklyVersionKey);
			PlayerPrefs.DeleteKey(k_WeeklyRankKey);
			PlayerPrefs.DeleteKey(k_AllTimeBestKey);
			PlayerPrefs.DeleteKey(k_OldRankKey);
			PlayerPrefs.DeleteKey(k_OldDateKey);
			PlayerPrefs.Save();
		}

		/// <summary>
		/// Drops what this session read for the previous player: the live and archived board reads (their rows mark "self") and the name tag.
		/// The weekly versions are the same for everyone and stay.
		/// </summary>
		public void ClearAccountCaches()
		{
			m_topCache.Clear();
			m_archiveCache.Clear();
			PlayerNameTag = string.Empty;
			m_ownBestReadFor = null;
		}

		/// <summary>True when a score can improve the stored best, so a submit is worth a call.</summary>
		public static bool ShouldSubmit(int score, int storedBest) => score > storedBest;

		/// <summary>The weekly board's top scores; the same as <c>GetTopScoresAsync(LeaderboardBoard.Weekly, limit)</c>.</summary>
		public Task<TopScoresResult> GetTopScoresAsync(int limit = 10) => GetTopScoresAsync(LeaderboardBoard.Weekly, limit);

		/// <summary>
		/// Fetches the top <paramref name="limit"/> entries of a live board plus the player's own row when it falls outside
		/// them, and the board's entry count. A successful result is reused for <see cref="k_LiveCacheSeconds"/> and
		/// concurrent callers share one request; a failure is never cached, so a retry asks again.
		/// </summary>
		public Task<TopScoresResult> GetTopScoresAsync(LeaderboardBoard board, int limit = 10)
		{
			if (IsOffline()) return Task.FromResult(TopScoresResult.Failed);

			var key = (board, limit);
			if (m_topCache.TryGetValue(key, out var cached)
			    && (!cached.Task.IsCompleted || Time.realtimeSinceStartup - cached.StoredAt < k_LiveCacheSeconds))
			{
				return cached.Task;
			}

			var entry = new TopCacheEntry { StoredAt = Time.realtimeSinceStartup };
			entry.Task = FetchTopScoresAsync(key, entry);
			m_topCache[key] = entry;
			return entry.Task;
		}

		/// <summary>Drops the cached live-board reads, so the next open fetches fresh (called after a successful submit).</summary>
		public void InvalidateLiveBoards() => m_topCache.Clear();

		private async Task<TopScoresResult> FetchTopScoresAsync((LeaderboardBoard board, int limit) key, TopCacheEntry entry)
		{
			var result = await WithTimeout(_ => GetTopScoresCoreAsync(BoardId(key.board), key.limit), TopScoresResult.Failed);
			entry.StoredAt = Time.realtimeSinceStartup;
			if (!result.Success && m_topCache.TryGetValue(key, out var current) && current == entry) m_topCache.Remove(key);
			return result;
		}

		private async Task<TopScoresResult> GetTopScoresCoreAsync(string boardId, int limit)
		{
			try
			{
				await EnsureReadyAsync();
				string selfId = AuthenticationService.Instance.PlayerId;
				var page = await LeaderboardsService.Instance.GetScoresAsync(boardId, new GetScoresOptions { Limit = limit });

				var rows = new List<LeaderboardRow>(page.Results.Count);
				bool selfInTop = false;
				foreach (var entry in page.Results)
				{
					bool isSelf = entry.PlayerId == selfId;
					selfInTop |= isSelf;
					rows.Add(ToRow(entry, isSelf));
				}

				LeaderboardRow? self = selfInTop ? null : await TryGetOwnRowAsync(boardId);
				return new TopScoresResult(true, rows, self, page.Total);
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"Fetch top scores ({boardId}) failed: {e.GetType().Name}: {e.Message}");
				return TopScoresResult.Failed;
			}
		}

		/// <summary>
		/// A closed week of the weekly board: its top <see cref="ArchivedRowsLimit"/> rows, the entry count (<c>Total</c>, 0
		/// when nobody played) and the player's own row when it is outside them (<c>Self</c>; null for a week they did not
		/// play, which is not an error). Only pass ids from <see cref="GetWeeklyVersionsAsync"/>. A successful read is kept for
		/// the session and served even offline; concurrent callers share one request; a failure is not kept. Two calls per week.
		/// </summary>
		public Task<TopScoresResult> GetArchivedWeekAsync(string versionId)
		{
			if (string.IsNullOrEmpty(versionId)) return Task.FromResult(TopScoresResult.Failed);
			if (m_archiveCache.TryGetValue(versionId, out var cached)) return cached;
			if (IsOffline()) return Task.FromResult(TopScoresResult.Failed);

			var task = FetchArchivedWeekAsync(versionId);
			m_archiveCache[versionId] = task;
			return task;
		}

		private async Task<TopScoresResult> FetchArchivedWeekAsync(string versionId)
		{
			var result = await WithTimeout(_ => GetArchivedWeekCoreAsync(versionId), TopScoresResult.Failed);
			if (!result.Success) m_archiveCache.Remove(versionId);
			return result;
		}

		private async Task<TopScoresResult> GetArchivedWeekCoreAsync(string versionId)
		{
			try
			{
				await EnsureReadyAsync();
				string selfId = AuthenticationService.Instance.PlayerId;

				// Both reads start together (no threads: WebGL-safe); the own entry is only used when the player is outside the rows.
				var pageTask = LeaderboardsService.Instance.GetVersionScoresAsync(m_weeklyBoardId, versionId,
					new GetVersionScoresOptions { Limit = ArchivedRowsLimit });
				var ownTask = TryGetOwnArchivedRowAsync(versionId);
				await Task.WhenAll(pageTask, ownTask);

				var page = pageTask.Result;
				var rows = new List<LeaderboardRow>();
				bool selfInRows = false;
				if (page.Results != null)
				{
					foreach (var entry in page.Results)
					{
						bool isSelf = entry.PlayerId == selfId;
						selfInRows |= isSelf;
						rows.Add(ToRow(entry, isSelf));
					}
				}

				return new TopScoresResult(true, rows, selfInRows ? null : ownTask.Result, page.Total);
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"Fetch archived week {versionId} failed: {e.GetType().Name}: {e.Message}");
				return TopScoresResult.Failed;
			}
		}

		// EntryNotFound (27009) means the player did not play that week; any other failure is a real error.
		private async Task<LeaderboardRow?> TryGetOwnArchivedRowAsync(string versionId)
		{
			try
			{
				var entry = await LeaderboardsService.Instance.GetVersionPlayerScoreAsync(m_weeklyBoardId, versionId);
				return new LeaderboardRow(entry.Rank + 1, entry.PlayerName, (int)entry.Score, true);
			}
			catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.EntryNotFound)
			{
				return null;
			}
		}

		/// <summary>
		/// The weekly board's version info: the live version ID (what the stored weekly best is keyed to), the next reset
		/// and the newest <see cref="ArchivedWeeksLimit"/> closed weeks. One call, reused until the reset time passes (a
		/// closed week is then fetched again). A failure is not cached.
		/// </summary>
		public Task<WeeklyVersions> GetWeeklyVersionsAsync()
		{
			if (IsOffline()) return Task.FromResult(WeeklyVersions.Failed);

			if (m_versionsTask != null && (!m_versionsTask.IsCompleted || IsVersionsCurrent(m_versionsTask.Result, m_versionsFetchedAtUtc)))
			{
				return m_versionsTask;
			}

			m_versionsTask = FetchVersionsAsync();
			return m_versionsTask;
		}

		// Current until the reset time passes. If the device clock says it already passed when the result was fetched (and the
		// server still reported that same reset), the clock is ahead: keep the result for a few minutes instead of refetching on every use.
		private static bool IsVersionsCurrent(WeeklyVersions versions, DateTime fetchedAtUtc)
		{
			if (!versions.Success) return false;
			if (!versions.NextResetUtc.HasValue) return true;

			var nextReset = versions.NextResetUtc.Value;
			var now = DateTime.UtcNow;
			if (now < nextReset) return true;
			return fetchedAtUtc >= nextReset && now - fetchedAtUtc < m_S_SkewReuse;
		}

		private async Task<WeeklyVersions> FetchVersionsAsync()
		{
			var versions = await WithTimeout(_ => GetVersionsCoreAsync(), WeeklyVersions.Failed);
			m_versionsFetchedAtUtc = DateTime.UtcNow;
			return versions;
		}

		private async Task<WeeklyVersions> GetVersionsCoreAsync()
		{
			try
			{
				await EnsureReadyAsync();
				var versions = await LeaderboardsService.Instance.GetVersionsAsync(m_weeklyBoardId,
					new GetVersionsOptions { Limit = ArchivedWeeksLimit });

				var archived = new List<ArchivedWeek>(versions.Results.Count);
				foreach (var version in versions.Results)
				{
					archived.Add(new ArchivedWeek(version.Id, version.Start.ToUniversalTime(), version.End.ToUniversalTime()));
				}

				// The model's NextReset is a plain DateTime: unset (a board with no schedule) reads as its default.
				DateTime? nextReset = versions.NextReset == default ? null : versions.NextReset.ToUniversalTime();
				return new WeeklyVersions(true, versions.VersionId, nextReset, versions.TotalArchivedVersions, archived);
			}
			catch (Exception e)
			{
				Debug.LogWarning(k_LogPrefix + $"Fetch weekly versions failed: {e.GetType().Name}: {e.Message}");
				return WeeklyVersions.Failed;
			}
		}

		private string BoardId(LeaderboardBoard board) => board == LeaderboardBoard.AllTime ? m_allTimeBoardId : m_weeklyBoardId;

		/// <summary>A first entry in the week is Up (new placement), a lower rank number is Up; anything else, a worse rank included, is Same (never shown as a drop).</summary>
		public static RankTrend Compare(bool hasPrevious, int previousRank, int newRank)
		{
			return !hasPrevious || newRank < previousRank ? RankTrend.Up : RankTrend.Same;
		}

		/// <summary>The "#1234" tag Unity gave the player's name at the last <see cref="SetPlayerNameAsync"/> or <see cref="FetchPlayerNameTagAsync"/> ("" for none).</summary>
		public string PlayerNameTag { get; private set; } = string.Empty;

		/// <summary>Reads the player's current "#1234" tag from Unity Authentication (one call). Returns false when it could not be read.</summary>
		public async Task<bool> FetchPlayerNameTagAsync()
		{
			if (IsOffline()) return false;

			return await WithTimeout(async attempt =>
			{
				try
				{
					await EnsureReadyAsync();
					var full = await AuthenticationService.Instance.GetPlayerNameAsync(false);
					LeaderboardRow.SplitName(full, out _, out var tag);
					PlayerNameTag = tag;
					return true;
				}
				catch (Exception e)
				{
					Debug.LogWarning(k_LogPrefix + $"Fetch player name failed: {e.GetType().Name}: {e.Message}");
					return false;
				}
			}, false);
		}

		/// <summary>
		/// Sets the signed-in player's name in Unity Authentication, which is what the boards show (Player profile & run stats Pass 4).
		/// Signs in first, fails fast offline and gives up after the request timeout. The service adds its own "#1234" suffix.
		/// </summary>
		public async Task<NameSyncResult> SetPlayerNameAsync(string name)
		{
			if (IsOffline()) return NameSyncResult.Failed;

			var result = await WithTimeout(async attempt =>
			{
				try
				{
					await EnsureReadyAsync();
					var full = await AuthenticationService.Instance.UpdatePlayerNameAsync(name);
					LeaderboardRow.SplitName(full, out _, out var tag);
					PlayerNameTag = tag;
					return NameSyncResult.Synced;
				}
				catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.InvalidParameters)
				{
					Debug.LogWarning(k_LogPrefix + $"The service refused the player name '{name}': {e.Message}");
					return NameSyncResult.Rejected;
				}
				catch (Exception e)
				{
					Debug.LogWarning(k_LogPrefix + $"Set player name failed: {e.GetType().Name}: {e.Message}");
					return NameSyncResult.Failed;
				}
			}, NameSyncResult.Failed);

			// The boards carry the name, so the cached reads are stale now.
			if (result == NameSyncResult.Synced) InvalidateLiveBoards();
			return result;
		}

		/// <summary>
		/// Calls a Cloud Code script as the signed-in player (Daily play structure Pass 7, <c>Assets/_Project/CloudCode</c>): signs in first,
		/// fails fast when the device is offline and gives up after the request timeout. Returns the script's result object, or null when
		/// the call could not be made or failed (the reason is logged); a script's own refusal ("ok": false) comes back as that object.
		/// </summary>
		public async Task<JToken> CallServerAsync(string endpoint, Dictionary<string, object> args = null)
		{
			if (IsOffline()) return null;

			return await WithTimeout<JToken>(async _ =>
			{
				try
				{
					await EnsureReadyAsync();
					return await CloudCodeService.Instance.CallEndpointAsync<JToken>(endpoint, args ?? new Dictionary<string, object>());
				}
				catch (Exception e)
				{
					Debug.LogWarning(k_LogPrefix + $"Server call {endpoint} failed: {e.GetType().Name}: {e.Message}");
					return null;
				}
			}, null);
		}

		private async Task InitializeAsync()
		{
			SetState(ServiceState.Initializing);
			try
			{
				if (UnityServices.State != ServicesInitializationState.Initialized)
				{
					var options = new InitializationOptions();
					var environment = EnvironmentName;
					if (!string.IsNullOrEmpty(environment)) options.SetEnvironmentName(environment);
					Debug.Log(k_LogPrefix + "Unity Gaming Services environment: " + (string.IsNullOrEmpty(environment) ? "(project default)" : environment));
					await UnityServices.InitializeAsync(options);
				}
				if (!AuthenticationService.Instance.IsSignedIn)
					await AuthenticationService.Instance.SignInAnonymouslyAsync();
				SetState(ServiceState.Ready);
			}
			catch
			{
				SetState(ServiceState.Failed);
				throw;
			}
		}

		// Skips the request entirely when the device reports no connectivity, so the UI fails fast
		// instead of waiting on a hanging request.
		private static bool IsOffline()
		{
			return Application.internetReachability == NetworkReachability.NotReachable;
		}

		private sealed class Attempt
		{
			public bool TimedOut;
		}

		/// <summary>
		/// Races <paramref name="operation"/> against <see cref="m_requestTimeoutSeconds"/>, returning
		/// <paramref name="onTimeout"/> if the timer wins. The timer is PrimeTween's <c>Tween.Delay</c>, which runs
		/// off PrimeTween's update loop (no threads), so it works on WebGL where <c>Task.Delay</c> does not.
		/// The abandoned operation keeps running; it is told it timed out via <see cref="Attempt"/> so it skips side effects.
		/// </summary>
		private async Task<T> WithTimeout<T>(Func<Attempt, Task<T>> operation, T onTimeout)
		{
			var attempt = new Attempt();
			var timeoutSource = new TaskCompletionSource<T>();
			Tween timer = Tween.Delay(m_requestTimeoutSeconds, () =>
			{
				attempt.TimedOut = true;
				timeoutSource.TrySetResult(onTimeout);
			}, useUnscaledTime: true);

			Task<T> operationTask = operation(attempt);
			Task<T> winner = await Task.WhenAny(operationTask, timeoutSource.Task);
			timer.Stop();

			if (attempt.TimedOut)
			{
				Debug.LogWarning(k_LogPrefix + $"Request timed out after {m_requestTimeoutSeconds:0.#}s");
				// A hung UGS init would otherwise leave every retry waiting on the same dead task.
				if (State == ServiceState.Initializing)
				{
					m_readyTask = null;
					SetState(ServiceState.Failed);
				}
			}
			return await winner;
		}

		// GetPlayerScoreAsync throws EntryNotFound (code 27009) when the player has no entry yet, which is a normal state
		// here. Any other failure is a real error and goes to the caller, so it is not mistaken for "no entry".
		private async Task<LeaderboardRow?> TryGetOwnRowAsync(string boardId)
		{
			try
			{
				var entry = await LeaderboardsService.Instance.GetPlayerScoreAsync(boardId);
				return ToRow(entry, true);
			}
			catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.EntryNotFound)
			{
				return null;
			}
		}

		private static LeaderboardRow ToRow(LeaderboardEntry entry, bool isSelf)
		{
			return new LeaderboardRow(entry.Rank + 1, entry.PlayerName, (int)entry.Score, isSelf);
		}

		private void SetState(ServiceState state)
		{
			if (State == state) return;
			State = state;
			StateChanged?.Invoke(state);
		}
	}
}
