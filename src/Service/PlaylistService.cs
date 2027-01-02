using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;
using ZeepSDK.Chat;
using ZeepSDK.Multiplayer;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Keeps the playlist ATH wants on the server, pushes it within the server's rate limit, compares it with every
///     playlist the server sends back and holds every skip until the two agree.
/// </summary>
public class PlaylistService
{
	/// <summary>A round a day long: ATH moves the lobby on itself, so the game's round timer never should.</summary>
	public const int DayLongRoundSeconds = 86400;

	private const int _maxPushAttempts = 3;

	private static readonly TimeSpan _minUpdateInterval = TimeSpan.FromSeconds(5);

	/// <summary>The server answers a rejected push in the same second, so a quiet window means it took it.</summary>
	private static readonly TimeSpan _confirmWindow = TimeSpan.FromSeconds(2);

	private static readonly TimeSpan _retryMargin = TimeSpan.FromSeconds(0.5);

	/// <summary>"Tried to change playlist again too fast... Please wait 2.74 seconds", wrapped in rich text.</summary>
	private static readonly Regex _rejection = new(@"too fast.*?wait ([\d.]+) seconds", RegexOptions.IgnoreCase);

	private readonly object _queueLock = new();

	private readonly ServerReplyFilter _serverReplies;

	private readonly Queue<Action> _updateQueue = new();

	private readonly WorkshopDownloadService _workshopDownloads;

	/// <summary>The playlist ATH wants on the server. The lobby's copy can be overwritten by the server at any time.</summary>
	private List<OnlineZeeplevel> _intended;

	private DateTime _lastUpdate = DateTime.MinValue;

	/// <summary>Every level ATH itself put on this playlist, by UID, the replaced ones too: the server may still list them.</summary>
	private HashSet<string> _own = [];

	private Task _processingTask;
	private TimeSpan? _rejectedWait;

	/// <summary>Whether the last playlist the server sent equals <see cref="_intended" />; null while none came yet.</summary>
	private bool? _serverMatches;

	public PlaylistService(WorkshopDownloadService workshopDownloads, ServerReplyFilter serverReplies)
	{
		_workshopDownloads = workshopDownloads;
		_serverReplies = serverReplies;
		ZeepkistNetwork.ChatMessageReceived += OnChatMessage;
		ZeepkistNetwork.LobbyPlaylistChanged += OnLobbyPlaylistChanged;
	}

	/// <summary>The server's playlist has a level on it that ATH never put there.</summary>
	public event Action<OnlineZeeplevel> ForeignLevelFound;

	private static List<OnlineZeeplevel> CurrentLobbyPlaylist => ZeepkistNetwork.CurrentLobby.Playlist;
	private static int CurrentPlaylistIndex => ZeepkistNetwork.CurrentLobby.CurrentPlaylistIndex;

	/// <summary>The returned task carries the same promise as <see cref="StartPlaylist" />'s.</summary>
	public Task AddLevelToCurrentPlaylist(OnlineZeeplevel level)
	{
		WarnIfUnplayable(level);
		Intent();
		WriteIntendedToLobby();
		PlaylistItem playlistItem = new(level.UID, level.WorkshopID, level.Name, level.Author);
		MultiplayerApi.AddLevelToPlaylist(playlistItem, true);
		_own.Add(level.UID);
		_intended = new List<OnlineZeeplevel>(CurrentLobbyPlaylist);
		Logger.LogDebug(
			$"PlaylistService: Added {Describe(level)} to the playlist. Playlist count is now {CurrentLobbyPlaylist.Count}, current index {CurrentPlaylistIndex}."
		);
		_workshopDownloads.EnsureDownloaded(level);

		return QueueServerPlaylistUpdate();
	}

	/// <summary>The host changed the lobby's playlist by hand: it is the one ATH works on from now on.</summary>
	public void AdoptLobbyPlaylist()
	{
		_intended = new List<OnlineZeeplevel>(CurrentLobbyPlaylist);
		_serverMatches = true;
		Logger.LogDebug($"PlaylistService: Took over the lobby's playlist of {_intended.Count} entries.");
	}

	/// <summary>Where the level sits in the lobby's playlist, or -1 when it is not in it or there is no lobby.</summary>
	public int IndexOf(string levelUid)
	{
		if (!GameStateObserver.IsInOnlineLobby)
		{
			return -1;
		}

		return CurrentLobbyPlaylist.FindIndex(level => level.UID == levelUid);
	}

	/// <summary>The returned task carries the same promise as <see cref="StartPlaylist" />'s.</summary>
	public Task ReplaceLevelInCurrentPlaylist(OnlineZeeplevel oldLevel, OnlineZeeplevel newLevel)
	{
		int index = Intent().FindLastIndex(old => old.UID == oldLevel.UID);

		if (index == -1)
		{
			Logger.LogWarning($"PlaylistService: Could not find level with UID {oldLevel.UID} in playlist");

			return Task.CompletedTask;
		}

		WarnIfUnplayable(newLevel);
		_intended[index] = newLevel;
		_own.Add(newLevel.UID);
		WriteIntendedToLobby();
		Logger.LogInfo(
			$"PlaylistService: Replaced '{oldLevel.Name}' with {Describe(newLevel)} at index {index}, current index {CurrentPlaylistIndex}."
		);
		_workshopDownloads.EnsureDownloaded(newLevel);

		return QueueServerPlaylistUpdate();
	}

	public Task RestartCurrentLevel()
	{
		_serverReplies.Expect(ServerReplyFilter.RestartReply);

		return SkipCommand("restart");
	}

	public Task SkipLevel()
	{
		return SkipCommand();
	}

	public Task SkipToFirstLevel()
	{
		return SkipToLevel(0);
	}

	public Task SkipToLastLevel()
	{
		return SkipToLevel(CurrentLobbyPlaylist.Count - 1);
	}

	/// <summary>
	///     Skips the way the game's own playlist menu does, by packet, so the server says nothing in the chat. The packet
	///     names the level, so a repeat that is up next is reached with the chat's skip instead.
	/// </summary>
	public async Task SkipToLevel(int index)
	{
		await PendingPush();
		await PushAgainIfServerDiffers();

		OnlineZeeplevel level = CurrentLobbyPlaylist[index];

		if (IndexOf(level.UID) != index && index == CurrentPlaylistIndex + 1)
		{
			await SkipToNextLevel();
			return;
		}

		if (IndexOf(level.UID) != index)
		{
			Logger.LogWarning($"PlaylistService: {Describe(level)} is in the playlist twice, the skip lands on its first entry.");
		}

		Logger.LogInfo(
			$"PlaylistService: Skipping to {Describe(level)} at index {index} of {CurrentLobbyPlaylist.Count} entries."
		);
		ZeepkistNetwork.NetworkClient?.SendPacket(new SkipToLevelPacket { UID = level.UID, WorkshopID = level.WorkshopID });
	}

	public Task SkipToNextLevel()
	{
		return SkipCommand("next");
	}

	public Task SkipToPrevLevel()
	{
		return SkipCommand("prev");
	}

	/// <summary>
	///     A whole playlist at once, starting from its first level. The returned task completes once the server has
	///     taken the playlist, up to the rate limit later, and fails when the server keeps rejecting it.
	/// </summary>
	public Task StartPlaylist(List<OnlineZeeplevel> levels)
	{
		Logger.LogInfo($"PlaylistService: Starting a playlist of {levels.Count} levels with {Describe(levels[0])}.");
		levels.ForEach(WarnIfUnplayable);

		_intended = new List<OnlineZeeplevel>(levels);
		_own = new HashSet<string>(levels.Select(level => level.UID));
		WriteIntendedToLobby();
		ZeepkistNetwork.CurrentLobby.CurrentPlaylistIndex = 0;

		_workshopDownloads.EnsureDownloaded(levels[0]);

		return QueueServerPlaylistUpdate();
	}

	/// <summary>A fresh lobby sets its own playlist, and the server counts that against the rate limit.</summary>
	public void StartRateLimit()
	{
		_lastUpdate = DateTime.UtcNow;
		Logger.LogDebug("PlaylistService: The lobby just set its playlist, the next push waits out the rate limit.");
	}

	/// <summary>A new host runs the hunt on with the last one's playlist, whose levels count as ATH's own.</summary>
	public void TakeOverLobbyPlaylist()
	{
		ZeepkistNetwork.CurrentLobby.RoundTime = DayLongRoundSeconds;
		_own = new HashSet<string>(CurrentLobbyPlaylist.Select(level => level.UID));
		AdoptLobbyPlaylist();
	}

	/// <summary>
	///     Makes the lobby's rounds a day long. No packet sets the running round's time, so <c>/settime</c> does; the
	///     coming rounds take the time with every playlist push after this.
	/// </summary>
	public void UseDayLongRounds()
	{
		Logger.LogInfo($"PlaylistService: Making the rounds a day long, they were {ZeepkistNetwork.CurrentLobby.RoundTime} s.");
		ZeepkistNetwork.CurrentLobby.RoundTime = DayLongRoundSeconds;
		ZeepkistNetwork.CurrentLobby.PlaylistTime = DayLongRoundSeconds;
		_serverReplies.Expect(ServerReplyFilter.SetTimeReply);
		ChatApi.SendMessage($"/settime {DayLongRoundSeconds}");
	}

	private static string Describe(OnlineZeeplevel level)
	{
		if (level == null)
		{
			return "no level at all";
		}

		return $"'{level.Name}' by {level.Author} (UID {level.UID}, workshop {level.WorkshopID})";
	}

	/// <summary>Compares only the levels and their order - the index moves with every skip.</summary>
	private static int FirstDifference(List<OnlineZeeplevel> server, List<OnlineZeeplevel> intended)
	{
		int shared = Math.Min(server.Count, intended.Count);

		for (int i = 0; i < shared; i++)
		{
			if (server[i].UID != intended[i].UID)
			{
				return i;
			}
		}

		return server.Count == intended.Count ? -1 : shared;
	}

	/// <summary>A level neither on the workshop nor from the adventure cannot be served, and the lobby skips it on the spot.</summary>
	private static void WarnIfUnplayable(OnlineZeeplevel level)
	{
		if (level != null && AdventureLevels.IsPlayable(level.UID, level.WorkshopID))
		{
			return;
		}

		Logger.LogError(
			$"PlaylistService: {Describe(level)} is neither on the workshop nor an adventure level - the server cannot serve it and the lobby will skip it."
		);
	}

	private Action Dequeue()
	{
		lock (_queueLock)
		{
			if (_updateQueue.Count == 0)
			{
				Logger.LogDebug("PlaylistService: Queue empty, stopping processing loop.");
				_processingTask = null;
				return null;
			}

			Action update = _updateQueue.Dequeue();
			Logger.LogDebug($"PlaylistService: Dequeued update. {_updateQueue.Count} update(s) remaining in queue.");

			return update;
		}
	}

	private async Task DrainQueueAsync()
	{
		Action update = Dequeue();

		while (update != null)
		{
			await WaitOutRateLimit();
			await PushUntilTakenAsync(update);
			update = Dequeue();
		}
	}

	private Task Enqueue(Action update)
	{
		lock (_queueLock)
		{
			_updateQueue.Enqueue(update);
			Logger.LogDebug($"PlaylistService: Enqueued server playlist update. Queue length is now {_updateQueue.Count}.");

			if (_processingTask != null && !_processingTask.IsCompleted)
			{
				Logger.LogDebug("PlaylistService: Queue processing task already running, update appended.");

				return _processingTask;
			}

			Logger.LogDebug("PlaylistService: Starting queue processing task.");
			_processingTask = ProcessQueueAsync();

			return _processingTask;
		}
	}

	/// <summary>Before any hunt has set one, the lobby's own playlist is the one ATH wants.</summary>
	private List<OnlineZeeplevel> Intent()
	{
		if (_intended == null)
		{
			_intended = new List<OnlineZeeplevel>(CurrentLobbyPlaylist);
		}

		return _intended;
	}

	/// <summary>
	///     The server's playlist often lags behind ATH's, so a missing level means nothing. Until one of ATH's levels
	///     is on it, it is still the playlist from before the hunt.
	/// </summary>
	private void LookForForeignLevel()
	{
		if (!CurrentLobbyPlaylist.Any(level => _own.Contains(level.UID)))
		{
			return;
		}

		OnlineZeeplevel foreign = CurrentLobbyPlaylist.Find(level => !_own.Contains(level.UID));

		if (foreign == null)
		{
			return;
		}

		ForeignLevelFound?.Invoke(foreign);
	}

	/// <summary>The server only says no in the chat, so the chat is where a rejected push is noticed.</summary>
	private void OnChatMessage(ZeepkistChatMessage message)
	{
		if (message.Player != null || message.Message == null)
		{
			return;
		}

		Match match = _rejection.Match(message.Message);

		if (!match.Success)
		{
			return;
		}

		_rejectedWait = TimeSpan.FromSeconds(double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
	}

	/// <summary>Every playlist the server sends overwrites the lobby's, so this is where the two are compared.</summary>
	private void OnLobbyPlaylistChanged()
	{
		if (_intended == null || ZeepkistNetwork.CurrentLobby == null || CurrentLobbyPlaylist == null)
		{
			return;
		}

		LookForForeignLevel();

		int difference = FirstDifference(CurrentLobbyPlaylist, _intended);
		_serverMatches = difference == -1;

		if (difference == -1)
		{
			Logger.LogDebug($"PlaylistService: The server's playlist matches ATH's ({_intended.Count} entries).");
			return;
		}

		Logger.LogWarning(
			$"PlaylistService: The server's playlist differs from ATH's: {CurrentLobbyPlaylist.Count} vs {_intended.Count} entries, first difference at index {difference}."
		);
	}

	private Task PendingPush()
	{
		lock (_queueLock)
		{
			if (_processingTask == null)
			{
				return Task.CompletedTask;
			}

			Logger.LogDebug("PlaylistService: Holding the skip until the server has taken the playlist.");

			return _processingTask;
		}
	}

	private async Task ProcessQueueAsync()
	{
		await Task.Yield();

		Logger.LogDebug("PlaylistService: Queue processing loop started.");

		try
		{
			await DrainQueueAsync();
		}
		catch (Exception ex)
		{
			Logger.LogError($"PlaylistService: Server playlist update failed: {ex.Message}");
			StopProcessing();
			throw;
		}
	}

	/// <summary>The last playlist the server sent is the only word on what it has, so a skip trusts nothing else.</summary>
	private Task PushAgainIfServerDiffers()
	{
		if (_intended == null || _serverMatches != false)
		{
			return Task.CompletedTask;
		}

		Logger.LogWarning("PlaylistService: The server's last playlist differs from ATH's, pushing again before the skip.");

		return QueueServerPlaylistUpdate();
	}

	/// <summary>
	///     Returns how long to wait before pushing again, or null once the server has the playlist. Whether the
	///     server answers an accepted push at all is not known, so silence counts as taken. A matching playlist wins
	///     over a rejection or an older playlist sent around a level load: the server has what ATH wants.
	/// </summary>
	private async Task<TimeSpan?> PushAsync(Action update)
	{
		_rejectedWait = null;
		_serverMatches = null;
		WriteIntendedToLobby();
		Logger.LogDebug("PlaylistService: Applying server playlist update now.");
		update();
		_lastUpdate = DateTime.UtcNow;

		await Wait.UntilAsync(() => _rejectedWait != null || _serverMatches == true, _confirmWindow, CancellationToken.None);

		if (_serverMatches == true)
		{
			Logger.LogDebug("PlaylistService: The server confirmed the playlist.");
			return null;
		}

		if (_rejectedWait != null)
		{
			Logger.LogWarning("PlaylistService: The server rejected the playlist as too soon.");
			return _rejectedWait;
		}

		if (_serverMatches == false)
		{
			Logger.LogWarning("PlaylistService: The server answered with a different playlist.");
			return _minUpdateInterval;
		}

		Logger.LogDebug("PlaylistService: No answer from the server, taking the playlist as accepted.");
		_serverMatches = true;
		return null;
	}

	private async Task PushUntilTakenAsync(Action update)
	{
		for (int attempt = 1; attempt <= _maxPushAttempts; attempt++)
		{
			TimeSpan? retryWait = await PushAsync(update);

			if (retryWait == null)
			{
				Logger.LogDebug($"PlaylistService: The server took the playlist on attempt {attempt}.");
				return;
			}

			Logger.LogWarning(
				$"PlaylistService: Attempt {attempt} of {_maxPushAttempts} did not land, pushing again in {retryWait.Value.TotalSeconds:F1}s."
			);
			await Task.Delay(retryWait.Value + _retryMargin);

			if (_serverMatches != true)
			{
				continue;
			}

			Logger.LogDebug($"PlaylistService: Attempt {attempt} landed late, the server has the playlist.");
			return;
		}

		throw new InvalidOperationException($"The server did not take the playlist in {_maxPushAttempts} attempts.");
	}

	private Task QueueServerPlaylistUpdate()
	{
		return Enqueue(MultiplayerApi.UpdateServerPlaylist);
	}

	/// <summary>A skip sent before the push is taken lands on the old playlist, so it waits for the push.</summary>
	private async Task Send(string command)
	{
		await PendingPush();
		await PushAgainIfServerDiffers();
		Logger.LogDebug(
			$"PlaylistService: Sending '{command}' at index {CurrentPlaylistIndex} of {CurrentLobbyPlaylist.Count} entries."
		);
		ChatApi.SendMessage(command);
	}

	private Task SkipCommand(string command = null)
	{
		if (command == null)
		{
			return Send("/fs");
		}

		return Send($"/fs {command}");
	}

	private void StopProcessing()
	{
		lock (_queueLock)
		{
			_updateQueue.Clear();
			_processingTask = null;
		}
	}

	private async Task WaitOutRateLimit()
	{
		TimeSpan sinceLastUpdate = DateTime.UtcNow - _lastUpdate;

		if (sinceLastUpdate >= _minUpdateInterval)
		{
			return;
		}

		TimeSpan waitTime = _minUpdateInterval - sinceLastUpdate;
		Logger.LogDebug($"PlaylistService: Rate limit active, waiting {waitTime.TotalSeconds:F1}s before applying update.");
		await Task.Delay(waitTime);
	}

	private void WriteIntendedToLobby()
	{
		ZeepkistNetwork.CurrentLobby.Playlist = new List<OnlineZeeplevel>(_intended);
	}
}
