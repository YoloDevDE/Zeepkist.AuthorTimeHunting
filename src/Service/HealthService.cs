using System;
using System.Diagnostics;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using AuthorTimeHunting.Util;
using Steamworks;
using ZeepkistClient;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Asks what a hunt depends on whether it is still there. GTR is one backend with two doors: GraphQL, where ATH
///     reads levels and records, gets a real query; the backend the GTR mod uploads records to only a plain GET,
///     where any answer counts as up. Steam is asked whether this game is logged on, which Zeepkist Online needs.
///     Zeepkist's own server: the connection's round trip while the game is connected to it, else a ping to its
///     host, which only says the machine is there.
/// </summary>
public class HealthService : IDisposable
{
	private const int _pingTimeoutMs = 3000;

	/// <summary>
	///     How often a check that holds hunts back asks before it says down, so one lost answer does not lock the
	///     Start button.
	/// </summary>
	private const int _attempts = 3;

	private static readonly TimeSpan _requestTimeout = TimeSpan.FromSeconds(8);

	private static readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(1);

	private readonly GraphQLService _graphQL;

	private readonly HttpClient _http = new() { Timeout = _requestTimeout };

	public HealthService(GraphQLService graphQL)
	{
		_graphQL = graphQL;
	}

	public HealthStatus GraphQl { get; } = new("GTR");

	public HealthStatus Gtr { get; } = new("GTR upload");

	public HealthStatus Steam { get; } = new("Steam");

	public HealthStatus Zeepkist { get; } = new("Zeepkist");

	public bool IsChecking { get; private set; }

	public void Dispose()
	{
		_http.Dispose();
	}

	public void Refresh()
	{
		if (IsChecking)
		{
			return;
		}

		_ = RefreshAsync();
	}

	private static bool Answered(PingReply reply)
	{
		return reply != null && reply.Status == IPStatus.Success;
	}

	private static string Describe(Exception e)
	{
		if (e is TaskCanceledException)
		{
			return $"no answer within {_requestTimeout.TotalSeconds:F0}s";
		}

		return e.InnerException?.Message ?? e.Message;
	}

	/// <summary>One ping, after a pause when it is a retry. Null when it could not be sent at all.</summary>
	private static async Task<PingReply> TryPingAsync(string host, int attempt)
	{
		if (attempt > 0)
		{
			await Task.Delay(_retryDelay);
		}

		try
		{
			using Ping ping = new();

			return await ping.SendPingAsync(host, _pingTimeoutMs);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"HealthService: Zeepkist ping {attempt + 1} failed: {e.Message}");

			return null;
		}
	}

	/// <summary>Down only once every one of <see cref="_attempts" /> queries failed. The time is the last query's.</summary>
	private async Task CheckGraphQlAsync()
	{
		(string Error, long Ms) result = ("not asked", 0L);

		for (int attempt = 0; attempt < _attempts && result.Error != null; attempt++)
		{
			result = await TryGraphQlAsync(attempt);
		}

		GraphQl.Report(result.Error == null, result.Error ?? "answered a query", result.Ms);
	}

	private async Task CheckGtrAsync()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();

		try
		{
			HttpResponseMessage response = await _http.GetAsync(Plugin.Instance.MyConfig.GtrUrl.Value);
			stopwatch.Stop();

			GtrUp(response, stopwatch.ElapsedMilliseconds);
		}
		catch (Exception e)
		{
			stopwatch.Stop();
			Logger.LogWarning($"HealthService: GTR check failed: {e.Message}");
			Gtr.Report(false, Describe(e), stopwatch.ElapsedMilliseconds);
		}
	}

	/// <summary>
	///     Logged on means the game can get the ticket Zeepkist Online asks for. On Steam's weekly maintenance it
	///     cannot, and no lobby opens.
	/// </summary>
	private void CheckSteam()
	{
		bool loggedOn = SteamClient.IsValid && SteamClient.IsLoggedOn;

		Steam.ReportLocal(loggedOn, loggedOn ? "logged on" : "not logged on - Zeepkist Online needs it");
	}

	/// <summary>
	///     Connected, the game already times every message to the server, so its round trip is the real answer.
	///     Read before the first await, while still on the game's thread.
	/// </summary>
	private async Task CheckZeepkistAsync()
	{
		NetworkClient client = ZeepkistNetwork.NetworkClient;

		if (client != null && client.RTT > 0d)
		{
			string server = ZeepkistNetwork.CurrentLobby != null ? "game server" : "master server";

			Zeepkist.Report(true, $"connected to the {server}", (long)(client.RTT * 1000d));
			return;
		}

		NetworkClientManager manager = NetworkClientManager.Instance;
		bool known = manager != null && manager.ServerSettings != null;

		await PingZeepkistAsync(known ? manager.ServerSettings.IP : null);
	}

	private void GtrUp(HttpResponseMessage response, long latencyMs)
	{
		Gtr.Report(true, $"answered {(int)response.StatusCode}", latencyMs);
		response.Dispose();
	}

	/// <summary>Down only once every one of <see cref="_attempts" /> pings went unanswered.</summary>
	private async Task PingZeepkistAsync(string host)
	{
		if (string.IsNullOrEmpty(host))
		{
			Zeepkist.ReportLocal(false, "the game has not said where its server is yet");
			return;
		}

		PingReply reply = null;

		for (int attempt = 0; attempt < _attempts && !Answered(reply); attempt++)
		{
			reply = await TryPingAsync(host, attempt);
		}

		if (!Answered(reply))
		{
			Zeepkist.Report(false, $"{host} answered none of {_attempts} pings", _pingTimeoutMs);
			return;
		}

		Zeepkist.Report(true, $"{host} answers a ping, not connected", reply.RoundtripTime);
	}

	private async Task RefreshAsync()
	{
		IsChecking = true;
		CheckSteam();

		try
		{
			await Task.WhenAll(CheckGraphQlAsync(), CheckGtrAsync(), CheckZeepkistAsync());
		}
		finally
		{
			IsChecking = false;
			Logger.LogInfo(
				$"HealthService: GTR {GraphQl.Verdict}, GTR upload {Gtr.Verdict}, Steam {Steam.Verdict}, " +
				$"Zeepkist {Zeepkist.Verdict}."
			);
		}
	}

	/// <summary>One query, after a pause when it is a retry: what went wrong, or null, and how long it took.</summary>
	private async Task<(string Error, long Ms)> TryGraphQlAsync(int attempt)
	{
		if (attempt > 0)
		{
			await Task.Delay(_retryDelay);
		}

		Stopwatch stopwatch = Stopwatch.StartNew();

		try
		{
			string error = await _graphQL.PingAsync();

			return (error, stopwatch.ElapsedMilliseconds);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"HealthService: GraphQL check {attempt + 1} failed: {e.Message}");

			return (Describe(e), stopwatch.ElapsedMilliseconds);
		}
	}
}
