using System;
using System.Threading;
using System.Threading.Tasks;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Community.States;

/// <summary>
///     Sends the lobby on to the level after the current one, which <see cref="CommunityLineup" /> holds ready. Past
///     the playlist's last level the hunt is over.
/// </summary>
public class StateCommunityNextLevel(CommunityController controller) : CommunityState(controller)
{
	private CancellationTokenSource _cts;

	public override async void Enter()
	{
		_cts = new CancellationTokenSource();

		try
		{
			await PickNext(_cts.Token);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Logger.LogFatal($"StateCommunityNextLevel: {ex.Message}\n{ex.StackTrace}");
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
		CommunityLineup lineup = Community.Lineup;

		await lineup.Buffer();
		stopped.ThrowIfCancellationRequested();

		OnlineZeeplevel next = lineup.NextLevel;

		if (next == null)
		{
			Controller.TransitionTo(new StateCommunityOver(Community));
			return;
		}

		_ = Community.RandomLevels.LearnAsync(next.UID);
		Community.Broadcast.NextLevel(lineup.Upcoming());
		Controller.TransitionTo(new StateCommunityLoading(Community, next, lineup.NextIndex));
	}
}
