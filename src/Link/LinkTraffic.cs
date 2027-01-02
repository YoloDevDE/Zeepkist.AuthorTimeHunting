using System.Collections.Generic;
using System.Linq;
using Steamworks;
using Steamworks.Data;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.Link;

/// <summary>
///     Notes every message ATH sends to other players or the server and gets from them, for Devmode's Network Log. Without
///     Devmode it only knows which lines are up.
/// </summary>
public static class LinkTraffic
{
	public const int HistorySeconds = 60;

	/// <summary>What a message over Zeepkist's server is filed under.</summary>
	public const string ServerChannel = "Server";

	private const int _mostPackets = 400;

	private const string _server = "Zeepkist server";

	private static readonly List<LinkLine> _lines = [];

	private static readonly List<LinkPacket> _packets = [];

	private static readonly List<LinkSecond> _seconds = [];

	private static LinkSecond _now = new();

	private static float _secondSince;

	public static IReadOnlyList<LinkLine> Lines => _lines;

	/// <summary>The last messages, oldest first.</summary>
	public static IReadOnlyList<LinkPacket> Packets => _packets;

	/// <summary>The last minute, oldest second first.</summary>
	public static IReadOnlyList<LinkSecond> Seconds => _seconds;

	/// <summary>Nothing new is noted while it is paused, so the log can be read.</summary>
	public static bool Paused { get; set; }

	private static bool Notes => Developer.Developer.On && !Paused;

	public static void Clear()
	{
		_packets.Clear();
		_seconds.Clear();
		_now = new LinkSecond();
	}

	public static void Open(Connection connection, ulong steamId, string channel)
	{
		Shut(connection);
		_lines.Add(new LinkLine(connection, NameOf(steamId), channel));
	}

	public static void Received(Connection connection, string text)
	{
		Note(connection, false, text);
	}

	/// <summary>Called every frame in Devmode: closes each second and asks Steam how the lines are.</summary>
	public static void Sample()
	{
		if (Paused || Time.unscaledTime - _secondSince < 1f)
		{
			return;
		}

		_secondSince = Time.unscaledTime;
		Measure();
		_now.Ping = _lines.Count == 0 ? 0 : _lines.Max(line => line.Ping);
		_seconds.Add(_now);
		_now = new LinkSecond();

		if (_seconds.Count <= HistorySeconds)
		{
			return;
		}

		_seconds.RemoveAt(0);
	}

	public static void Sent(Connection connection, string text)
	{
		Note(connection, true, text);
	}

	public static void Shut(Connection connection)
	{
		_lines.RemoveAll(line => line.Connection == connection);
	}

	/// <summary>A server message or a chat line with the hunt in it, which reach everyone over Zeepkist's server.</summary>
	public static void ThroughServer(bool isOut, string text)
	{
		if (!Notes)
		{
			return;
		}

		Keep(new LinkPacket(isOut, ServerChannel, _server, text));
	}

	private static void Count(LinkLine line, LinkPacket packet)
	{
		if (line == null)
		{
			return;
		}

		if (packet.IsOut)
		{
			line.BytesOut += packet.Bytes;
			return;
		}

		line.BytesIn += packet.Bytes;
	}

	private static void Keep(LinkPacket packet)
	{
		_packets.Add(packet);
		_now.BytesIn += packet.IsOut ? 0 : packet.Bytes;
		_now.BytesOut += packet.IsOut ? packet.Bytes : 0;

		if (_packets.Count <= _mostPackets)
		{
			return;
		}

		_packets.RemoveAt(0);
	}

	private static void Measure()
	{
		if (!SteamClient.IsValid)
		{
			return;
		}

		foreach (LinkLine line in _lines)
		{
			ConnectionStatus status = line.Connection.QuickStatus();

			line.Ping = status.Ping;
			line.Quality = status.ConnectionQualityLocal;
		}
	}

	private static string NameOf(ulong steamId)
	{
		ZeepkistNetworkPlayer player = ZeepkistNetwork.PlayerList?.FirstOrDefault(known => known.SteamID == steamId);

		return player == null ? steamId.ToString() : player.Username;
	}

	private static void Note(Connection connection, bool isOut, string text)
	{
		if (!Notes)
		{
			return;
		}

		LinkLine line = _lines.FirstOrDefault(known => known.Connection == connection);
		LinkPacket packet = new(isOut, line?.Channel ?? "", line?.Who ?? "unknown", text);

		Keep(packet);
		Count(line, packet);
	}
}
