using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using AuthorTimeHunting.Util;
using Steamworks;
using Steamworks.Data;

namespace AuthorTimeHunting.Link;

/// <summary>The player's end of a direct connection to another one: the lobby's host, or a duel's opponent.</summary>
public class LinkConnection : ConnectionManager
{
	/// <summary>What the other one sent and nobody has read yet, oldest first.</summary>
	private readonly List<string> _received = [];

	/// <summary>What the line is for, as the Network Log names it.</summary>
	public string Channel { get; set; } = "Hunt";

	/// <summary>The connection failed or ended. It never comes back, a new one has to be made.</summary>
	public bool Lost { get; private set; }

	/// <summary>Ends the connection, with a reason the other one gets. What was sent before still arrives while it lingers.</summary>
	public void HangUp(bool linger = false, int reason = 0, string words = "")
	{
		LinkTraffic.Shut(Connection);
		Close(linger, reason, words);
	}

	public override void OnConnected(ConnectionInfo info)
	{
		base.OnConnected(info);
		LinkTraffic.Open(Connection, info.Identity.SteamId, Channel);
		Logger.LogInfo($"LinkConnection: Connected directly to {info.Identity.SteamId}.");
	}

	public override void OnDisconnected(ConnectionInfo info)
	{
		base.OnDisconnected(info);
		Lost = true;
		HangUp();
		Logger.LogInfo($"LinkConnection: No direct connection to {info.Identity.SteamId} ({info.EndReason}).");
	}

	public override void OnMessage(IntPtr data, int size, long messageNum, long recvTime, int channel)
	{
		byte[] bytes = new byte[size];

		Marshal.Copy(data, bytes, 0, size);
		string text = Encoding.UTF8.GetString(bytes);

		LinkTraffic.Received(Connection, text);
		_received.Add(text);
	}

	/// <summary>Everything the other one sent since the last call, oldest first.</summary>
	public List<string> TakeReceived()
	{
		Receive();
		List<string> received = [.. _received];
		_received.Clear();

		return received;
	}
}
