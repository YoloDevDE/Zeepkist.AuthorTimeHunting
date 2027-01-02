using System;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Link;
using Steamworks;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     Another player of the duel: their score, and the player's own line to them. What they say comes in through the
///     <see cref="DuelSocket" />, so everyone's part is the same however many play.
/// </summary>
public class DuelRival(ulong steamId, string name, Color32 color)
{
	private const float _retrySeconds = 3f;

	private LinkConnection _line;

	/// <summary>What goes out first on every new connection. Null until there is something to say.</summary>
	private DuelMessage _opening;

	private float _retryAt;

	public ulong SteamId { get; } = steamId;

	public string Name { get; } = name;

	/// <summary>Their chat color, taken in the lobby the duel began in.</summary>
	public Color32 Color { get; } = color;

	public DuelScore Score { get; set; } = new();

	/// <summary>Their hunt once the duel is decided for them, or null before.</summary>
	public RunRecord Report { get; set; }

	/// <summary>Whether that is their whole hunt. Who loses can still have the level they are on.</summary>
	public bool ReportIsFinal { get; set; }

	/// <summary>They gave up, or their connection stayed away too long.</summary>
	public bool Gone { get; set; }

	/// <summary>When their last message came in.</summary>
	public float HeardAt { get; set; } = Time.unscaledTime;

	/// <summary>Whether the opening is out on the connection as it stands.</summary>
	public bool IsReached { get; private set; }

	/// <summary>Says <paramref name="opening" /> first on every connection from now on, and makes one if there is none.</summary>
	public void Call(int port, DuelMessage opening)
	{
		_opening = opening;

		if (_line != null)
		{
			return;
		}

		Connect(port);
	}

	/// <summary>Ends the line for good. What was sent before still arrives.</summary>
	public void HangUp(DuelEnd reason)
	{
		_line?.HangUp(true, (int)reason, reason.ToString());
		_line = null;
		_opening = null;
		IsReached = false;
	}

	/// <summary>Says it now, or as soon as they are reached, and again on every new connection.</summary>
	public void Say(int port, DuelMessage message)
	{
		Call(port, message);
		Send(message);
	}

	public void Send(DuelMessage message)
	{
		if (!IsReached)
		{
			return;
		}

		string text = message.Write();
		Result result = _line.Connection.SendMessage(text);

		LinkTraffic.Sent(_line.Connection, text);

		if (result != Result.OK)
		{
			Logger.LogDebug($"DuelRival: A {message.Kind} to {SteamId} did not go out: {result}.");
		}
	}

	/// <summary>
	///     Keeps the line up, and connects anew after a while when it is lost. Gives the reason they hung up for, or null
	///     when they did not.
	/// </summary>
	public DuelEnd? Tick(int port)
	{
		if (_opening == null || Gone)
		{
			return null;
		}

		if (_line == null)
		{
			Reconnect(port);
			return null;
		}

		if (_line.Lost)
		{
			return Drop();
		}

		if (!_line.Connected || IsReached)
		{
			return null;
		}

		IsReached = true;
		Send(_opening);

		return null;
	}

	private void Connect(int port)
	{
		_retryAt = Time.unscaledTime + _retrySeconds;

		try
		{
			_line = SteamNetworkingSockets.ConnectRelay<LinkConnection>(SteamId, port);
			_line.Channel = "Duel";
			Logger.LogInfo($"DuelRival: Connecting to {SteamId}.");
		}
		catch (Exception e)
		{
			Logger.LogWarning($"DuelRival: Steam made no connection to {SteamId}: {e.Message}");
		}
	}

	private DuelEnd Drop()
	{
		DuelEnd reason = (DuelEnd)(int)_line.ConnectionInfo.EndReason;

		_line = null;
		IsReached = false;
		_retryAt = Time.unscaledTime + _retrySeconds;

		return reason;
	}

	private void Reconnect(int port)
	{
		if (Time.unscaledTime < _retryAt)
		{
			return;
		}

		Connect(port);
	}
}
