using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Util;
using GraphQL;
using GraphQL.Client.Http;
using GraphQL.Client.Serializer.Newtonsoft;
using Newtonsoft.Json.Linq;
using Steamworks;

namespace AuthorTimeHunting.Service;

/// <summary>Queries the zeepki.st GraphQL backend for levels.</summary>
public class GraphQLService
{
	private const int _batchSize = 100;

	private const int _maxAuthorTime = 180;

	/// <summary>How many levels each half of a search asks for, and how many different ones it shows.</summary>
	private const int _searchSize = 40;

	private const int _searchShown = 10;

	/// <summary>The backend only calculates apex and expert medals once a level has enough records.</summary>
	private const int _minRecordsForMedals = 10;

	/// <summary>The Steam id asked for when the player's is not known: nobody has it.</summary>
	private const string _nobody = "0";

	/// <summary>The Big 3 by their Steam id: ZOMAN, justMaki and Kernkob.</summary>
	private static readonly string[] _bigThree = ["76561199126724675", "76561198050792757", "76561199024808939"];

	private GraphQLHttpClient _graphQLClient;

	public GraphQLService()
	{
		InitializeGraphQLClient();
	}

	/// <summary>The adventure levels that fit the pool, by the same measure as the random ones. Empty when GTR has no answer.</summary>
	public async Task<List<LevelItem>> GetAdventureLevelsAsync(RunSettings rules)
	{
		List<LevelItem> levels = await GetLevelsAsync(AdventureLevels.Uids());

		return await WithoutDrivenAsync(
			rules,
			levels.Where(level => level.WorkshopId == 0 && Huntable(level))
				.Where(level =>
					level.ValidationTimeAuthor >= rules.LeastAuthorSeconds &&
					level.ValidationTimeAuthor <= MostAuthorSeconds(rules) && Keeps(rules, level)
				)
				.ToList()
		);
	}

	/// <summary>
	///     The world record of one level and who holds it, its apex and expert medals, and the times of The Big 3.
	///     Whether <paramref name="you" />, a Steam id, had a record too. Null when the backend does not know the level
	///     or could not be asked.
	/// </summary>
	public async Task<LevelBoard> GetBoardAsync(string levelUid, string you)
	{
		GraphQLRequest query = new()
		{
			Query = """
			        query GetBoard($uid: String!, $bigThree: [BigInt!], $you: BigInt!) {
			          levelItems(filter: {fileUid: {equalTo: $uid}, deleted: {equalTo: false}}, orderBy: WORKSHOP_ID_ASC) {
			            nodes {
			              authorId
			              validationTimeApex
			              validationTimeExpert
			              level {
			                worldRecordGlobal { record { time user { steamId steamName } } }
			                personalBestGlobals(filter: {user: {steamId: {in: $bigThree}}}) {
			                  nodes { record { time } user { steamId } }
			                }
			                yours: personalBestGlobals(filter: {user: {steamId: {equalTo: $you}}}, first: 1) {
			                  nodes { id }
			                }
			                unsteered: personalBestGlobals(filter: {record: {recordStatistic: {hasInputData: {equalTo: true},
			                  turnLeftCount: {lessThanOrEqualTo: 1}, turnRightCount: {lessThanOrEqualTo: 1}}}}, first: 1) {
			                  nodes { id }
			                }
			              }
			            }
			          }
			        }
			        """,
			Variables = new { uid = levelUid, bigThree = _bigThree, you = you ?? _nobody },
		};

		GraphQLResponse<JObject> response = await _graphQLClient.SendQueryAsync<JObject>(query).ConfigureAwait(false);

		if (response.Errors != null && response.Errors.Any())
		{
			Logger.LogError($"GraphQL board failed: {string.Join(", ", response.Errors.Select(e => e.Message))}");
			return null;
		}

		JToken copies = response.Data?.SelectToken("levelItems.nodes");
		JToken node = copies?.FirstOrDefault();

		if (node == null)
		{
			return null;
		}

		JToken medals = WithMedals(copies);
		JToken record = node.SelectToken("level.worldRecordGlobal.record");
		string authorId = node.Value<string>("authorId");

		return new LevelBoard
		{
			WorldRecordTime = record?.Value<float?>("time") ?? 0f,
			WorldRecordHolder = record?.SelectToken("user.steamName")?.Value<string>(),
			WorldRecordHolderId = record?.SelectToken("user.steamId")?.Value<string>(),
			ApexTime = medals.Value<float?>("validationTimeApex") ?? 0f,
			ExpertTime = medals.Value<float?>("validationTimeExpert") ?? 0f,
			AuthorId = authorId,
			HeldByYou = you != null && record?.SelectToken("user.steamId")?.Value<string>() == you,
			MadeByYou = you != null && authorId == you,
			NewToYou = you != null && authorId != you && node.SelectToken("level.yours.nodes[0]") == null,
			DrivesItself = node.SelectToken("level.unsteered.nodes[0]") != null,
			BigThree = BigThreeTimes(node.SelectToken("level.personalBestGlobals.nodes")),
		};
	}

	/// <summary>
	///     The levels with these UIDs, with their medal and record times. Empty when the backend could not be asked; a
	///     level it does not know is left out. Copies share a UID and come back as one level: an adventure level before
	///     its workshop copies, else the oldest copy.
	/// </summary>
	public async Task<List<LevelItem>> GetLevelsAsync(IEnumerable<string> levelUids)
	{
		GraphQLRequest query = new()
		{
			Query = """
			        query GetLevels($uids: [String!]) {
			          levelItems(filter: {fileUid: {in: $uids}, deleted: {equalTo: false}}, orderBy: WORKSHOP_ID_ASC) {
			            nodes {
			              name
			              fileUid
			              fileAuthor
			              workshopId
			              levelId
			              createdAt
			              validationTimeAuthor
			              validationTimeGold
			              validationTimeSilver
			              validationTimeBronze
			              validationTimeApex
			              validationTimeExpert
			              level { worldRecordGlobal { record { time } } }
			            }
			          }
			        }
			        """,
			Variables = new { uids = levelUids.Distinct().ToArray() },
		};

		try
		{
			GraphQLResponse<JObject> response = await _graphQLClient.SendQueryAsync<JObject>(query).ConfigureAwait(false);

			if (response.Errors == null || !response.Errors.Any())
			{
				return (response.Data?.SelectToken("levelItems.nodes") ?? new JArray())
					.GroupBy(node => node.Value<string>("fileUid"))
					.Select(LevelOf)
					.ToList();
			}

			Logger.LogError($"GraphQL levels failed: {string.Join(", ", response.Errors.Select(e => e.Message))}");
		}
		catch (Exception e)
		{
			Logger.LogError($"GraphQLService: Could not look up the playlist's levels: {e.Message}");
		}

		return [];
	}

	/// <summary>
	///     A batch of random levels from the pool, each with the times its pool is about. A level with nothing to hunt
	///     is left out, and pools that need the world record or the medals keep only the levels that have them, so a
	///     batch can come back smaller than asked.
	/// </summary>
	public async Task<List<LevelItem>> GetRandomLevelsAsync(RunSettings rules)
	{
		List<LevelItem> fetched = await GetRandomLevelsAsync($"{TimeBounds(rules)} {RecordBounds(rules)}");

		if (fetched == null)
		{
			return null;
		}

		List<LevelItem> levels = await WithoutDrivenAsync(rules, fetched.Where(Huntable).ToList());

		if (rules.DrawPool is LevelPool.Any or LevelPool.NoRecords && !rules.NeedsRecordTimes)
		{
			return levels;
		}

		await AddRecordTimesAsync(levels);

		List<LevelItem> kept = levels.Where(level => Keeps(rules, level)).ToList();
		Logger.LogDebug($"{kept.Count} of {levels.Count} levels fit the pool {rules.DrawPool}.");

		return kept;
	}

	/// <summary>Asks about the level once, on arrival, before the player's own runs can change its record.</summary>
	public async Task LoadBoardAsync(Level level)
	{
		if (level == null || level.Board != null)
		{
			return;
		}

		try
		{
			level.Board = await BoardOf(level);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"GraphQLService: No GTR board for '{level.Name}': {e.Message}");
		}
	}

	/// <summary>
	///     Runs the cheapest query the schema allows. Returns null when the endpoint answered
	///     it, and the reason it did not otherwise.
	/// </summary>
	public async Task<string> PingAsync()
	{
		GraphQLRequest query = new() { Query = "query Ping { __typename }" };

		GraphQLResponse<Root> response = await _graphQLClient.SendQueryAsync<Root>(query).ConfigureAwait(false);

		if (response.Errors == null || !response.Errors.Any())
		{
			return null;
		}

		return string.Join(", ", response.Errors.Select(e => e.Message));
	}

	/// <summary>
	///     Levels by their name, the ones that start with <paramref name="name" /> before those that only have it
	///     somewhere. Each level once, however often it was uploaded. Null when GTR has no answer.
	/// </summary>
	public async Task<List<LevelItem>> SearchLevelsAsync(string name)
	{
		GraphQLRequest query = new()
		{
			Query = $$$"""
			           query SearchLevels($name: String!) {
			             starts: levelItems(filter: {name: {startsWithInsensitive: $name}, deleted: {equalTo: false}},
			               first: {{{_searchSize}}}, orderBy: NAME_ASC) { nodes { ...found } }
			             others: levelItems(filter: {name: {includesInsensitive: $name}, deleted: {equalTo: false}},
			               first: {{{_searchSize}}}, orderBy: NAME_ASC) { nodes { ...found } }
			           }
			           fragment found on LevelItem { name fileUid fileAuthor workshopId validationTimeAuthor }
			           """,
			Variables = new { name },
		};

		try
		{
			GraphQLResponse<JObject> response = await _graphQLClient.SendQueryAsync<JObject>(query).ConfigureAwait(false);

			if (response.Errors == null || !response.Errors.Any())
			{
				return response.Data.SelectTokens("$.*.nodes[*]")
					.GroupBy(node => node.Value<string>("fileUid"))
					.Select(copies => FoundLevel(copies.First()))
					.Take(_searchShown)
					.ToList();
			}

			Logger.LogError($"GraphQL level search failed: {string.Join(", ", response.Errors.Select(e => e.Message))}");
		}
		catch (Exception e)
		{
			Logger.LogError($"GraphQLService: Could not search for '{name}': {e.Message}");
		}

		return null;
	}

	private static void AddRecordTimes(LevelItem level, JToken nodes)
	{
		List<JToken> copies = nodes.Where(node => string.Equals(
					node.Value<string>("fileUid"),
					level.FileUid,
					StringComparison.OrdinalIgnoreCase
				)
			)
			.ToList();

		if (copies.Count == 0)
		{
			return;
		}

		ReadRecordTimes(level, copies);
	}

	/// <summary>The Big 3's times by Steam id, or none unless all three have one.</summary>
	private static Dictionary<string, float> BigThreeTimes(JToken nodes)
	{
		Dictionary<string, float> times = (nodes ?? new JArray())
			.Where(node => node.SelectToken("record.time") != null && node.SelectToken("user.steamId") != null)
			.ToDictionary(
				node => node.SelectToken("user.steamId").Value<string>(),
				node => node.SelectToken("record.time").Value<float>()
			);

		return times.Count == _bigThree.Length ? times : new Dictionary<string, float>();
	}

	private static LevelItem FoundLevel(JToken node)
	{
		return new LevelItem
		{
			Name = node.Value<string>("name"),
			FileUid = node.Value<string>("fileUid"),
			FileAuthor = node.Value<string>("fileAuthor"),
			WorkshopId = ParseId(node.Value<string>("workshopId")),
			ValidationTimeAuthor = node.Value<float?>("validationTimeAuthor") ?? 0f,
		};
	}

	/// <summary>
	///     Whether GTR's times leave something to hunt: an author time, and a gold no faster than it. A level without
	///     them would only be written off as broken on arrival.
	/// </summary>
	private static bool Huntable(LevelItem level)
	{
		return level.ValidationTimeAuthor > 0f && level.ValidationTimeGold >= level.ValidationTimeAuthor;
	}

	private static bool Keeps(RunSettings rules, LevelItem level)
	{
		if (rules.LeavesOutUnrecorded && level.TimeOf(rules.Goal) <= 0f)
		{
			return false;
		}

		return rules.DrawPool switch
		{
			LevelPool.Unbeaten => Unbeaten(level, level.TimeOf(rules.UnbeatenMedal)),
			LevelPool.Beaten => level.WorldRecordTime > 0f && level.WorldRecordTime <= level.TimeOf(rules.BeatenMedal),
			_ => true,
		};
	}

	private static LevelItem LevelOf(IEnumerable<JToken> copies)
	{
		JToken node = copies.First();
		LevelItem level = new()
		{
			Name = node.Value<string>("name"),
			FileUid = node.Value<string>("fileUid"),
			FileAuthor = node.Value<string>("fileAuthor"),
			WorkshopId = ParseId(node.Value<string>("workshopId")),
			LevelId = node.Value<int>("levelId"),
			CreatedAt = node.Value<DateTime?>("createdAt"),
			ValidationTimeAuthor = node.Value<float>("validationTimeAuthor"),
			ValidationTimeGold = node.Value<float>("validationTimeGold"),
			ValidationTimeSilver = node.Value<float>("validationTimeSilver"),
			ValidationTimeBronze = node.Value<float>("validationTimeBronze"),
		};

		ReadRecordTimes(level, copies);

		return level;
	}

	private static int MostAuthorSeconds(RunSettings rules)
	{
		return rules.MostAuthorSeconds > 0 ? rules.MostAuthorSeconds : _maxAuthorTime;
	}

	private static ulong ParseId(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return 0;
		}

		ulong.TryParse(id, out ulong parsed);
		return parsed;
	}

	private static void ReadRecordTimes(LevelItem level, IEnumerable<JToken> copies)
	{
		JToken node = WithMedals(copies);

		level.RecordsKnown = true;
		level.ApexTime = node.Value<float?>("validationTimeApex") ?? 0f;
		level.ExpertTime = node.Value<float?>("validationTimeExpert") ?? 0f;
		level.WorldRecordTime = node.SelectToken("level.worldRecordGlobal.record.time")?.Value<float?>() ?? 0f;
	}

	/// <summary>
	///     How many records a level needs for the pool, for the number the rules ask for and, when levels without it are
	///     left out, for the goal. The most never falls under the fewest.
	/// </summary>
	private static string RecordBounds(RunSettings rules)
	{
		if (rules.DrawPool == LevelPool.NoRecords)
		{
			return "pMaxRecords: 0";
		}

		int pool = rules.DrawPool == LevelPool.Beaten ? RecordsFor(rules.BeatenMedal) : 0;
		int goal = rules.LeavesOutUnrecorded ? RecordsFor(rules.Goal) : 0;
		int unbeaten = rules.DrawPool == LevelPool.Unbeaten ? 1 : 0;
		int asked = rules.HasRecordRange ? rules.LeastRecords : 0;
		int least = Math.Max(Math.Max(pool, goal), Math.Max(unbeaten, asked));
		string bounds = least > 0 ? $"pMinRecords: {least}" : "";

		if (!rules.HasRecordRange || rules.MostRecords == 0)
		{
			return bounds;
		}

		return $"{bounds} pMaxRecords: {Math.Max(rules.MostRecords, least)}";
	}

	/// <summary>How many records a level needs before the medal can be on it.</summary>
	private static int RecordsFor(HuntMedal medal)
	{
		return medal is HuntMedal.Apex or HuntMedal.Expert ? _minRecordsForMedals : 1;
	}

	private static string TimeBounds(RunSettings rules)
	{
		return $"pMinAuthorTime: {rules.LeastAuthorSeconds} pMaxAuthorTime: {MostAuthorSeconds(rules)}";
	}

	private static bool Unbeaten(LevelItem level, float medalTime)
	{
		return medalTime > 0f && level.WorldRecordTime > medalTime;
	}

	/// <summary>
	///     A level uploaded more than once is several items with the same UID, and GTR may have worked the apex and expert
	///     times out for only one of them. That one, or the first when none has them.
	/// </summary>
	private static JToken WithMedals(IEnumerable<JToken> copies)
	{
		return copies.FirstOrDefault(copy => (copy.Value<float?>("validationTimeApex") ?? 0f) > 0f) ?? copies.First();
	}

	/// <summary>
	///     Looks up the world record, apex and expert times of the levels in one query, by level id because that is
	///     what the backend indexes. A level the backend knows none of them for keeps its zeros.
	/// </summary>
	private async Task AddRecordTimesAsync(List<LevelItem> levels)
	{
		GraphQLRequest query = new()
		{
			Query = """
			        query GetRecordTimes($ids: [Int!]) {
			          levelItems(filter: {levelId: {in: $ids}, deleted: {equalTo: false}}) {
			            nodes {
			              fileUid
			              validationTimeApex
			              validationTimeExpert
			              level { worldRecordGlobal { record { time } } }
			            }
			          }
			        }
			        """,
			Variables = new { ids = levels.Select(level => level.LevelId).Distinct().ToArray() },
		};

		GraphQLResponse<JObject> response = await _graphQLClient.SendQueryAsync<JObject>(query).ConfigureAwait(false);

		if (response.Errors != null && response.Errors.Any())
		{
			Logger.LogError($"GraphQL record times failed: {string.Join(", ", response.Errors.Select(e => e.Message))}");
			return;
		}

		JToken nodes = response.Data?.SelectToken("levelItems.nodes");

		if (nodes == null)
		{
			return;
		}

		foreach (LevelItem level in levels)
		{
			AddRecordTimes(level, nodes);
		}
	}

	/// <summary>The level's board as the player finds it: their own time is none to beat.</summary>
	private async Task<LevelBoard> BoardOf(Level level)
	{
		string you = SteamClient.IsValid ? SteamClient.SteamId.Value.ToString() : null;
		LevelBoard board = await GetBoardAsync(level.LevelUid, you);

		if (board == null)
		{
			return null;
		}

		board.BigThree.Remove(you ?? "");

		return board;
	}

	/// <summary>The level ids of those levels the player has a record on. None when GTR has no answer.</summary>
	private async Task<HashSet<int>> DrivenAsync(List<LevelItem> levels)
	{
		GraphQLRequest query = new()
		{
			Query = """
			        query GetDriven($ids: [Int!], $you: BigInt) {
			          levels(filter: {id: {in: $ids}, personalBestGlobals: {some: {user: {steamId: {equalTo: $you}}}}}) {
			            nodes { id }
			          }
			        }
			        """,
			Variables = new
			{
				ids = levels.Select(level => level.LevelId).Distinct().ToArray(), you = SteamClient.SteamId.Value.ToString(),
			},
		};

		GraphQLResponse<JObject> response = await _graphQLClient.SendQueryAsync<JObject>(query).ConfigureAwait(false);

		if (response.Errors == null || !response.Errors.Any())
		{
			return [.. response.Data.SelectTokens("levels.nodes[*].id").Select(id => id.Value<int>())];
		}

		Logger.LogError($"GraphQL own records failed: {string.Join(", ", response.Errors.Select(e => e.Message))}");

		return [];
	}

	private async Task<List<LevelItem>> GetRandomLevelsAsync(string bounds)
	{
		try
		{
			Logger.LogDebug($"Fetching {_batchSize} random levels with {bounds}.");
			GraphQLRequest query = new()
			{
				Query = $$$"""
				           query GetRandomLevel {
				             zRtm(
				               pSampleSize: {{{_batchSize}}}
				               {{{bounds}}}
				               filter: {deleted: {equalTo: false}, amountFinishes: {notEqualTo: 0}}
				               first: {{{_batchSize}}}
				             ) {
				               nodes {
				                 name
				                 validationTimeAuthor
				                 validationTimeGold
				                 validationTimeSilver
				                 validationTimeBronze
				                 fileAuthor
				                 fileUid
				                 workshopId
				                 authorId
				                 levelId
				                 createdAt
				               }
				             }
				           }
				           """,
			};
			GraphQLResponse<Root> response = await _graphQLClient.SendQueryAsync<Root>(query).ConfigureAwait(false);

			if (response.Errors != null && response.Errors.Any())
			{
				Logger.LogError($"GraphQL response contains errors: {string.Join(", ", response.Errors.Select(e => e.Message))}");
				return null;
			}

			if (response.Data?.ZRtm?.Nodes == null)
			{
				Logger.LogError("Invalid response structure: ZRtm or Nodes is null");
				return null;
			}

			if (response.Data.ZRtm.Nodes.Count == 0)
			{
				Logger.LogError("No level data found in response");
				return null;
			}

			List<LevelItem> levelItems = new();

			foreach (Node node in response.Data.ZRtm.Nodes)
			{
				if (node == null)
				{
					continue;
				}

				levelItems.Add(
					new LevelItem
					{
						Name = node.Name,
						ValidationTimeAuthor = node.ValidationTimeAuthor,
						ValidationTimeGold = node.ValidationTimeGold,
						ValidationTimeSilver = node.ValidationTimeSilver,
						ValidationTimeBronze = node.ValidationTimeBronze,
						FileAuthor = node.FileAuthor,
						FileUid = node.FileUid,
						AuthorId = ParseId(node.AuthorId),
						WorkshopId = ParseId(node.WorkshopId),
						LevelId = node.LevelId,
						CreatedAt = node.CreatedAt,
					}
				);
			}

			Logger.LogDebug($"Successfully retrieved {levelItems.Count} random levels");
			return levelItems;
		}
		catch (Exception ex)
		{
			Logger.LogError($"GraphQL GetRandomLevelsAsync failed: {ex.Message}");
			throw;
		}
	}

	private void InitializeGraphQLClient()
	{
		string graphQlUrl = Plugin.Instance.MyConfig.GraphQlUrl.Value;
		Logger.LogDebug($"Initializing GraphQL client at '{graphQlUrl}'");

		if (_graphQLClient != null)
		{
			return;
		}

		_graphQLClient = new GraphQLHttpClient(graphQlUrl, new NewtonsoftJsonSerializer());
		Logger.LogDebug("GraphQL client initialized.");
	}

	/// <summary>The levels without the ones the player has a record on, where the rules leave those out.</summary>
	private async Task<List<LevelItem>> WithoutDrivenAsync(RunSettings rules, List<LevelItem> levels)
	{
		if (!rules.LeavesOutDriven || !SteamClient.IsValid)
		{
			return levels;
		}

		HashSet<int> driven = await DrivenAsync(levels);
		Logger.LogDebug($"{driven.Count} of {levels.Count} levels have a record of the player and are left out.");

		return levels.Where(level => !driven.Contains(level.LevelId)).ToList();
	}
}
