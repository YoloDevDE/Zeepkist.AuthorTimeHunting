using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistNetworking;
using ZeepSDK.Level;

namespace AuthorTimeHunting.States.Ath.States;

public class StateAthWaitingForFirstRun(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	public override void Enter()
	{
		try
		{
			LevelScriptableObject level = LevelApi.CurrentLevel;
			AthController.Ctx.InitializingNewLevel(level, AthController.RandomLevels.Drawn(level.UID));
		}
		catch (Exception e)
		{
			Logger.LogError(
				$"StateAthWaitingForFirstRun: Failed to start level: {e.Message}\nStack trace: {e.StackTrace}");
			phase.Fail();
		}
	}

	public override void OnRoundStarted()
	{
		_ = StartRoundAsync();
		Controller.TransitionTo(new StateAthWaitingForFinish(phase));
	}

	/// <summary>
	///     Queues the next level first, so a level written off right away still has one to skip to, then writes
	///     the level off the way the Broken button does when its medals cannot be earned in order.
	/// </summary>
	private async Task StartRoundAsync()
	{
		await AddLevelAsync();

		Level level = AthController.Ctx.CurrentLevel;

		if (level == null || !level.HasImpossibleMedals)
		{
			return;
		}

		Logger.LogWarning(
			$"StateAthWaitingForFirstRun: '{level.Name}' has gold {level.GoldTime} under author {level.AuthorTime}, writing it off as broken.");
		FrogNotification.Warn("Gold is faster than the author time - skipped as broken", 4f);
		AthRequests.SkipBroken();
	}

	private async Task AddLevelAsync()
	{
		if (!AthController.Ctx.Settings.RandomPlaylist)
		{
			return;
		}

		try
		{
			Logger.LogInfo("Adding Random Level");
			OnlineZeeplevel level = await RandomLevels.DrawRandomLevelAsync();

			await PlaylistService.AddLevelToCurrentPlaylist(level);
		}
		catch (Exception e)
		{
			Logger.LogError($"StateAthWaitingForFirstRun: Could not pre-load the next level: {e.Message}");
			FrogNotification.Warn("Could not load the next level - the playlist may run out");
		}
	}
}
