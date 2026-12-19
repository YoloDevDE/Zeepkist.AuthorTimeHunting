using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Community.States;

/// <summary>
///     The hunt's first state: turns the lobby's round timer off, opens the leaderboard for medals and puts the
///     first level on the playlist - the host's playlist, or a random workshop level.
/// </summary>
public class StateCommunityStarting(CommunityController controller) : CommunityState(controller)
{
	private const int _roundTimeSeconds = 86400;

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
			Logger.LogError($"StateCommunityStarting: {ex.Message}\n{ex.StackTrace}");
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

	private async Task Start(CancellationToken stopped)
	{
		ZeepkistNetwork.CurrentLobby.RoundTime = _roundTimeSeconds;
		Community.Broadcast.Open();

		OnlineZeeplevel first = await PushFirstLevel();
		stopped.ThrowIfCancellationRequested();

		Controller.TransitionTo(new StateCommunityLoading(Community, first, 0));
	}

	private async Task<OnlineZeeplevel> PushFirstLevel()
	{
		if (!Community.Ctx.Settings.RandomPlaylist)
		{
			return await PushPlaylist();
		}

		OnlineZeeplevel level = await Community.RandomLevels.DrawRandomLevelAsync();
		await Community.Services.Playlist.StartPlaylist([level]);

		return level;
	}

	private async Task<OnlineZeeplevel> PushPlaylist()
	{
		List<OnlineZeeplevel> levels = Community.Ctx.Settings.Levels();

		if (levels.Count == 0)
		{
			throw new InvalidOperationException("The playlist has no levels.");
		}

		await Community.Services.Playlist.StartPlaylist(levels);

		return levels[0];
	}
}
