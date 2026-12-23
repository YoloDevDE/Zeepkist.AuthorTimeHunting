using System;
using AuthorTimeHunting.States.Community;
using UnityEngine;
using ZeepkistClient;
using Logger = AuthorTimeHunting.Util.Logger;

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

	/// <summary>
	///     How long the hunt outlives a cleared server message once a level is raced. The server clears it, vote skip
	///     and all, when a level changes, and the host's next message follows within a second of the next level.
	/// </summary>
	private static readonly TimeSpan _clearGrace = TimeSpan.FromSeconds(3);

	private static readonly TimeSpan _second = TimeSpan.FromSeconds(1);

	private readonly GameStateObserver _gameState;

	private TimeSpan _banked;

	/// <summary>When the server last cleared its message, or null while the hunt's message stands.</summary>
	private DateTime? _clearedAt;

	/// <summary>The hunt's clock to the millisecond as it stood at <see cref="_clockReadAt" />.</summary>
	private TimeSpan _clockBase;

	/// <summary>When each countdown was last read, on <see cref="Raced" />.</summary>
	private TimeSpan _clockReadAt;

	private CommunityMessage _message;

	private TimeSpan _nextReadAt;

	/// <summary>When the local player's last race began, so a level change counts against the grace only once raced.</summary>
	private DateTime _raceStartedAt;

	private DateTime? _runningSince;

	private TimeSpan _snipeReadAt;

	public CommunityWatch(GameStateObserver gameState)
	{
		_gameState = gameState;
		ZeepkistNetwork.LobbyMessageReceived += OnLobbyMessage;
		gameState.BecameRacing += OnBecameRacing;
		gameState.BecameRacing += OnRaceStarted;
		gameState.StoppedRacing += OnStoppedRacing;
		gameState.LocationChanged += Clear;

		if (GameStateObserver.IsRacing)
		{
			OnBecameRacing();
		}
	}

	/// <summary>The hunt's last message, or null when the lobby runs no Community Medal Hunt.</summary>
	public CommunityMessage Message => IsGone ? null : _message;

	/// <summary>
	///     The hunt's clock: counting down, or up on a hunt without one. In overtime it stays at zero, and while the
	///     team has the level it stands still.
	/// </summary>
	public TimeSpan Clock
	{
		get
		{
			if (IsHeld(_message))
			{
				return _clockBase;
			}

			return _message.CountsUp ? _clockBase + (Raced - _clockReadAt) : Left(_clockBase, _clockReadAt);
		}
	}

	public TimeSpan? Snipe => _message.Snipe == null ? null : Left(_message.Snipe.Value + _second, _snipeReadAt);

	public TimeSpan? NextLevel =>
		_message.NextLevel == null ? null : Left(_message.NextLevel.Value + _second, _nextReadAt);

	/// <summary>A cleared message is gone once a level has been raced past the grace: the podium and loading do not count.</summary>
	private bool IsGone => _clearedAt != null && GameStateObserver.IsRacing && DateTime.UtcNow - LastOf(_clearedAt.Value,
		_raceStartedAt) > _clearGrace;

	/// <summary>How long levels have been raced since the watch began. It only ever runs on.</summary>
	private TimeSpan Raced => _banked + (_runningSince == null ? TimeSpan.Zero : DateTime.UtcNow - _runningSince.Value);

	public void Dispose()
	{
		ZeepkistNetwork.LobbyMessageReceived -= OnLobbyMessage;
		_gameState.BecameRacing -= OnBecameRacing;
		_gameState.BecameRacing -= OnRaceStarted;
		_gameState.StoppedRacing -= OnStoppedRacing;
		_gameState.LocationChanged -= Clear;
	}

	/// <summary>The server cleared its message. The host sends the hunt's again, so everyone sees it at once.</summary>
	public event Action Cleared;

	/// <summary>The hunt's clock holds while the team has the level: the snipe window runs, the clock does not.</summary>
	private static bool IsHeld(CommunityMessage message)
	{
		return message != null && !message.IsOver && message.LevelMedalists.Count > 0;
	}

	/// <summary>
	///     What a reading the moment it changed stands for. The message shows whole seconds rounded down, so a clock
	///     counting down has just left the second above.
	/// </summary>
	private static TimeSpan Exact(CommunityMessage read)
	{
		return read.CountsUp ? read.Clock : read.Clock + _second;
	}

	private static DateTime LastOf(DateTime first, DateTime second)
	{
		return first > second ? first : second;
	}

	private void OnLobbyMessage(byte type, Color colour, string text)
	{
		if (type == _voteSkip)
		{
			return;
		}

		if (type == _cleared)
		{
			MarkCleared();
			return;
		}

		CommunityMessage read = CommunityMessage.Read(text);

		if (read == null)
		{
			Clear();
			return;
		}

		Take(read);
	}

	private void MarkCleared()
	{
		if (_message == null || _clearedAt != null)
		{
			return;
		}

		_clearedAt = DateTime.UtcNow;
		Logger.LogInfo($"CommunityWatch: The server cleared its message, the hunt holds for {_clearGrace.TotalSeconds} s.");
		Cleared?.Invoke();
	}

	/// <summary>
	///     A countdown only shows whole seconds, and a message is sent the moment one changes - so a changed value is
	///     the exact time left. An unchanged one is still counting, and the watch keeps counting it. A new target time
	///     is a new level, whose countdown starts over even if it reads the same.
	/// </summary>
	private void Take(CommunityMessage read)
	{
		CommunityMessage last = Message;
		TimeSpan now = Raced;
		bool newLevel = last == null || last.TargetTime != read.TargetTime;

		FollowClock(last, read, now);

		if (last == null || last.Snipe != read.Snipe)
		{
			_snipeReadAt = now;
		}

		if (newLevel || last.NextLevel != read.NextLevel)
		{
			_nextReadAt = now;
		}

		_message = read;
		_clearedAt = null;
		Hold(read.Paused);
	}

	/// <summary>
	///     Once the team has the level the clock stands where it was; on the next level it runs on from there. In
	///     between, a changed reading is the exact time.
	/// </summary>
	private void FollowClock(CommunityMessage last, CommunityMessage read, TimeSpan now)
	{
		if (IsHeld(read))
		{
			HoldClock(last, read);
			return;
		}

		if (IsHeld(last))
		{
			_clockReadAt = now;
		}

		if (last != null && last.Clock == read.Clock && last.CountsUp == read.CountsUp)
		{
			return;
		}

		_clockBase = Exact(read);
		_clockReadAt = now;
	}

	private void HoldClock(CommunityMessage last, CommunityMessage read)
	{
		if (IsHeld(last))
		{
			return;
		}

		_clockBase = last == null ? Exact(read) : Clock;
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
		_message = null;
		_clearedAt = null;
	}

	private void OnBecameRacing()
	{
		if (_runningSince != null || (_message != null && _message.Paused))
		{
			return;
		}

		_runningSince = DateTime.UtcNow;
	}

	private void OnRaceStarted()
	{
		_raceStartedAt = DateTime.UtcNow;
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
