using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using Steamworks;
using Steamworks.Data;
using UnityEngine;
using ZeepkistClient;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Link;

/// <summary>
///     The direct connection between the ATH of a multiplayer hunt's host and the ATH of everyone else in the lobby,
///     relayed by Steam. The host sends the hunt as it stands; without a connection the server message still carries it.
/// </summary>
public class HuntLink : IDisposable
{
	/// <summary>Which of a player's Steam connections is ATH's. Host and guests need the same.</summary>
	private const int _port = 3110;

	private const float _tickSeconds = 0.1f;

	/// <summary>How often the clock goes out without any news. The guests count on by themselves in between.</summary>
	private const float _clockSeconds = 5f;

	/// <summary>How often a guest tries before the host counts as one without a direct connection, like an older ATH.</summary>
	private const int _maxAttempts = 5;

	/// <summary>The wait after the first failed attempt. It doubles with each one.</summary>
	private const float _retrySeconds = 5f;

	private readonly TickBehaviour _behaviour;

	private readonly CommunityWatch _watch;

	private int _attempts;

	private LinkConnection _connection;

	/// <summary>The host the attempts and the connection are for, 0 for none.</summary>
	private ulong _hostId;

	/// <summary>The lobby a hunt was seen in. The connection stays up in it, also between two hunts.</summary>
	private string _huntLobbyId;

	/// <summary>What the guests were last told, its times aside, or null while there was no hunt.</summary>
	private string _news;

	private float _retryAt;

	private float _sentAt;

	private LinkSocket _socket;

	private float _tickAt;

	public HuntLink(CommunityWatch watch)
	{
		_watch = watch;
		_behaviour = TickBehaviour.Create(nameof(HuntLink), Tick);
	}

	/// <summary>The rule code of the hunt this player is setting up in their lobby, or null.</summary>
	public string SetupCode { get; set; }

	public void Dispose()
	{
		if (_behaviour != null)
		{
			Object.Destroy(_behaviour.gameObject);
		}

		if (!SteamClient.IsValid)
		{
			return;
		}

		StopHosting();
		Leave();
	}

	private static void Send(string text, IEnumerable<Connection> guests)
	{
		foreach (Connection guest in guests)
		{
			Result result = guest.SendMessage(text);

			LinkTraffic.Sent(guest, text);

			if (result != Result.OK)
			{
				Logger.LogDebug($"HuntLink: A message to connection {guest.Id} did not go out: {result}.");
			}
		}
	}

	private void Connect()
	{
		if (_hostId == 0UL || _attempts >= _maxAttempts || Time.unscaledTime < _retryAt)
		{
			return;
		}

		try
		{
			_connection = SteamNetworkingSockets.ConnectRelay<LinkConnection>(_hostId, _port);
			Logger.LogInfo($"HuntLink: Connecting directly to the host {_hostId}, attempt {_attempts + 1}.");
		}
		catch (Exception e)
		{
			Logger.LogWarning($"HuntLink: Steam made no connection: {e.Message}");
			RetryLater();
		}
	}

	private void Follow()
	{
		ulong hostId = ZeepkistNetwork.PlayerList.FirstOrDefault(player => player.isHost)?.SteamID ?? 0UL;

		if (hostId != _hostId)
		{
			Leave();
			_hostId = hostId;
		}

		if (_connection == null)
		{
			Connect();
			return;
		}

		foreach (string text in _connection.TakeReceived())
		{
			_attempts = 0;
			_watch.ReadLink(text);
		}

		if (!_connection.Lost)
		{
			return;
		}

		_connection = null;
		_watch.LoseLink();
		RetryLater();
	}

	/// <summary>
	///     News go to everyone at once, the clock every few seconds, and who just connected gets the hunt as it stands. A
	///     new host who has not taken the hunt over yet says nothing.
	/// </summary>
	private void Host()
	{
		if (_socket == null && !Listen())
		{
			return;
		}

		// Guests have nothing to say, but what they send would pile up unread.
		_socket.Receive();

		CommunityMessage hunt = OwnHunt();
		string news = hunt == null ? SetupMessage() : hunt.News();
		string text = hunt == null ? news : hunt.Hidden();

		if (news != _news || IsClockDue(hunt))
		{
			Send(text ?? CommunityMessage.NoHunt, _socket.Connected);
			_news = news;
			_sentAt = Time.unscaledTime;
			_socket.Newcomers.Clear();
			return;
		}

		if (text == null || _socket.Newcomers.Count == 0)
		{
			return;
		}

		Send(text, _socket.Newcomers);
		_socket.Newcomers.Clear();
	}

	/// <summary>The clock only runs while the host races.</summary>
	private bool IsClockDue(CommunityMessage hunt)
	{
		return hunt != null && !hunt.IsOver && GameStateObserver.IsRacing && Time.unscaledTime - _sentAt >= _clockSeconds;
	}

	/// <summary>Whether the lobby has or had a hunt. Any other lobby is none of ATH's business.</summary>
	private bool IsNeeded()
	{
		string lobbyId = GameStateObserver.LobbyId;

		if (lobbyId == null)
		{
			_huntLobbyId = null;
			return false;
		}

		if (SetupCode != null || _watch.SeesHunt)
		{
			_huntLobbyId = lobbyId;
		}

		return _huntLobbyId == lobbyId;
	}

	/// <summary>The player is the host now, the host changed, or the lobby is left.</summary>
	private void Leave()
	{
		if (_hostId == 0UL)
		{
			return;
		}

		_connection?.HangUp();
		_connection = null;
		_hostId = 0UL;
		_attempts = 0;
		_retryAt = 0f;
		_watch.LoseLink();
	}

	private bool Listen()
	{
		if (Time.unscaledTime < _retryAt)
		{
			return false;
		}

		try
		{
			_socket = SteamNetworkingSockets.CreateRelaySocket<LinkSocket>(_port);
			Logger.LogInfo("HuntLink: Hosting, the lobby's players with ATH can connect directly.");
			return true;
		}
		catch (Exception e)
		{
			Logger.LogWarning($"HuntLink: Steam opened no socket, the server message has to do: {e.Message}");
			_retryAt = Time.unscaledTime + _retrySeconds;
			return false;
		}
	}

	/// <summary>The hunt this player runs, or the result of the one they just stopped. Another host's is not theirs to tell.</summary>
	private CommunityMessage OwnHunt()
	{
		CommunityMessage message = _watch.Message;

		if (message == null || (_watch.Hosted == null && !message.IsOver))
		{
			return null;
		}

		return message;
	}

	private void RetryLater()
	{
		_retryAt = Time.unscaledTime + _retrySeconds * (1 << _attempts);
		_attempts++;

		if (_attempts < _maxAttempts)
		{
			return;
		}

		Logger.LogInfo("HuntLink: The host takes no direct connection, the hunt comes from the server message.");
	}

	private string SetupMessage()
	{
		return SetupCode == null ? null : CommunityMessage.Waiting(SetupCode);
	}

	private void StopHosting()
	{
		if (_socket == null)
		{
			return;
		}

		_socket.Shut();
		_socket = null;
		_news = null;
		_retryAt = 0f;
		Logger.LogInfo("HuntLink: No longer hosting.");
	}

	private void Tick()
	{
		if (Time.unscaledTime < _tickAt || !SteamClient.IsValid)
		{
			return;
		}

		_tickAt = Time.unscaledTime + _tickSeconds;

		if (!IsNeeded())
		{
			StopHosting();
			Leave();
			return;
		}

		if (GameStateObserver.IsLobbyHost)
		{
			Leave();
			Host();
			return;
		}

		StopHosting();
		Follow();
	}
}
