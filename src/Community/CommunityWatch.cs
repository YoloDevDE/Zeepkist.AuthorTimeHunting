using System;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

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

	/// <summary>
	///     The last message or private welcome with the hunt's details, and the lobby it was for. It outlives a change
	///     of scene: a welcome can come before the level has loaded.
	/// </summary>
	private CommunityMessage _details;

	private string _detailsLobbyId;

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

	/// <summary>The snipe window's time left, or null while none is open. A cleared message is the level's end, and the window's.</summary>
	public TimeSpan? Snipe =>
		_message.Snipe == null || _clearedAt != null ? null : Left(_message.Snipe.Value + _second, _snipeReadAt);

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

	/// <summary>The host named the level up next in the chat, between two levels.</summary>
	public event Action NextAnnounced;

	/// <summary>
	///     Reads a chat line the server sent, which the host's are, for the level up next or a welcome's details. A
	///     player's own line never comes here: it could claim any level.
	/// </summary>
	public void ReadServerChat(string text)
	{
		TakeWelcome(CommunityMessage.ReadWelcome(text));

		if (_message == null)
		{
			return;
		}

		NextLevelView next = CommunityMessage.ReadPreparingNext(text);

		if (next == null)
		{
			return;
		}

		Logger.LogInfo($"CommunityWatch: The host prepares '{next.Name}' (UID {next.LevelUid}).");
		_message.Next = next;
		NextAnnounced?.Invoke();
	}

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
		Logger.LogDebug($"CommunityWatch: Server message, type {type}: {text}");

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
			LogForeign(text);
			MarkCleared();
			return;
		}

		Complete(read);
		LogNews(Message, read);
		Take(read);
	}

	/// <summary>The host's private welcome to a player who just joined holds the details the running messages leave out.</summary>
	private void TakeWelcome(CommunityMessage welcome)
	{
		if (welcome == null)
		{
			return;
		}

		Logger.LogInfo($"CommunityWatch: The host's welcome has the hunt's details: rules {welcome.RuleCode}, "
		               + $"{welcome.Medals.Count} players with medals.");
		KeepDetails(welcome);
		_message?.TakeDetails(welcome);
	}

	/// <summary>
	///     Fills in the details a brief message leaves out, from the last one of this lobby that had them. The hunt's
	///     last message does not say its goal, so it keeps the one before.
	/// </summary>
	private void Complete(CommunityMessage read)
	{
		if (read.Brief && _details != null && _detailsLobbyId == GameStateObserver.LobbyId)
		{
			read.TakeDetails(_details);
		}

		if (read.IsOver && _message != null)
		{
			read.Goal = _message.Goal;
		}

		KeepDetails(read);
	}

	private void KeepDetails(CommunityMessage message)
	{
		_details = message;
		_detailsLobbyId = GameStateObserver.LobbyId;
	}

	/// <summary>Another server message took the hunt's place. It holds like a cleared one until the host's next.</summary>
	private void LogForeign(string text)
	{
		if (_message == null)
		{
			return;
		}

		Logger.LogInfo($"CommunityWatch: Another server message took the hunt's place: {RichText.Plain(text)}");
	}

	/// <summary>What changed since the last message, the clock and the countdowns aside.</summary>
	private static void LogNews(CommunityMessage last, CommunityMessage read)
	{
		if (last == null || read.IsOver)
		{
			return;
		}

		if (last.TargetTime != read.TargetTime)
		{
			Logger.LogInfo(
				$"CommunityWatch: The hunt is on a level with {read.Goal} {TimeFormatter.FormatTime(read.TargetTime)}, "
				+ $"the lobby has {read.TeamScore}, the clock shows {CommunityMessage.Short(read.Clock)}.");
		}

		if (last.LevelMedalists.Count < read.LevelMedalists.Count)
		{
			Logger.LogInfo($"CommunityWatch: {read.LevelMedalists.Count} players have the level's medal, "
			               + $"{(read.Snipe == null ? "no snipe window" : $"{CommunityMessage.Short(read.Snipe.Value)} to snipe")}.");
		}

		if (read.Next != null && last.Next?.LevelUid != read.Next.LevelUid)
		{
			Logger.LogInfo($"CommunityWatch: Up next is '{read.Next.Name}' (UID {read.Next.LevelUid}).");
		}

		if (last.Paused != read.Paused)
		{
			Logger.LogInfo($"CommunityWatch: The host {(read.Paused ? "paused the clock" : "let the clock run again")}.");
		}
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
