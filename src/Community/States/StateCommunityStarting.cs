using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Community.States;

/// <summary>
///     The hunt's first state: turns the lobby's round timer off, opens the leaderboard for medals and puts the
///     first level on the playlist - the host's playlist, or a random workshop level with the next one behind it.
/// </summary>
public class StateCommunityStarting(CommunityController controller) : CommunityState(controller)
{
	private CancellationTokenSource _cts;

	public override async void Enter()
	{
		_cts = new CancellationTokenSource();

		try
		{
			await Start(_cts.Token);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Logger.LogFatal($"StateCommunityStarting: {ex.Message}\n{ex.StackTrace}");
			FrogNotification.Error("The Community Hunt could not start");
			Community.InvokeFinish();
		}
	}

	public override void Exit()
	{
		_cts?.Cancel();
		_cts?.Dispose();
		_cts = null;
	}

	private async Task<OnlineZeeplevel> PushFirstLevel()
	{
		if (!Community.Ctx.Settings.RandomPlaylist)
		{
			return await PushPlaylist();
		}

		OnlineZeeplevel first = await Community.Lineup.Draw();
		OnlineZeeplevel next = await Community.Lineup.Draw();
		await Community.Services.Playlist.StartPlaylist([first, next]);
		Community.Lineup.Hold(next, 1);

		return first;
	}

	private async Task<OnlineZeeplevel> PushPlaylist()
	{
		List<OnlineZeeplevel> levels = await Community.RandomLevels.Playable(Community.Ctx.Settings.Playlist);
		Community.Ctx.Settings.Playlist = levels;

		if (levels.Count == 0)
		{
			throw new InvalidOperationException("The playlist has no levels.");
		}

		await Community.Services.Playlist.StartPlaylist(levels);

		return levels[0];
	}

	private async Task Start(CancellationToken stopped)
	{
		ZeepkistNetwork.CurrentLobby.RoundTime = PlaylistService.DayLongRoundSeconds;
		Community.Broadcast.Open();

		OnlineZeeplevel first = await PushFirstLevel();
		stopped.ThrowIfCancellationRequested();

		Controller.TransitionTo(new StateCommunityLoading(Community, first, 0));
	}
}
