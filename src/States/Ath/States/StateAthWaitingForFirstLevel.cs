using System;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     Waits for the first level to be on disk and for the Start Window to let the hunt go, then skips to it.
///     <paramref name="index" /> is where it sits in the playlist. Reroll sends the level back and the playlist is
///     drawn anew; the levels a reroll would draw are downloaded meanwhile, so their pictures are there at once.
/// </summary>
public class StateAthWaitingForFirstLevel(AthStartingController phase, OnlineZeeplevel level, int index)
	: AthState(phase, phase.Ath)
{
	private CancellationTokenSource _cts;

	public override async void Enter()
	{
		_cts = new CancellationTokenSource();

		try
		{
			await WaitForLevel(_cts.Token);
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

	private async Task WaitForLevel(CancellationToken stopped)
	{
		// The Start Window is still up and its watchdog only counts silence. Downloading a
		// level off the workshop is the longest wait in the whole setup and the only one that
		// arrives without a step of its own, so it says so before it starts.
		AthController.Services.Loading.Step("Downloading the level");
		DownloadRerolls();

		await AthController.Services.WorkshopDownloads.WaitUntilReadyAsync(level);
		stopped.ThrowIfCancellationRequested();
		AthController.Services.Duel.ReadyCheck.LevelIsHere();

		bool start = await AthController.Services.Loading.WaitForStartAsync();
		stopped.ThrowIfCancellationRequested();

		if (!start)
		{
			Reroll();
			return;
		}

		await SkipToFirstLevel();
		stopped.ThrowIfCancellationRequested();

		Controller.InvokeFinish();
	}

	/// <summary>The levels the rerolls left would draw, downloaded with their pictures while the window is read.</summary>
	private void DownloadRerolls()
	{
		if (!AthController.Ctx.Settings.RandomPlaylist || AthController.Ctx.ResumedLevel != null)
		{
			return;
		}

		AthController.Services.DownloadAhead(RandomLevels.Upcoming(AthController.Services.Loading.RerollsLeft));
	}

	/// <summary>The level rerolled away is never drawn again; another one takes its place in a new playlist.</summary>
	private void Reroll()
	{
		RandomLevels.Reject(level.UID);
		AthController.Services.Loading.Rerolled();
		Controller.TransitionTo(new StateAthWaitingForPlaylist(phase));
	}

	private async Task SkipToFirstLevel()
	{
		try
		{
			await PlaylistService.SkipToLevel(index);
		}
		catch (Exception ex)
		{
			Logger.LogError($"Failed to skip level: {ex.Message}");
			FrogNotification.Error("Error while skipping to the first level");
		}
	}
}
