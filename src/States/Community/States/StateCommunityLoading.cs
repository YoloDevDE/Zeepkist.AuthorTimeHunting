using System;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;
using ZeepSDK.Level;

namespace AuthorTimeHunting.States.Community.States;

/// <summary>
///     Waits for <paramref name="level" /> to be downloaded, skips the lobby to it at <paramref name="index" /> and
///     waits for its round. A level whose round never comes is given up for the next one.
/// </summary>
public class StateCommunityLoading(CommunityController controller, OnlineZeeplevel level, int index)
	: CommunityState(controller)
{
	private static readonly TimeSpan _roundTimeout = TimeSpan.FromSeconds(90);

	private CancellationTokenSource _cts;

	private DateTime? _skippedAt;

	public override async void Enter()
	{
		_cts = new CancellationTokenSource();
		Community.Ctx.PlaylistIndex = index;

		try
		{
			await SkipToLevel(_cts.Token);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Logger.LogError($"StateCommunityLoading: {ex.Message}\n{ex.StackTrace}");
			FrogNotification.Error("The Community Hunt could not load the next level");
			Community.InvokeFinish();
		}
	}

	public override void Exit()
	{
		_cts?.Cancel();
		_cts?.Dispose();
		_cts = null;
	}

	public override void Update()
	{
		if (_skippedAt == null || DateTime.UtcNow - _skippedAt.Value < _roundTimeout)
		{
			return;
		}

		Logger.LogWarning($"StateCommunityLoading: '{level.Name}' (UID {level.UID}) never started, moving on.");
		Controller.TransitionTo(new StateCommunityNextLevel(Community));
	}

	/// <summary>The name is the fallback to the UID: some levels load with another UID than the backend lists.</summary>
	public override void OnRoundStarted()
	{
		LevelScriptableObject loaded = LevelApi.CurrentLevel;

		if (loaded == null || (loaded.UID != level.UID && loaded.Name != level.Name))
		{
			return;
		}

		Controller.TransitionTo(new StateCommunityRacing(Community));
	}

	private async Task SkipToLevel(CancellationToken stopped)
	{
		await Community.Services.WorkshopDownloads.WaitUntilReadyAsync(level);
		stopped.ThrowIfCancellationRequested();

		await Community.Services.Playlist.SkipToLevel(index);
		stopped.ThrowIfCancellationRequested();

		_skippedAt = DateTime.UtcNow;
	}
}
