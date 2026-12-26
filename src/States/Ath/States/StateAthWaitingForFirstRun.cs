using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using Steamworks;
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
			_ = LoadBoardAsync(AthController.Ctx.CurrentLevel);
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
	///     the level off the way the Broken button does when it has no time to hunt or its medals cannot be earned
	///     in order.
	/// </summary>
	private async Task StartRoundAsync()
	{
		await AddLevelAsync();

		Level level = AthController.Ctx.CurrentLevel;
		string reason = WriteOffReason(level);

		if (reason == null)
		{
			return;
		}

		Logger.LogWarning(
			$"StateAthWaitingForFirstRun: '{level.Name}' (author {level.AuthorTime}, gold {level.GoldTime}): {reason}, writing it off as broken.");
		FrogNotification.Warn($"{reason} - skipped as broken", 4f);
		AthRequests.SkipBroken();
	}

	/// <summary>Why the level cannot be hunted, or null when it can.</summary>
	private static string WriteOffReason(Level level)
	{
		if (level == null)
		{
			return null;
		}

		if (level.HasNoTarget)
		{
			return "This level has no medal times";
		}

		return level.HasImpossibleMedals ? "Gold is faster than the author time" : null;
	}

	/// <summary>Asks GTR about the level once, on arrival, before the player's own runs can change its record.</summary>
	private async Task LoadBoardAsync(Level level)
	{
		if (level == null || level.Board != null)
		{
			return;
		}

		try
		{
			level.Board = await BoardOf(level);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"StateAthWaitingForFirstRun: No GTR board for '{level.Name}': {e.Message}");
		}
	}

	private async Task<LevelBoard> BoardOf(Level level)
	{
		LevelBoard board = await AthController.Services.GraphQL.GetBoardAsync(level.LevelUid);

		if (board == null)
		{
			return null;
		}

		string you = SteamClient.IsValid ? SteamClient.SteamId.Value.ToString() : null;

		board.HeldByYou = you != null && board.WorldRecordHolderId == you;
		board.MadeByYou = you != null && board.AuthorId == you;
		board.BigThree.Remove(you ?? "");

		return board;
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
