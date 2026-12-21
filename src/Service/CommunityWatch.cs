using System;
using AuthorTimeHunting.States.Community;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Reads the server message of the lobby the player is in. When it is a Community Medal Hunt's, it holds what the
///     host wrote and counts the countdowns down between two messages, while a level is raced, like the host's clock.
/// </summary>
public class CommunityWatch : IDisposable
{
	/// <summary>The server message. Its other types are the vote skip's and the lobby clearing both.</summary>
	private const byte _voteSkip = 1;

	private const byte _cleared = 3;

	private readonly GameStateObserver _gameState;

	private TimeSpan _banked;

	/// <summary>When each countdown was last read, on <see cref="Raced" />.</summary>
	private TimeSpan _clockReadAt;

	private TimeSpan _nextReadAt;

	private DateTime? _runningSince;

	private TimeSpan _snipeReadAt;

	public CommunityWatch(GameStateObserver gameState)
	{
		_gameState = gameState;
		ZeepkistNetwork.LobbyMessageReceived += OnLobbyMessage;
		gameState.BecameRacing += OnBecameRacing;
		gameState.StoppedRacing += OnStoppedRacing;
		gameState.LocationChanged += Clear;

		if (GameStateObserver.IsRacing)
		{
			OnBecameRacing();
		}
	}

	/// <summary>The hunt's last message, or null when the lobby runs no Community Medal Hunt.</summary>
	public CommunityMessage Message { get; private set; }

	public TimeSpan Clock => Left(Message.Clock, _clockReadAt);

	public TimeSpan? Snipe => Message.Snipe == null ? null : Left(Message.Snipe.Value, _snipeReadAt);

	public TimeSpan? NextLevel => Message.NextLevel == null ? null : Left(Message.NextLevel.Value, _nextReadAt);

	/// <summary>How long levels have been raced since the watch began. It only ever runs on.</summary>
	private TimeSpan Raced => _banked + (_runningSince == null ? TimeSpan.Zero : DateTime.UtcNow - _runningSince.Value);

	public void Dispose()
	{
		ZeepkistNetwork.LobbyMessageReceived -= OnLobbyMessage;
		_gameState.BecameRacing -= OnBecameRacing;
		_gameState.StoppedRacing -= OnStoppedRacing;
		_gameState.LocationChanged -= Clear;
	}

	private void OnLobbyMessage(byte type, Color colour, string text)
	{
		if (type == _voteSkip)
		{
			return;
		}

		CommunityMessage read = type == _cleared ? null : CommunityMessage.Read(text);

		if (read == null)
		{
			Clear();
			return;
		}

		Take(read);
	}

	/// <summary>
	///     A countdown only shows whole minutes, and a message is sent the moment one changes - so a changed value is
	///     the exact time left. An unchanged one is still counting, and the watch keeps counting it. A new target time
	///     is a new level, whose countdown starts over even if it reads the same.
	/// </summary>
	private void Take(CommunityMessage read)
	{
		CommunityMessage last = Message;
		TimeSpan now = Raced;
		bool newLevel = last == null || last.TargetTime != read.TargetTime;

		if (last == null || last.Clock != read.Clock)
		{
			_clockReadAt = now;
		}

		if (last == null || last.Snipe != read.Snipe)
		{
			_snipeReadAt = now;
		}

		if (newLevel || last.NextLevel != read.NextLevel)
		{
			_nextReadAt = now;
		}

		Message = read;
		Hold(read.Paused);
	}

	/// <summary>A paused hunt's countdowns stand still, as the host's do, and run on with it.</summary>
	private void Hold(bool paused)
	{
		if (paused)
		{
			OnStoppedRacing();
			return;
		}

		if (GameStateObserver.IsRacing)
		{
			OnBecameRacing();
		}
	}

	private TimeSpan Left(TimeSpan read, TimeSpan readAt)
	{
		TimeSpan left = read - (Raced - readAt);

		return left < TimeSpan.Zero ? TimeSpan.Zero : left;
	}

	private void Clear()
	{
		Message = null;
	}

	private void OnBecameRacing()
	{
		if (_runningSince != null || (Message != null && Message.Paused))
		{
			return;
		}

		_runningSince = DateTime.UtcNow;
	}

	private void OnStoppedRacing()
	{
		if (_runningSince == null)
		{
			return;
		}

		_banked += DateTime.UtcNow - _runningSince.Value;
		_runningSince = null;
	}
}
