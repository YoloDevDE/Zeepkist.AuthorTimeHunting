using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Util;
using Steamworks;
using Steamworks.Data;
using ZeepkistClient;

namespace AuthorTimeHunting.Link;

/// <summary>The host's end of the direct connection. Only who is in the lobby gets in.</summary>
public class LinkSocket : SocketManager
{
	/// <summary>Who connected and has not been told of the hunt yet.</summary>
	public List<Connection> Newcomers { get; } = [];

	public override void OnConnected(Connection connection, ConnectionInfo info)
	{
		base.OnConnected(connection, info);
		Newcomers.Add(connection);
		LinkTraffic.Open(connection, info.Identity.SteamId, "Hunt");
		Logger.LogInfo($"LinkSocket: {info.Identity.SteamId} is connected directly, {Connected.Count} in all.");
	}

	public override void OnConnecting(Connection connection, ConnectionInfo info)
	{
		ulong steamId = info.Identity.SteamId;

		if (ZeepkistNetwork.PlayerList.All(player => player.SteamID != steamId))
		{
			Logger.LogWarning($"LinkSocket: {steamId} is not in the lobby, their connection is turned down.");
			Connecting.Remove(connection);
			connection.Close();
			return;
		}

		connection.Accept();
	}

	public override void OnDisconnected(Connection connection, ConnectionInfo info)
	{
		base.OnDisconnected(connection, info);
		Newcomers.Remove(connection);
		LinkTraffic.Shut(connection);
		Logger.LogInfo($"LinkSocket: {info.Identity.SteamId} is disconnected ({info.EndReason}), {Connected.Count} left.");
	}

	/// <summary>Tells everyone connected goodbye and stops listening.</summary>
	public void Shut()
	{
		foreach (Connection connection in Connected.Concat(Connecting).ToList())
		{
			LinkTraffic.Shut(connection);
			connection.Close();
		}

		Close();
	}
}
