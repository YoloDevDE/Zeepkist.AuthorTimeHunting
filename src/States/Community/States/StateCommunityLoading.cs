using System;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;

namespace AuthorTimeHunting.States.Community.States;

/// <summary>
///     Waits for <paramref name="level" /> to be downloaded, skips the lobby to it at <paramref name="index" /> and
///     waits for it to load. A level that never loads is given up for the next one. A new level the host skipped
///     to by hand while it waits is taken instead.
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

	/// <summary>
	///     A level the hunt already had, or any level before the hunt's skip went out, is the lobby passing through:
	///     the skip to the hunt's level follows.
	/// </summary>
	public override void OnLevelLoaded(LevelScriptableObject loaded, int loadedIndex)
	{
		if (CommunityController.IsSame(loaded, level.UID, level.Name))
		{
			Controller.TransitionTo(new StateCommunityRacing(Community));
			return;
		}

		if (_skippedAt == null || Community.Ctx.WasPlayed(loaded.UID)
		                       || !Plugin.Instance.MyConfig.CountManualLevels.Value)
		{
			Logger.LogInfo($"StateCommunityLoading: Waiting on for '{level.Name}', not '{loaded.Name}'.");
			return;
		}

		Logger.LogInfo($"StateCommunityLoading: The host skipped to '{loaded.Name}' by hand, the hunt takes it.");
		Community.Services.Playlist.AdoptLobbyPlaylist();
		Community.Ctx.PlaylistIndex = loadedIndex;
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
