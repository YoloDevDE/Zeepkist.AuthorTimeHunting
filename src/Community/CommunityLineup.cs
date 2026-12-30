using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Community;

/// <summary>
///     The level after the one being raced. On a random hunt it is drawn ahead and waits in the lobby's playlist, so
///     the game's own skip lands on it too, and so is one behind the host's playlist if its end asks for more. On the
///     playlist it is the entry that end leads to.
/// </summary>
public class CommunityLineup
{
	/// <summary>How often a random level is drawn before a repeat is taken anyway.</summary>
	private const int _draws = 5;

	private readonly CommunityController _community;

	/// <summary>The draw running now, so two callers wait for the same level.</summary>
	private Task _buffering;

	/// <summary>The level the host picked in the game's playlist menu, which the lobby goes to instead of the next one.</summary>
	private OnlineZeeplevel _picked;

	public CommunityLineup(CommunityController community)
	{
		_community = community;
	}

	/// <summary>The level after the one being raced, or null when the hunt's playlist has none.</summary>
	public OnlineZeeplevel NextLevel { get; private set; }

	/// <summary>Where <see cref="NextLevel" /> sits in the lobby's playlist.</summary>
	public int NextIndex { get; private set; } = -1;

	private CommunityCtx Ctx => _community.Ctx;

	/// <summary>The next level for the lobby to see, or null while it is still being drawn.</summary>
	public NextLevelView Upcoming()
	{
		if (_picked != null)
		{
			return NextLevelView.Of(_picked, _community.RandomLevels.Drawn(_picked.UID), Ctx.Settings);
		}

		if (NextLevel == null || (Ctx.DrawsNext && !IsWaiting()))
		{
			return null;
		}

		return NextLevelView.Of(NextLevel, _community.RandomLevels.Drawn(NextLevel.UID), Ctx.Settings);
	}

	/// <summary>Whether <paramref name="loaded" /> is the level waiting after the one being raced.</summary>
	public bool IsNext(LevelScriptableObject loaded)
	{
		return NextLevel != null && CommunityController.IsSame(loaded, NextLevel.UID, NextLevel.Name);
	}

	/// <summary>
	///     The race stopped and ATH did not move the lobby on: takes the level the host picked in the playlist menu as the
	///     next one, if the hunt will count it. Says whether there is one.
	/// </summary>
	public bool TakePick()
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;
		OnlineZeeplevel next = lobby?.Playlist?.ElementAtOrDefault(lobby.NextPlaylistIndex);

		if (next == null || next.UID == NextLevel?.UID || Ctx.WasPlayed(next.UID)
		    || !Plugin.Instance.MyConfig.CountManualLevels.Value)
		{
			return false;
		}

		_picked = next;
		Logger.LogInfo($"CommunityLineup: The host picked '{next.Name}' (UID {next.UID}) at index {lobby.NextPlaylistIndex}.");

		return true;
	}

	/// <summary>A random level. Without repeats, one the hunt already had is drawn again, a few times at most.</summary>
	public async Task<OnlineZeeplevel> Draw()
	{
		OnlineZeeplevel level = await _community.RandomLevels.DrawRandomLevelAsync();

		for (int tries = 1; tries < _draws && IsRepeat(level); tries++)
		{
			level = await _community.RandomLevels.DrawRandomLevelAsync();
		}

		return level;
	}

	/// <summary>Takes <paramref name="level" />, already on the lobby's playlist at <paramref name="index" />, as the next level.</summary>
	public void Hold(OnlineZeeplevel level, int index)
	{
		NextLevel = level;
		NextIndex = index;
	}

	/// <summary>
	///     A new host takes over the level the last one had waiting, and asks GTR for the records only the last host
	///     knew.
	/// </summary>
	public async void CarryOn()
	{
		List<OnlineZeeplevel> lobby = ZeepkistNetwork.CurrentLobby.Playlist;
		int next = Ctx.PlaylistIndex + 1;

		if (Ctx.DrawsNext && next < lobby.Count)
		{
			Hold(lobby[next], next);
		}

		try
		{
			await _community.RandomLevels.Playable(lobby);
		}
		catch (Exception ex)
		{
			Logger.LogError($"CommunityLineup: Could not look up the levels' records: {ex.Message}\n{ex.StackTrace}");
		}
	}

	/// <summary>Makes sure a level waits after the one being raced, so the game's own skip lands on a fresh one.</summary>
	public async void Prepare()
	{
		_picked = null;

		try
		{
			await Buffer();
		}
		catch (Exception ex)
		{
			Logger.LogError($"CommunityLineup: Could not buffer the next level: {ex.Message}\n{ex.StackTrace}");
		}
	}

	/// <summary>Finds the next level: on a random hunt drawn and put on the playlist, unless one already waits there.</summary>
	public Task Buffer()
	{
		if (_buffering == null || _buffering.IsCompleted)
		{
			_buffering = BufferNow();
		}

		return _buffering;
	}

	private async Task BufferNow()
	{
		if (!Ctx.DrawsNext)
		{
			FindOnPlaylist();
			return;
		}

		if (IsWaiting())
		{
			return;
		}

		OnlineZeeplevel level = await Draw();
		Task pushed = _community.Services.Playlist.AddLevelToCurrentPlaylist(level);
		Hold(level, ZeepkistNetwork.CurrentLobby.Playlist.Count - 1);
		Logger.LogDebug($"CommunityLineup: '{level.Name}' (UID {level.UID}) waits at index {NextIndex}.");
		await pushed;
	}

	/// <summary>Whether the level drawn ahead still waits after the one being raced.</summary>
	private bool IsWaiting()
	{
		return NextLevel != null && NextIndex > Ctx.PlaylistIndex;
	}

	private bool IsRepeat(OnlineZeeplevel level)
	{
		return Ctx.Settings.RejectDuplicateLevels && Ctx.WasPlayed(level.UID);
	}

	/// <summary>The playlist's next level. Past its last one the hunt ends, starts over, or plays the missed ones again.</summary>
	private void FindOnPlaylist()
	{
		List<OnlineZeeplevel> levels = Ctx.Settings.Playlist;
		int index = IndexAfter(levels, Ctx.PlaylistIndex + 1);

		Hold(index < 0 ? null : levels[index], index);
	}

	/// <summary>Where the playlist goes on from <paramref name="next" />, or -1 when the hunt is through with it.</summary>
	private int IndexAfter(List<OnlineZeeplevel> levels, int next)
	{
		if (next < levels.Count && !PlaysMissedOnly())
		{
			return next;
		}

		return Ctx.Settings.PlaylistEnd switch
		{
			PlaylistEnd.StartOver => 0,
			PlaylistEnd.Missed => NextMissed(levels, next),
			_ => -1
		};
	}

	private bool PlaysMissedOnly()
	{
		return Ctx.Settings.PlaylistEnd == PlaylistEnd.Missed;
	}

	/// <summary>The first level from <paramref name="next" /> on, wrapping round, the team has not taken yet.</summary>
	private int NextMissed(List<OnlineZeeplevel> levels, int next)
	{
		for (int step = 0; step < levels.Count; step++)
		{
			int index = (next + step) % levels.Count;

			if (!Ctx.IsTaken(levels[index].UID))
			{
				return index;
			}
		}

		return -1;
	}
}
