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

	/// <summary>The connection failed or ended. It never comes back, a new one has to be made.</summary>
	public bool Lost { get; private set; }

	public override void OnConnected(ConnectionInfo info)
	{
		base.OnConnected(info);
		Logger.LogInfo($"LinkConnection: Connected directly to {info.Identity.SteamId}.");
	}

	public override void OnDisconnected(ConnectionInfo info)
	{
		base.OnDisconnected(info);
		Lost = true;
		Close();
		Logger.LogInfo($"LinkConnection: No direct connection to {info.Identity.SteamId} ({info.EndReason}).");
	}

	public override void OnMessage(IntPtr data, int size, long messageNum, long recvTime, int channel)
	{
		byte[] bytes = new byte[size];

		Marshal.Copy(data, bytes, 0, size);
		_received.Add(Encoding.UTF8.GetString(bytes));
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
