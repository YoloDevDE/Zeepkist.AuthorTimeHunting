using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using AuthorTimeHunting.Link;
using AuthorTimeHunting.Util;
using Steamworks;
using Steamworks.Data;
using ZeepkistClient;

namespace AuthorTimeHunting.Duel;

/// <summary>Where the others' messages come in. Only who is in the lobby or in the duel gets through.</summary>
public class DuelSocket : SocketManager
{
	private readonly Dictionary<Connection, ulong> _callers = new();

	private readonly List<DuelHangUp> _hangUps = [];

	private readonly List<DuelLetter> _letters = [];

	/// <summary>The players of the duel, who share no lobby any more once it is on.</summary>
	public HashSet<ulong> Rivals { get; } = [];

	/// <summary>Ends the player's connections and tells them why.</summary>
	public void HangUp(ulong steamId, DuelEnd reason)
	{
		foreach (Connection connection in _callers.Where(caller => caller.Value == steamId).Select(caller => caller.Key).ToList())
		{
			_callers.Remove(connection);
			Connected.Remove(connection);
			LinkTraffic.Shut(connection);
			connection.Close(true, (int)reason, reason.ToString());
		}
	}

	public override void OnConnected(Connection connection, ConnectionInfo info)
	{
		base.OnConnected(connection, info);
		_callers[connection] = info.Identity.SteamId;
		LinkTraffic.Open(connection, info.Identity.SteamId, "Duel");
		Logger.LogInfo($"DuelSocket: {info.Identity.SteamId} is connected.");
	}

	public override void OnConnecting(Connection connection, ConnectionInfo info)
	{
		ulong steamId = info.Identity.SteamId;

		if (!Rivals.Contains(steamId) && !IsInLobby(steamId))
		{
			Logger.LogWarning($"DuelSocket: {steamId} is neither in the lobby nor in the duel, turned down.");
			Connecting.Remove(connection);
			connection.Close();
			return;
		}

		connection.Accept();
	}

	public override void OnDisconnected(Connection connection, ConnectionInfo info)
	{
		base.OnDisconnected(connection, info);
		_callers.Remove(connection);
		LinkTraffic.Shut(connection);
		_hangUps.Add(new DuelHangUp(info.Identity.SteamId, (DuelEnd)(int)info.EndReason));
		Logger.LogInfo($"DuelSocket: {info.Identity.SteamId} is disconnected ({(int)info.EndReason}).");
	}

	public override void OnMessage(
		Connection connection,
		NetIdentity identity,
		IntPtr data,
		int size,
		long messageNum,
		long recvTime,
		int channel
	)
	{
		if (!_callers.TryGetValue(connection, out ulong from))
		{
			return;
		}

		byte[] bytes = new byte[size];

		Marshal.Copy(data, bytes, 0, size);
		string text = Encoding.UTF8.GetString(bytes);

		LinkTraffic.Received(connection, text);
		_letters.Add(new DuelLetter(from, text));
	}

	/// <summary>Ends every connection and stops listening.</summary>
	public void Shut()
	{
		foreach (Connection connection in Connected.Concat(Connecting).ToList())
		{
			LinkTraffic.Shut(connection);
			connection.Close();
		}

		Close();
	}

	/// <summary>Every connection that ended since the last call, oldest first.</summary>
	public List<DuelHangUp> TakeHangUps()
	{
		List<DuelHangUp> hangUps = [.. _hangUps];
		_hangUps.Clear();

		return hangUps;
	}

	/// <summary>Every message since the last call, oldest first.</summary>
	public List<DuelLetter> TakeLetters()
	{
		Receive();
		List<DuelLetter> letters = [.. _letters];
		_letters.Clear();

		return letters;
	}

	private static bool IsInLobby(ulong steamId)
	{
		return ZeepkistNetwork.PlayerList != null && ZeepkistNetwork.PlayerList.Any(player => player.SteamID == steamId);
	}
}
