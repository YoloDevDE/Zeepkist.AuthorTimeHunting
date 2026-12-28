using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The pool of levels a run draws from. One instance per run, so a fresh run starts from a
///     clean pool of exclusions.
/// </summary>
public class RandomLevelService
{
	private const int _levelBatchSize = 100;

	/// <summary>A narrow pool keeps only some of each batch, so an empty one is worth asking again.</summary>
	private const int _narrowPoolAttempts = 3;

	/// <summary>Of a hundred levels, not even one has an unbeaten bronze on average.</summary>
	private const int _rarePoolAttempts = 20;

	private readonly GraphQLService _graphQL;
	private readonly LocalLevelCacheService _localLevelCache;
	private readonly LevelPool _pool;
	private readonly HuntMedal _unbeatenMedal;

	/// <summary><paramref name="unbeatenMedal" /> is the medal nobody has on the levels of the unbeaten pool.</summary>
	public RandomLevelService(GraphQLService graphQL, LocalLevelCacheService localLevelCache, LevelPool pool,
		HuntMedal unbeatenMedal)
	{
		_graphQL = graphQL;
		_localLevelCache = localLevelCache;
		_pool = pool;
		_unbeatenMedal = unbeatenMedal;
	}

	public int CachedCount => CachedLevels.Count;

	public int PlayedCount => PlayedLevels.Count;

	public int FetchedCount => FetchedLevelUids.Count;

	public string LastSource { get; private set; }

	public string LastDrawn { get; private set; }

	/// <summary>The hunt's first level: the one drawn first, or the one about to be drawn while none is yet.</summary>
	public LevelItem First => PlayedLevels.Count > 0 ? PlayedLevels[0] : CachedLevels.FirstOrDefault();

	private HashSet<string> FetchedLevelUids { get; } = new(StringComparer.OrdinalIgnoreCase);

	private Dictionary<string, string> DrawnFrom { get; } = new(StringComparer.OrdinalIgnoreCase);

	private List<LevelItem> CachedLevels { get; } = new();
	private List<LevelItem> PlayedLevels { get; } = new();

	/// <summary>Levels this pool must never hand out, such as the ones a resumed run has already had.</summary>
	public void Exclude(IEnumerable<string> levelUids)
	{
		FetchedLevelUids.UnionWith(levelUids);
	}

	/// <summary>The levels the next draws will hand out, as far as they are fetched already.</summary>
	public IReadOnlyList<LevelItem> Upcoming(int count)
	{
		return CachedLevels.Take(count).ToList();
	}

	/// <summary>Takes back a drawn level nobody played, like a first level rerolled away. It is never drawn again.</summary>
	public void Reject(string levelUid)
	{
		PlayedLevels.RemoveAll(level => string.Equals(level.FileUid, levelUid, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>Where the level with this uid came from, or null if this pool never handed it out.</summary>
	public string SourceOf(string levelUid)
	{
		return string.IsNullOrEmpty(levelUid) ? null : DrawnFrom.GetValueOrDefault(levelUid);
	}

	/// <summary>
	///     What this pool knows about the level with this uid, or null if it never handed it out.
	///     The only source of medal times for a level that has not loaded yet.
	/// </summary>
	public LevelItem Drawn(string levelUid)
	{
		if (string.IsNullOrEmpty(levelUid))
		{
			return null;
		}

		return PlayedLevels.FirstOrDefault(level =>
			string.Equals(level.FileUid, levelUid, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>The level the next <see cref="DrawRandomLevelAsync" /> will hand out, fetched if need be.</summary>
	public async Task<LevelItem> PeekNextLevelAsync()
	{
		if (CachedLevels.Count == 0)
		{
			CachedLevels.AddRange(await GetRandomLevelsAsync());
		}

		return CachedLevels.Count == 0 ? null : CachedLevels[0];
	}

	public async Task<OnlineZeeplevel> DrawRandomLevelAsync()
	{
		if (CachedLevels.Count == 0)
		{
			List<LevelItem> fetched = await GetRandomLevelsAsync();
			CachedLevels.AddRange(fetched);
		}

		if (CachedLevels.Count == 0)
		{
			throw new InvalidOperationException("RandomLevelService: No cached levels available after fetching.");
		}

		LevelItem level = CachedLevels[0];
		CachedLevels.RemoveAt(0);
		PlayedLevels.Add(level);
		LastDrawn = level.Name;
		DrawnFrom[level.FileUid] = LastSource;

		Logger.LogInfo(
			$"RandomLevelService: Drew '{level.Name}' by {level.FileAuthor} (UID {level.FileUid}, workshop {level.WorkshopId}) from {LastSource}. Cached remaining: {CachedLevels.Count}, played: {PlayedLevels.Count}.");
		return level.ToOnlineZeepLevel();
	}

	public async Task<List<LevelItem>> GetRandomLevelsAsync()
	{
		List<LevelItem> newLevels = await FetchFromGraphQlAsync();
		LastSource = "GraphQL";

		if (newLevels.Count == 0 && _pool != LevelPool.Any)
		{
			throw new InvalidOperationException(
				$"RandomLevelService: GraphQL gave no levels for the pool {_pool}, and local playlists cannot tell which fit.");
		}

		if (newLevels.Count == 0)
		{
			Logger.LogWarning("RandomLevelService: GraphQL unavailable or empty. Falling back to local playlists.");
			newLevels = FetchFromLocalPlaylists();
			LastSource = "local playlists";
		}

		if (newLevels.Count == 0)
		{
			throw new InvalidOperationException(
				"RandomLevelService: No levels available from GraphQL or local playlists.");
		}

		newLevels = Distinct(newLevels);
		Track(newLevels);
		return newLevels;
	}

	private async Task<List<LevelItem>> FetchFromGraphQlAsync()
	{
		int attempts = Attempts();
		List<LevelItem> levels = [];

		for (int attempt = 0; attempt < attempts && levels.Count == 0; attempt++)
		{
			levels = await TryFetchFromGraphQlAsync();
		}

		return levels;
	}

	private int Attempts()
	{
		if (_pool == LevelPool.Any)
		{
			return 1;
		}

		bool rare = _pool == LevelPool.Unbeaten && _unbeatenMedal != HuntMedal.Author;

		return rare ? _rarePoolAttempts : _narrowPoolAttempts;
	}

	private async Task<List<LevelItem>> TryFetchFromGraphQlAsync()
	{
		try
		{
			List<LevelItem> levels = await _graphQL.GetRandomLevelsAsync(_pool, _unbeatenMedal);

			if (levels == null || levels.Count == 0)
			{
				Logger.LogWarning("RandomLevelService: GraphQL returned no levels.");
				return new List<LevelItem>();
			}

			List<LevelItem> newLevels = levels.Where(level =>
				!string.IsNullOrEmpty(level?.FileUid) && !FetchedLevelUids.Contains(level.FileUid)).ToList();

			Logger.LogInfo($"RandomLevelService: Fetched {newLevels.Count} new levels from GraphQL.");
			return newLevels;
		}
		catch (Exception ex)
		{
			Logger.LogError($"RandomLevelService: GraphQL fetch failed: {ex.Message}");
			return new List<LevelItem>();
		}
	}

	private List<LevelItem> FetchFromLocalPlaylists()
	{
		List<LevelItem> localLevels =
			_localLevelCache.GetRandomLevelItems(_levelBatchSize, FetchedLevelUids);
		Logger.LogInfo($"RandomLevelService: Fetched {localLevels.Count} new levels from local playlists.");
		return localLevels;
	}

	/// <summary>Each level once, in the order they came, so no two draws can hand out the same level.</summary>
	private static List<LevelItem> Distinct(List<LevelItem> levels)
	{
		return levels.GroupBy(level => level.FileUid, StringComparer.OrdinalIgnoreCase).Select(group => group.First())
			.ToList();
	}

	private void Track(IEnumerable<LevelItem> levels)
	{
		foreach (LevelItem level in levels)
		{
			FetchedLevelUids.Add(level.FileUid);
		}
	}
}
