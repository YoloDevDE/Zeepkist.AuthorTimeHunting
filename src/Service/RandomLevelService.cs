using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Developer;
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

	/// <summary>How many adventure levels are mixed into a batch, far more than their share of all levels.</summary>
	private const int _adventureBatchSize = 20;

	private static readonly Random _random = new();

	private readonly GraphQLService _graphQL;
	private readonly LocalLevelCacheService _localLevelCache;

	private RunSettings _rules;

	/// <summary>The levels GTR was asked for one by one, by their uid.</summary>
	private readonly Dictionary<string, Task> _asked = new(StringComparer.OrdinalIgnoreCase);

	/// <summary><paramref name="rules" /> say which levels the pool holds and whether one may come twice.</summary>
	public RandomLevelService(GraphQLService graphQL, LocalLevelCacheService localLevelCache, RunSettings rules)
	{
		_graphQL = graphQL;
		_localLevelCache = localLevelCache;
		_rules = rules;
	}

	public int CachedCount => CachedLevels.Count;

	public int PlayedCount => PlayedLevels.Count;

	public int FetchedCount => FetchedLevelUids.Count;

	public string LastSource { get; private set; }

	public string LastDrawn { get; private set; }

	/// <summary>The hunt's first level: the one drawn first, or the one about to be drawn while none is yet.</summary>
	public LevelItem First => PlayedLevels.Count > 0 ? PlayedLevels[0] : CachedLevels.FirstOrDefault();

	/// <summary>Whether only GTR knows which levels fit, so local playlists are no stand-in.</summary>
	private bool NeedsGtr =>
		_rules.DrawPool != LevelPool.Any || _rules.DrawsOnlyWithGoal || _rules.FiltersByRecords ||
		_rules.LeastAuthorSeconds > 0 || _rules.MostAuthorSeconds > 0;

	private HashSet<string> FetchedLevelUids { get; } = new(StringComparer.OrdinalIgnoreCase);

	private Dictionary<string, string> DrawnFrom { get; } = new(StringComparer.OrdinalIgnoreCase);

	private List<LevelItem> CachedLevels { get; } = new();
	private List<LevelItem> PlayedLevels { get; } = new();

	/// <summary>The levels of a fixed playlist as GTR knows them, looked up when the hunt needs their records.</summary>
	private List<LevelItem> PlaylistLevels { get; set; } = [];

	/// <summary>Levels rerolled away, which not even a pool with repeats hands out again.</summary>
	private HashSet<string> RejectedLevelUids { get; } = new(StringComparer.OrdinalIgnoreCase);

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
			$"RandomLevelService: Drew '{level.Name}' by {level.FileAuthor} (UID {level.FileUid}, workshop {level.WorkshopId}) from {LastSource}. Cached remaining: {CachedLevels.Count}, played: {PlayedLevels.Count}."
		);
		return level.ToOnlineZeepLevel();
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

		return PlayedLevels.Concat(PlaylistLevels)
			.FirstOrDefault(level => string.Equals(level.FileUid, levelUid, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>Levels this pool must never hand out, such as the ones a resumed run has already had.</summary>
	public void Exclude(IEnumerable<string> levelUids)
	{
		FetchedLevelUids.UnionWith(levelUids);
	}

	/// <summary>
	///     Draws by other rules from now on. Levels fetched for another pool and not handed out yet are dropped, and can come
	///     up again later.
	/// </summary>
	public void Follow(RunSettings rules)
	{
		bool samePool = rules.DrawsLike(_rules);

		_rules = rules;

		if (samePool)
		{
			return;
		}

		FetchedLevelUids.ExceptWith(CachedLevels.Select(level => level.FileUid));
		CachedLevels.Clear();
	}

	public async Task<List<LevelItem>> GetRandomLevelsAsync()
	{
		List<LevelItem> newLevels = await FetchPoolAsync();
		LastSource = "GraphQL";

		if (newLevels.Count == 0 && NeedsGtr)
		{
			throw new InvalidOperationException(
				$"RandomLevelService: GraphQL gave no levels for the pool {_rules.DrawPool}, and local playlists cannot tell which fit."
			);
		}

		if (newLevels.Count == 0)
		{
			Logger.LogWarning("RandomLevelService: GraphQL unavailable or empty. Falling back to local playlists.");
			newLevels = FetchFromLocalPlaylists();
			LastSource = "local playlists";
		}

		if (newLevels.Count == 0)
		{
			throw new InvalidOperationException("RandomLevelService: No levels available from GraphQL or local playlists.");
		}

		newLevels = Distinct(newLevels);
		Track(newLevels);
		return newLevels;
	}

	/// <summary>Hands out these levels before any other, in this order, like the ones the players of a duel share.</summary>
	public void HandOutFirst(List<LevelItem> levels)
	{
		CachedLevels.InsertRange(0, levels);
		Track(levels);
		LastSource = "the duel";
	}

	/// <summary>
	///     Asks GTR for the medals of a level somebody else put on the playlist, when the rules need a time only GTR has. Done at
	///     once for one it knows already, and asked only once for one GTR does not know.
	/// </summary>
	public async Task LearnAsync(string levelUid)
	{
		if (!_rules.NeedsRecordTimes || string.IsNullOrEmpty(levelUid) || Drawn(levelUid) != null)
		{
			return;
		}

		if (!_asked.TryGetValue(levelUid, out Task asked))
		{
			asked = AskAsync(levelUid);
			_asked[levelUid] = asked;
		}

		await asked;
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

	/// <summary>
	///     The levels of a fixed playlist the hunt can play: all of them, or only the ones with the record the goal
	///     needs. Looks up their record times when the rules need any.
	/// </summary>
	public async Task<List<OnlineZeeplevel>> Playable(List<OnlineZeeplevel> playlist)
	{
		if (!_rules.NeedsRecordTimes)
		{
			return playlist;
		}

		PlaylistLevels = await _graphQL.GetLevelsAsync(playlist.Select(level => level.UID));

		if (!_rules.LeavesOutUnrecorded)
		{
			return playlist;
		}

		List<OnlineZeeplevel> recorded = playlist.Where(level => Drawn(level.UID)?.TimeOf(_rules.Goal) > 0f).ToList();
		Logger.LogDebug($"RandomLevelService: {recorded.Count} of {playlist.Count} playlist levels have a {_rules.GoalName}.");

		if (recorded.Count == 0)
		{
			FrogNotification.Error($"GTR has no {_rules.GoalName} on any level of this playlist, or could not be reached");
		}

		return recorded;
	}

	/// <summary>Takes back a drawn level nobody played, like a first level rerolled away. It is never drawn again.</summary>
	public void Reject(string levelUid)
	{
		RejectedLevelUids.Add(levelUid);
		PlayedLevels.RemoveAll(level => string.Equals(level.FileUid, levelUid, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>Where the level with this uid came from, or null if this pool never handed it out.</summary>
	public string SourceOf(string levelUid)
	{
		return string.IsNullOrEmpty(levelUid) ? null : DrawnFrom.GetValueOrDefault(levelUid);
	}

	/// <summary>The levels the next draws will hand out, as far as they are fetched already.</summary>
	public IReadOnlyList<LevelItem> Upcoming(int count)
	{
		return CachedLevels.Take(count).ToList();
	}

	/// <summary>Each level once, in the order they came, so no two draws can hand out the same level.</summary>
	private static List<LevelItem> Distinct(List<LevelItem> levels)
	{
		return levels.GroupBy(level => level.FileUid, StringComparer.OrdinalIgnoreCase).Select(group => group.First()).ToList();
	}

	private async Task AskAsync(string levelUid)
	{
		List<LevelItem> levels = await _graphQL.GetLevelsAsync([levelUid]);

		PlaylistLevels = [.. PlaylistLevels, .. levels];
		Logger.LogDebug($"RandomLevelService: GTR knows {levels.Count} level with the UID {levelUid}, which no pool handed out.");
	}

	private int Attempts()
	{
		if (!NeedsGtr)
		{
			return 1;
		}

		bool rare = _rules.DrawPool == LevelPool.Unbeaten && _rules.UnbeatenMedal != HuntMedal.Author;

		return rare ? _rarePoolAttempts : _narrowPoolAttempts;
	}

	/// <summary>The adventure levels the hunt can still draw, in random order.</summary>
	private async Task<List<LevelItem>> FetchAdventureAsync()
	{
		HashSet<string> heldBack = HeldBack();
		List<LevelItem> levels = (await _graphQL.GetAdventureLevelsAsync(_rules))
			.Where(level => !heldBack.Contains(level.FileUid))
			.OrderBy(_ => _random.Next())
			.ToList();

		Logger.LogInfo($"RandomLevelService: {levels.Count} adventure levels fit the hunt.");

		return levels;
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

	private List<LevelItem> FetchFromLocalPlaylists()
	{
		List<LevelItem> localLevels = _localLevelCache.GetRandomLevelItems(_levelBatchSize, HeldBack());
		Logger.LogDebug($"RandomLevelService: Fetched {localLevels.Count} new levels from local playlists.");
		return localLevels;
	}

	/// <summary>
	///     The next batch: random levels, with some adventure levels among them if the rules want any, or only those.
	///     Once a hunt without repeats had every adventure level, random ones take over.
	/// </summary>
	private async Task<List<LevelItem>> FetchPoolAsync()
	{
		if (Developer.Developer.TestLevels)
		{
			return TestHunts.Order(await _graphQL.GetLevelsAsync(TestHunts.LevelUids()), HeldBack());
		}

		List<LevelItem> adventure = _rules.MixesAdventure || _rules.DrawsOnlyAdventure ? await FetchAdventureAsync() : [];

		if (_rules.DrawsOnlyAdventure && adventure.Count > 0)
		{
			return adventure;
		}

		List<LevelItem> random = await FetchFromGraphQlAsync();

		return random.Concat(adventure.Take(_adventureBatchSize)).OrderBy(_ => _random.Next()).ToList();
	}

	/// <summary>
	///     The levels a batch leaves out: every one the hunt had, or with repeats only the ones rerolled away and the
	///     last one, so no level comes twice in a row.
	/// </summary>
	private HashSet<string> HeldBack()
	{
		if (_rules.RejectDuplicateLevels)
		{
			return FetchedLevelUids;
		}

		HashSet<string> held = new(RejectedLevelUids, StringComparer.OrdinalIgnoreCase);
		held.UnionWith(PlayedLevels.Skip(PlayedLevels.Count - 1).Select(level => level.FileUid));

		return held;
	}

	private void Track(IEnumerable<LevelItem> levels)
	{
		foreach (LevelItem level in levels)
		{
			FetchedLevelUids.Add(level.FileUid);
		}
	}

	private async Task<List<LevelItem>> TryFetchFromGraphQlAsync()
	{
		try
		{
			List<LevelItem> levels = await _graphQL.GetRandomLevelsAsync(_rules);

			if (levels == null || levels.Count == 0)
			{
				Logger.LogWarning("RandomLevelService: GraphQL returned no levels.");
				return new List<LevelItem>();
			}

			HashSet<string> heldBack = HeldBack();
			List<LevelItem> newLevels = levels.Where(level =>
					!string.IsNullOrEmpty(level?.FileUid) && !heldBack.Contains(level.FileUid) &&
					AdventureLevels.Find(level.FileUid) == null
				)
				.ToList();

			Logger.LogDebug($"RandomLevelService: Fetched {newLevels.Count} new levels from GraphQL.");
			return newLevels;
		}
		catch (Exception ex)
		{
			Logger.LogError($"RandomLevelService: GraphQL fetch failed: {ex.Message}");
			return new List<LevelItem>();
		}
	}
}
