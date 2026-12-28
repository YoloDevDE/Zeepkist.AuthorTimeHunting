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
	///     A batch of random levels from the pool, each with the times its pool is about. A level with nothing to hunt
	///     is left out, and pools that need the world record or the medals keep only the levels that have them, so a
	///     batch can come back smaller than asked.
	/// </summary>
	public async Task<List<LevelItem>> GetRandomLevelsAsync(LevelPool pool, HuntMedal poolMedal)
	{
		List<LevelItem> fetched = await GetRandomLevelsAsync(RecordBounds(pool, poolMedal));

		if (fetched == null)
		{
			return null;
		}

		List<LevelItem> levels = fetched.Where(Huntable).ToList();

		if (pool == LevelPool.Any || pool == LevelPool.NoRecords)
		{
			return levels;
		}

		await AddRecordTimesAsync(levels);

		List<LevelItem> kept = levels.Where(level => Keeps(pool, poolMedal, level)).ToList();
		Logger.LogInfo($"{kept.Count} of {levels.Count} levels fit the pool {pool}.");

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
			          levelItems(filter: {fileUid: {equalTo: $uid}, deleted: {equalTo: false}}, first: 1) {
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
			              }
			            }
			          }
			        }
			        """,
			Variables = new { uid = levelUid, bigThree = _bigThree, you = you ?? _nobody }
		};

		GraphQLResponse<JObject> response = await _graphQLClient.SendQueryAsync<JObject>(query).ConfigureAwait(false);

		if (response.Errors != null && response.Errors.Any())
		{
			Logger.LogError($"GraphQL board failed: {string.Join(", ", response.Errors.Select(e => e.Message))}");
			return null;
		}

		JToken node = response.Data?.SelectToken("levelItems.nodes[0]");

		if (node == null)
		{
			return null;
		}

		JToken record = node.SelectToken("level.worldRecordGlobal.record");
		string authorId = node.Value<string>("authorId");

		return new LevelBoard
		{
			WorldRecordTime = record?.Value<float?>("time") ?? 0f,
			WorldRecordHolder = record?.SelectToken("user.steamName")?.Value<string>(),
			WorldRecordHolderId = record?.SelectToken("user.steamId")?.Value<string>(),
			ApexTime = node.Value<float?>("validationTimeApex") ?? 0f,
			ExpertTime = node.Value<float?>("validationTimeExpert") ?? 0f,
			AuthorId = authorId,
			HeldByYou = you != null && record?.SelectToken("user.steamId")?.Value<string>() == you,
			MadeByYou = you != null && authorId == you,
			NewToYou = you != null && authorId != you && node.SelectToken("level.yours.nodes[0]") == null,
			BigThree = BigThreeTimes(node.SelectToken("level.personalBestGlobals.nodes"))
		};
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

	/// <summary>The Big 3's times by Steam id, or none unless all three have one.</summary>
	private static Dictionary<string, float> BigThreeTimes(JToken nodes)
	{
		Dictionary<string, float> times = (nodes ?? new JArray())
			.Where(node => node.SelectToken("record.time") != null && node.SelectToken("user.steamId") != null)
			.ToDictionary(node => node.SelectToken("user.steamId").Value<string>(),
				node => node.SelectToken("record.time").Value<float>());

		return times.Count == _bigThree.Length ? times : new Dictionary<string, float>();
	}

	private static string RecordBounds(LevelPool pool, HuntMedal poolMedal)
	{
		return pool switch
		{
			LevelPool.NoRecords => "pMaxRecords: 0",
			LevelPool.Unbeaten => "pMinRecords: 1",
			LevelPool.Beaten when poolMedal is HuntMedal.Apex or HuntMedal.Expert => $"pMinRecords: {_minRecordsForMedals}",
			LevelPool.Beaten => "pMinRecords: 1",
			_ => ""
		};
	}

	private static bool Keeps(LevelPool pool, HuntMedal poolMedal, LevelItem level)
	{
		return pool switch
		{
			LevelPool.Unbeaten => Unbeaten(level, level.TimeOf(poolMedal)),
			LevelPool.Beaten => level.WorldRecordTime > 0f && level.WorldRecordTime <= level.TimeOf(poolMedal),
			_ => true
		};
	}

	private static bool Unbeaten(LevelItem level, float medalTime)
	{
		return medalTime > 0f && level.WorldRecordTime > medalTime;
	}

	/// <summary>
	///     Whether GTR's times leave something to hunt: an author time, and a gold no faster than it. A level without
	///     them would only be written off as broken on arrival.
	/// </summary>
	private static bool Huntable(LevelItem level)
	{
		return level.ValidationTimeAuthor > 0f && level.ValidationTimeGold >= level.ValidationTimeAuthor;
	}

	private async Task<List<LevelItem>> GetRandomLevelsAsync(string recordBounds)
	{
		try
		{
			Logger.LogDebug($"Fetching {_batchSize} random levels with max author time of {_maxAuthorTime} seconds.");
			GraphQLRequest query = new()
			{
				Query = $$$"""
				           query GetRandomLevel {
				             zRtm(
				               pMaxAuthorTime: {{{_maxAuthorTime}}}
				               pSampleSize: {{{_batchSize}}}
				               {{{recordBounds}}}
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
				           """
			};
			GraphQLResponse<Root> response = await _graphQLClient.SendQueryAsync<Root>(query).ConfigureAwait(false);
			Logger.LogDebug($"Fetched random levels with max author time of {_maxAuthorTime} seconds.");

			if (response.Errors != null && response.Errors.Any())
			{
				Logger.LogError(
					$"GraphQL response contains errors: {string.Join(", ", response.Errors.Select(e => e.Message))}");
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

				levelItems.Add(new LevelItem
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
					CreatedAt = node.CreatedAt
				});
			}

			Logger.LogInfo($"Successfully retrieved {levelItems.Count} random levels");
			return levelItems;
		}
		catch (Exception ex)
		{
			Logger.LogError($"GraphQL GetRandomLevelsAsync failed: {ex.Message}");
			throw;
		}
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
			Variables = new { ids = levels.Select(level => level.LevelId).Distinct().ToArray() }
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

		foreach (JToken node in nodes)
		{
			AddRecordTimes(levels, node);
		}
	}

	private static void AddRecordTimes(List<LevelItem> levels, JToken node)
	{
		string uid = node.Value<string>("fileUid");
		LevelItem level =
			levels.FirstOrDefault(item => string.Equals(item.FileUid, uid, StringComparison.OrdinalIgnoreCase));

		if (level == null)
		{
			return;
		}

		level.ApexTime = node.Value<float?>("validationTimeApex") ?? 0f;
		level.ExpertTime = node.Value<float?>("validationTimeExpert") ?? 0f;
		level.WorldRecordTime = node.SelectToken("level.worldRecordGlobal.record.time")?.Value<float?>() ?? 0f;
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
}
