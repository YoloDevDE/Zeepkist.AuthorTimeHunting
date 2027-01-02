using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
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
			LevelItem drawn = AthController.RandomLevels.Drawn(level.UID);
			bool resumed = AthController.Ctx.ResumedLevel?.LevelUid == level.UID;

			AthController.Ctx.InitializingNewLevel(level, drawn);
			WarnWithoutRecord(level, drawn, resumed);
			_ = AthController.Services.GraphQL.LoadBoardAsync(AthController.Ctx.CurrentLevel);
		}
		catch (Exception e)
		{
			Logger.LogFatal($"StateAthWaitingForFirstRun: Failed to start level: {e.Message}\nStack trace: {e.StackTrace}");
			phase.Fail();
		}
	}

	/// <summary>A resumed level comes with the attempts it had, so its last one may be gone already.</summary>
	public override void OnRoundStarted()
	{
		phase.NextLevel = AddLevelAsync();
		_ = WriteOffAsync(AthController.Ctx.CurrentLevel);

		if (AthController.Ctx.OnLastAttempt)
		{
			Controller.TransitionTo(new StateAthLevelLost(phase));
			return;
		}

		Controller.TransitionTo(new StateAthWaitingForFinish(phase));
	}

	/// <summary>Puts the next level on the playlist: always on random ones, else behind the playlist's last level.</summary>
	private async Task AddLevelAsync()
	{
		if (!AthController.Ctx.DrawsLevels && !IsPlaylistThrough())
		{
			return;
		}

		AthController.Ctx.DrawsLevels = true;

		try
		{
			Logger.LogDebug("Adding Random Level");
			OnlineZeeplevel level = await AthController.DrawNextLevelAsync();

			await PlaylistService.AddLevelToCurrentPlaylist(level);
		}
		catch (Exception e)
		{
			Logger.LogError($"StateAthWaitingForFirstRun: Could not pre-load the next level: {e.Message}");
			FrogNotification.Warn("Could not load the next level - the playlist may run out");
		}
	}

	/// <summary>Whether the hunt goes on behind its playlist, and no level of it waits after this one.</summary>
	private bool IsPlaylistThrough()
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;

		return AthController.Ctx.Settings.DrawsAfterPlaylist && lobby.CurrentPlaylistIndex + 1 >= lobby.Playlist.Count;
	}

	/// <summary>
	///     Says so when nobody has the record the hunt is after, and what takes the level instead. Not for a resumed
	///     level: it brings its target along, and the level pool does not know it anymore.
	/// </summary>
	private void WarnWithoutRecord(LevelScriptableObject level, LevelItem drawn, bool resumed)
	{
		RunSettings rules = AthController.Ctx.LevelRules;
		HuntMedal? missing = AthController.Ctx.MissingGoal;

		if (resumed)
		{
			return;
		}

		if (missing != null)
		{
			FrogNotification.Warn($"No {RunSettings.NameOf(missing.Value)} on this level - your target is {rules.GoalName}", 5f);
			return;
		}

		if (!rules.HuntsRecord || RunSettings.TimeOf(rules.Goal, level, drawn) > 0d)
		{
			return;
		}

		Logger.LogInfo($"StateAthWaitingForFirstRun: '{level.Name}' has no record, any finish takes it.");
		FrogNotification.Warn($"No {rules.GoalName} on this level yet - any finish sets it", 5f);
	}

	/// <summary>
	///     Writes the level off as Autobroken when it has no time to hunt or its medals cannot be earned in order, once
	///     there is a next level to skip to and unless the run has left this one meanwhile.
	/// </summary>
	private async Task WriteOffAsync(Level level)
	{
		string reason = WriteOffReason(level);

		if (reason == null)
		{
			return;
		}

		await phase.NextLevel;

		if (phase.IsOver)
		{
			return;
		}

		Logger.LogWarning(
			$"StateAthWaitingForFirstRun: '{level.Name}' (author {level.AuthorTime}, gold {level.GoldTime}): {reason}, writing it off as Autobroken."
		);
		FrogNotification.Warn($"{reason} - Autobroken", 4f);
		level.WriteOff(reason);
		phase.MoveOn();
	}

	/// <summary>Why the level cannot be hunted, or null when it can.</summary>
	private string WriteOffReason(Level level)
	{
		if (level == null)
		{
			return null;
		}

		if (level.HasNoTarget)
		{
			return "This level has no medal times";
		}

		if (AthController.Services.Duel.IsBroken(level.LevelUid))
		{
			return "Broken for your opponent";
		}

		return level.HasImpossibleMedals ? "Gold is faster than the author time" : null;
	}
}
