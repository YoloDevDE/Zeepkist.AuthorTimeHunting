using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     Waits until the server has the playlist the run is supposed to play. A fixed playlist
///     only has to be pushed; a random one has to be drawn first and is retried a few times
///     before the phase gives up. A resumed run starts on the level it was left on, after the levels it is done
///     with, so the lobby's playlist reads as the whole run. Either way the first level comes next.
/// </summary>
public class StateAthWaitingForPlaylist(AthStartingController phase) : AthState(phase, phase.Ath)
{
	private const int _retryDelay = 500;
	private const int _playlistAttempts = 3;

	private CancellationTokenSource _cts;

	public override async void Enter()
	{
		_cts = new CancellationTokenSource();

		try
		{
			await PushPlaylist(_cts.Token);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Logger.LogFatal($"Enter failed: {ex.Message}\nStack trace: {ex.StackTrace}");
			FrogNotification.Error("Something went wrong while starting the hunt");
			phase.Fail();
		}
	}

	public override void Exit()
	{
		_cts?.Cancel();
		_cts?.Dispose();
		_cts = null;
	}

	private async Task<OnlineZeeplevel> DrawFirstLevel(CancellationToken stopped)
	{
		for (int attempt = 0; attempt < _playlistAttempts; attempt++)
		{
			OnlineZeeplevel level = await TryStartPlaylist(stopped);

			if (level != null)
			{
				return level;
			}
		}

		return null;
	}

	/// <summary>
	///     The levels a resumed run is done with, empty for a new one. A level the server cannot play is left
	///     out. So is <paramref name="first" />, or the skip to it would land on its older entry.
	/// </summary>
	private List<OnlineZeeplevel> PlayedBefore(OnlineZeeplevel first)
	{
		return AthController.Ctx.Levels
			.Where(level => AdventureLevels.IsPlayable(level.LevelUid, level.WorkshopId) && level.LevelUid != first.UID)
			.Select(level => level.ToOnlineZeepLevel())
			.ToList();
	}

	/// <summary>A resumed run goes on where it stopped: one playlist entry for each level it is done with.</summary>
	private async Task PushFixedPlaylist(CancellationToken stopped)
	{
		List<OnlineZeeplevel> levels = await RandomLevels.Playable(AthController.Ctx.Settings.Playlist);
		stopped.ThrowIfCancellationRequested();
		AthController.Ctx.Settings.Playlist = levels;
		int first = AthController.Ctx.Levels.Count;

		if (first >= levels.Count)
		{
			FrogNotification.Error("The playlist has no level the server can play - pick another one");
			phase.Fail();
			return;
		}

		await PlaylistService.StartPlaylist(levels);
		stopped.ThrowIfCancellationRequested();
		Controller.TransitionTo(new StateAthWaitingForFirstLevel(phase, levels[first], first));
	}

	private async Task PushPlaylist(CancellationToken stopped)
	{
		ZeepkistNetwork.CurrentLobby.RoundTime = PlaylistService.DayLongRoundSeconds;

		if (!AthController.Ctx.DrawsLevels)
		{
			await PushFixedPlaylist(stopped);
			return;
		}

		if (AthController.Ctx.ResumedLevel != null)
		{
			await PushResumedLevel(stopped);
			return;
		}

		OnlineZeeplevel firstLevel = await DrawFirstLevel(stopped);
		stopped.ThrowIfCancellationRequested();

		if (firstLevel == null)
		{
			FrogNotification.Error("Failed to start playlist after multiple attempts");
			phase.Fail();
			return;
		}

		Controller.TransitionTo(new StateAthWaitingForFirstLevel(phase, firstLevel, PlayedBefore(firstLevel).Count));
	}

	private async Task PushResumedLevel(CancellationToken stopped)
	{
		OnlineZeeplevel level = AthController.Ctx.ResumedLevel.ToOnlineZeepLevel();
		List<OnlineZeeplevel> levels = PlayedBefore(level);
		int index = levels.Count;

		levels.Add(level);
		await PlaylistService.StartPlaylist(levels);
		stopped.ThrowIfCancellationRequested();
		Controller.TransitionTo(new StateAthWaitingForFirstLevel(phase, level, index));
	}

	private async Task<OnlineZeeplevel> TryStartPlaylist(CancellationToken stopped)
	{
		try
		{
			OnlineZeeplevel level = await AthController.DrawNextLevelAsync();
			stopped.ThrowIfCancellationRequested();
			List<OnlineZeeplevel> levels = PlayedBefore(level);

			levels.Add(level);
			await PlaylistService.StartPlaylist(levels);
			return level;
		}
		catch (OperationCanceledException) when (stopped.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			Logger.LogError($"Failed to start playlist: {ex.Message}");
			await Task.Delay(_retryDelay, stopped);
			return null;
		}
	}
}
