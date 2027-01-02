using System;
using AuthorTimeHunting.Link;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     Reads the hunt of the lobby the player is in: straight from its host while <see cref="Link.HuntLink" /> has a
///     connection, else from the server message. It counts the countdowns down between two messages, while a level is
///     raced, like the host's clock.
/// </summary>
public class CommunityWatch : IDisposable
{
	/// <summary>The server message. Its other types are the vote skip's and the lobby clearing both.</summary>
	private const byte _voteSkip = 1;

	private const byte _cleared = 3;

	/// <summary>How long the note about another ATH version stays, in seconds.</summary>
	private const float _versionNoteSeconds = 8f;

	/// <summary>
	///     How long the hunt outlives a cleared server message once a level is raced. The server clears it, vote skip
	///     and all, when a level changes, and the host's next message follows within a second of the next level.
	/// </summary>
	private static readonly TimeSpan _clearGrace = TimeSpan.FromSeconds(3);

	private readonly GameStateObserver _gameState;

	/// <summary>The direct connection's message about a level this player is still loading, or null.</summary>
	private CommunityMessage _ahead;

	private TimeSpan _banked;

	/// <summary>When the server last cleared its message, or null while the hunt's message stands.</summary>
	private DateTime? _clearedAt;

	/// <summary>The hunt comes straight from the host. The server message and the chat are only for the others then.</summary>
	private bool _linked;

	private CommunityMessage _message;

	/// <summary>The last lobby whose host has another ATH version, so the player is told once.</summary>
	private string _otherVersionLobbyId;

	/// <summary>When the local player's last race began, so a level change counts against the grace only once raced.</summary>
	private DateTime _raceStartedAt;

	/// <summary>When the message's times were read, on <see cref="Raced" />.</summary>
	private TimeSpan _readAt;

	/// <summary>When the hunt this player hosted was stopped. Its messages still on the way are old news then.</summary>
	private DateTime _releasedAt;

	private DateTime? _runningSince;

	/// <summary>Whether the server message up now is a hunt's, for when the direct connection is lost.</summary>
	private bool _serverHasHunt;

	public CommunityWatch(GameStateObserver gameState)
	{
		_gameState = gameState;
		ZeepkistNetwork.LobbyMessageReceived += OnLobbyMessage;
		gameState.BecameRacing += OnBecameRacing;
		gameState.BecameRacing += OnRaceStarted;
		gameState.StoppedRacing += OnStoppedRacing;
		gameState.StoppedRacing += CloseSnipe;
		gameState.LocationChanged += Clear;

		if (GameStateObserver.IsRacing)
		{
			OnBecameRacing();
		}
	}

	/// <summary>The hunt's message came from the server, with its text. Everyone in the lobby has it now.</summary>
	public event Action<string> Arrived;

	/// <summary>The server cleared its message. The host sends the hunt's again, so everyone sees it at once.</summary>
	public event Action Cleared;

	/// <summary>The host named the level up next in the chat, between two levels.</summary>
	public event Action NextAnnounced;

	/// <summary>
	///     The hunt this player hosts, or null. Its host reads the hunt itself and never waits for the message the
	///     server sends back.
	/// </summary>
	public CommunityController Hosted { get; set; }

	/// <summary>The hunt as it stands, or null when the lobby runs no Community Medal Hunt.</summary>
	public CommunityMessage Message => Hosted == null ? Received : Hosted.Broadcast.Message;

	/// <summary>The rule code of the hunt the lobby's host is setting up, or null while none is.</summary>
	public string WaitingCode { get; private set; }

	/// <summary>Whether the lobby has a hunt or one being set up, even if this player's ATH has not read it yet.</summary>
	public bool SeesHunt => Hosted != null || WaitingCode != null || Message != null || _serverHasHunt;

	/// <summary>
	///     The hunt's clock: counting down, or up on a hunt without one. In overtime it counts that down, and while the
	///     team has the level it stands still.
	/// </summary>
	public TimeSpan Clock
	{
		get
		{
			if (Hosted != null)
			{
				return Hosted.Ctx.Clock < TimeSpan.Zero ? TimeSpan.Zero : Hosted.Ctx.Clock;
			}

			if (IsHeld(_message))
			{
				return _message.Clock;
			}

			return _message.CountsUp ? _message.Clock + (Raced - _readAt) : Left(_message.Clock);
		}
	}

	/// <summary>The snipe window's time left, or null while none is open. A cleared message is the level's end, and the window's.</summary>
	public TimeSpan? Snipe
	{
		get
		{
			if (Hosted != null)
			{
				return Hosted.Racing ? Hosted.Ctx.SnipeRemaining : null;
			}

			return _message.Snipe == null || _clearedAt != null ? null : Left(_message.Snipe.Value);
		}
	}

	public TimeSpan? NextLevel
	{
		get
		{
			if (Hosted != null)
			{
				return Hosted.Broadcast.Message?.NextLevel;
			}

			return _message.NextLevel == null ? null : Left(_message.NextLevel.Value);
		}
	}

	/// <summary>The hunt's last message from its host, or null.</summary>
	private CommunityMessage Received => IsGone ? null : _message;

	/// <summary>A cleared message is gone once a level has been raced past the grace: the podium and loading do not count.</summary>
	private bool IsGone =>
		_clearedAt != null && GameStateObserver.IsRacing &&
		DateTime.UtcNow - LastOf(_clearedAt.Value, _raceStartedAt) > _clearGrace;

	/// <summary>How long levels have been raced since the watch began. It only ever runs on.</summary>
	private TimeSpan Raced => _banked + (_runningSince == null ? TimeSpan.Zero : DateTime.UtcNow - _runningSince.Value);

	public void Dispose()
	{
		ZeepkistNetwork.LobbyMessageReceived -= OnLobbyMessage;
		_gameState.BecameRacing -= OnBecameRacing;
		_gameState.BecameRacing -= OnRaceStarted;
		_gameState.StoppedRacing -= OnStoppedRacing;
		_gameState.StoppedRacing -= CloseSnipe;
		_gameState.LocationChanged -= Clear;
	}

	/// <summary>The direct connection is gone: the hunt stands as long as the server message is one's.</summary>
	public void LoseLink()
	{
		if (!_linked)
		{
			return;
		}

		_linked = false;
		Logger.LogInfo("CommunityWatch: The hunt comes from the server message again.");

		if (_serverHasHunt)
		{
			return;
		}

		MarkCleared();
	}

	/// <summary>What the host sent over the direct connection: the hunt, the one being set up, or that there is none.</summary>
	public void ReadLink(string text)
	{
		CommunityMessage read = CommunityMessage.Read(text);
		string code = CommunityMessage.ReadWaiting(text);

		if (read == null && code == null && text != CommunityMessage.NoHunt)
		{
			Logger.LogDebug($"CommunityWatch: The host's direct message is none of this version: {text}");
			return;
		}

		if (!_linked)
		{
			Logger.LogInfo("CommunityWatch: The hunt comes straight from the host now.");
		}

		_linked = true;
		FollowWaiting(text);

		if (read == null)
		{
			DropHunt();
			return;
		}

		if (IsAhead(read))
		{
			_ahead = read;
			return;
		}

		TakeLinked(read);
	}

	/// <summary>
	///     Reads a chat line the server sent, which the host's are, for the hunt as it stands and the level up next. A
	///     player's own line never comes here: it could claim any level. Also with a direct connection, as only the chat is
	///     sure to be here before the round ends.
	/// </summary>
	public void ReadServerChat(string text)
	{
		TakeChat(CommunityMessage.ReadChat(text));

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

	/// <summary>
	///     The player no longer runs the hunt. One that is over leaves its result until the server's message is gone;
	///     one another host runs on goes on with that host's messages.
	/// </summary>
	public void Release()
	{
		CommunityMessage last = Hosted?.Broadcast.Message;

		Hosted = null;

		if (last == null || !last.IsOver)
		{
			return;
		}

		_message = last;
		_releasedAt = DateTime.UtcNow;
		_clearedAt = _releasedAt;
	}

	/// <summary>The hunt's clock holds while the team has the level: the snipe window runs, the clock does not.</summary>
	private static bool IsHeld(CommunityMessage message)
	{
		return message != null && !message.IsOver && message.LevelMedalists.Count > 0;
	}

	private static DateTime LastOf(DateTime first, DateTime second)
	{
		return first > second ? first : second;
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
				$"CommunityWatch: The hunt is on a level with {read.Goal} {TimeFormatter.FormatTime(read.TargetTime)}, " +
				$"the lobby has {read.TeamScore}, the clock shows {CommunityMessage.Short(read.Clock)}."
			);
		}

		if (last.LevelMedalists.Count < read.LevelMedalists.Count)
		{
			Logger.LogInfo(
				$"CommunityWatch: {read.LevelMedalists.Count} players have the level's medal, " +
				$"{(read.Snipe == null ? "no snipe window" : $"{CommunityMessage.Short(read.Snipe.Value)} to snipe")}."
			);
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

	private void Clear()
	{
		DropHunt();
		_linked = false;

		// The message of a lobby being set up comes with the join, before the location is the lobby.
		if (GameStateObserver.IsInOnlineLobby)
		{
			return;
		}

		WaitingCode = null;
		_serverHasHunt = false;
	}

	/// <summary>A snipe window ends with its level, whatever the last message said.</summary>
	private void CloseSnipe()
	{
		if (_message == null)
		{
			return;
		}

		_message.Snipe = null;
	}

	private void DropHunt()
	{
		_message = null;
		_ahead = null;
		_clearedAt = null;
	}

	/// <summary>Any message but the one of a lobby being set up means the host is no longer at it.</summary>
	private void FollowWaiting(string text)
	{
		string code = CommunityMessage.ReadWaiting(text);

		if (code != null && code != WaitingCode)
		{
			Logger.LogInfo($"CommunityWatch: The host is setting up a hunt with the rules {code}.");
		}

		WaitingCode = code;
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

	/// <summary>
	///     The host may be on the next level while this player still loads it. Until they race it, its target and medals
	///     would land on the level before.
	/// </summary>
	private bool IsAhead(CommunityMessage read)
	{
		return !GameStateObserver.IsRacing && !read.IsOver && _message != null && !_message.IsOver &&
		       read.LevelNumber > _message.LevelNumber;
	}

	/// <summary>A message still on its way when the player stopped the hunt they hosted.</summary>
	private bool IsOldNews(CommunityMessage read)
	{
		return !read.IsOver && DateTime.UtcNow - _releasedAt < _clearGrace;
	}

	/// <summary>The hunt's last message does not say its goal, so it keeps the one before.</summary>
	private void KeepGoal(CommunityMessage read)
	{
		if (!read.IsOver || _message == null)
		{
			return;
		}

		read.Goal = _message.Goal;
	}

	/// <summary>A message without news still says that the hunt goes on, so one held after a clear is no longer in doubt.</summary>
	private void KeepHunt()
	{
		if (_clearedAt == null || !GameStateObserver.IsRacing || Received == null || Received.IsOver)
		{
			return;
		}

		Logger.LogDebug("CommunityWatch: The hunt goes on, its message is up again.");
		_clearedAt = null;
	}

	/// <summary>What is left of a time the message had, counted down since it was read.</summary>
	private TimeSpan Left(TimeSpan read)
	{
		TimeSpan left = read - (Raced - _readAt);

		return left < TimeSpan.Zero ? TimeSpan.Zero : left;
	}

	/// <summary>Another server message took the hunt's place. It holds like a cleared one until the host's next.</summary>
	private void LogForeign(string text)
	{
		if (_message == null || string.IsNullOrWhiteSpace(text))
		{
			return;
		}

		Logger.LogInfo($"CommunityWatch: Another server message took the hunt's place: {RichText.Plain(text)}");
	}

	private void MarkCleared()
	{
		if (_message == null || _clearedAt != null)
		{
			return;
		}

		_clearedAt = DateTime.UtcNow;
		Logger.LogDebug($"CommunityWatch: The server cleared its message, the hunt holds for {_clearGrace.TotalSeconds} s.");
		Cleared?.Invoke();
	}

	/// <summary>The host's ATH writes messages this one cannot read, so the player only sees the server message, like without the mod.</summary>
	private void NoteOtherVersion(string text)
	{
		Version needed = CommunityMessage.VersionOf(text);

		if (needed == null || needed == CommunityMessage.FormatVersion || !GameStateObserver.IsRacing ||
		    _otherVersionLobbyId == GameStateObserver.LobbyId)
		{
			return;
		}

		_otherVersionLobbyId = GameStateObserver.LobbyId;

		if (needed > CommunityMessage.FormatVersion)
		{
			FrogNotification.Warn($"Update ATH to {needed} or newer to see this hunt's HUD", _versionNoteSeconds);
			return;
		}

		FrogNotification.Warn(
			$"No HUD in this hunt: the host needs ATH {CommunityMessage.FormatVersion} or newer",
			_versionNoteSeconds
		);
	}

	private void OnBecameRacing()
	{
		if (_runningSince != null || (_message != null && _message.Paused))
		{
			return;
		}

		_runningSince = DateTime.UtcNow;
	}

	private void OnLobbyMessage(byte type, Color colour, string text)
	{
		Logger.LogDebug($"CommunityWatch: Server message, type {type}: {text}");
		LinkTraffic.ThroughServer(false, text ?? "");

		if (type == _voteSkip)
		{
			return;
		}

		_serverHasHunt = type != _cleared && CommunityMessage.IsHunt(text) && CommunityMessage.ReadWaiting(text) == null;

		if (_linked)
		{
			return;
		}

		FollowWaiting(text);

		if (type == _cleared)
		{
			MarkCleared();
			return;
		}

		if (CommunityMessage.IsBrief(text))
		{
			KeepHunt();
			return;
		}

		CommunityMessage read = CommunityMessage.Read(text);

		if (read == null)
		{
			LogForeign(text);
			NoteOtherVersion(text);
			MarkCleared();
			return;
		}

		Arrived?.Invoke(text);

		if (IsOldNews(read))
		{
			return;
		}

		KeepGoal(read);
		LogNews(Received, read);
		Take(read);
	}

	private void OnRaceStarted()
	{
		_raceStartedAt = DateTime.UtcNow;

		if (_ahead == null)
		{
			return;
		}

		TakeLinked(_ahead);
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

	/// <summary>The message has the exact times, which count on from now.</summary>
	private void Take(CommunityMessage read)
	{
		_message = read;
		_ahead = null;
		_readAt = Raced;
		_clearedAt = null;
		Hold(read.Paused);
	}

	/// <summary>
	///     The server only has a message while a level is raced, so between two levels the host's chat carries the hunt. A
	///     message cleared until the next level stays so. Who just joined waits for their first server message.
	/// </summary>
	private void TakeChat(CommunityMessage read)
	{
		if (read == null || _message == null || IsOldNews(read) || read.LevelNumber < _message.LevelNumber)
		{
			return;
		}

		Logger.LogInfo(
			$"CommunityWatch: The host's chat has the hunt: rules {read.RuleCode}, level {read.LevelNumber}, " +
			$"{read.Penalties} penalties, {read.FreeSkips} free skips, {read.Medals.Count} players with medals."
		);

		DateTime? cleared = _clearedAt;

		KeepGoal(read);
		Take(read);
		_clearedAt = cleared;
	}

	private void TakeLinked(CommunityMessage read)
	{
		bool isNewNext = read.Next != null && read.Next.LevelUid != _message?.Next?.LevelUid;

		KeepGoal(read);
		LogNews(Received, read);
		Take(read);

		if (!GameStateObserver.IsRacing)
		{
			CloseSnipe();
		}

		if (!isNewNext)
		{
			return;
		}

		NextAnnounced?.Invoke();
	}
}
