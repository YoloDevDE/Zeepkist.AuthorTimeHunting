using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Community.States;

/// <summary>
///     Picks the level after the current one: the next entry of the host's playlist, or a new random level put at
///     the end. A playlist with nothing left ends the hunt.
/// </summary>
public class StateCommunityNextLevel(CommunityController controller) : CommunityState(controller)
{
	private CancellationTokenSource _cts;

	public override async void Enter()
	{
		_cts = new CancellationTokenSource();
		Community.Broadcast.NextLevel();

		try
		{
			await PickNext(_cts.Token);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Logger.LogError($"StateCommunityNextLevel: {ex.Message}\n{ex.StackTrace}");
			FrogNotification.Error("The Community Hunt could not find another level");
			Community.InvokeFinish();
		}
	}

	public override void Exit()
	{
		_cts?.Cancel();
		_cts?.Dispose();
		_cts = null;
	}

	private async Task PickNext(CancellationToken stopped)
	{
		int next = Community.Ctx.PlaylistIndex + 1;

		if (!Community.Ctx.Settings.RandomPlaylist)
		{
			NextOnPlaylist(next);
			return;
		}

		OnlineZeeplevel level = await Community.RandomLevels.DrawRandomLevelAsync();
		await Community.Services.Playlist.AddLevelToCurrentPlaylist(level);
		stopped.ThrowIfCancellationRequested();

		int index = Community.Services.Playlist.IndexOf(level.UID);
		Controller.TransitionTo(new StateCommunityLoading(Community, level, index == -1 ? next : index));
	}

	private void NextOnPlaylist(int next)
	{
		List<OnlineZeeplevel> levels = Community.Ctx.Settings.Levels();

		if (next >= levels.Count)
		{
			Controller.TransitionTo(new StateCommunityOver(Community));
			return;
		}

		Controller.TransitionTo(new StateCommunityLoading(Community, levels[next], next));
	}
}
