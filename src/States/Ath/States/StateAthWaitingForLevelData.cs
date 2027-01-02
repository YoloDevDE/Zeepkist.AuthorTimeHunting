using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;
using ZeepSDK.Level;

namespace AuthorTimeHunting.States.Ath.States;

public class StateAthWaitingForLevelData(AthPreparingController phase) : AthState(phase, phase.Ath)
{
	private const int _maxConsecutiveBrokenLevels = 5;

	/// <summary>How long a level waits at most for its medals from GTR, in milliseconds. After that it is hunted without them.</summary>
	private const int _mostLearningMs = 3000;

	/// <summary>Whether the level is a good one and only waits for its medals.</summary>
	private bool _accepts;

	public override async void Enter()
	{
		AthController.Services.LevelSummary.Hide();

		try
		{
			if (IsNull(LevelApi.CurrentLevel))
			{
				await Task.Delay(100);
				Controller.TransitionTo(new StateAthWaitingForLevelData(phase));
				return;
			}

			Level currentLevel = new(LevelApi.CurrentLevel);

			if (IsBrokenLevel(currentLevel))
			{
				HandleBrokenLevel();
				return;
			}

			if (IsDuplicateLevel(currentLevel))
			{
				Controller.TransitionTo(new StateAthWaitingForExtraLevel(phase));
				return;
			}

			_accepts = true;
			await Task.WhenAny(AthController.RandomLevels.LearnAsync(currentLevel.LevelUid), Task.Delay(_mostLearningMs));
			Accept();
		}
		catch (Exception ex)
		{
			Logger.LogFatal(
				$"StateAthWaitingForLevelData: Unhandled exception, ending the run: {ex.Message}\nStack trace: {ex.StackTrace}"
			);
			FrogNotification.Error("Could not process the level - the hunt was stopped");
			phase.Fail();
		}
	}

	public override void Exit()
	{
		_accepts = false;
	}

	/// <summary>Another level came while this one waited for its medals, so that one is looked at instead.</summary>
	public override void OnLevelLoaded()
	{
		if (!_accepts)
		{
			return;
		}

		Controller.TransitionTo(new StateAthWaitingForLevelData(phase));
	}

	/// <summary>The attempt does not wait for the medals. The state after this one is who starts it.</summary>
	public override void OnRoundStarted()
	{
		if (!_accepts)
		{
			return;
		}

		Accept();
		(AthController.CurrentLeafState as AthState)?.OnRoundStarted();
	}

	/// <summary>The level is played. Nothing once the hunt has left it, or a round already started on it.</summary>
	private void Accept()
	{
		if (!_accepts)
		{
			return;
		}

		_accepts = false;
		AthController.Ctx.ConsecutiveDuplicateCount = 0;
		AthController.Ctx.ConsecutiveBrokenCount = 0;
		AthController.Services.Recovery.Hide();
		Controller.InvokeFinish();
	}

	private void HandleBrokenLevel()
	{
		AthController.Ctx.ConsecutiveBrokenCount++;

		if (AthController.Ctx.ConsecutiveBrokenCount >= _maxConsecutiveBrokenLevels)
		{
			Logger.LogFatal(
				$"StateAthWaitingForLevelData: {_maxConsecutiveBrokenLevels} levels in a row failed to load, stopping the run."
			);
			AthController.Services.Recovery.Hide();
			FrogNotification.Error("Levels keep failing to load - the hunt was stopped");
			phase.Fail();
			return;
		}

		Controller.TransitionTo(new StateAthWaitingForReplacementLevel(phase));
	}

	/// <summary>
	///     Whether the level that loaded is not the one the playlist asked for. The name is the
	///     fallback to the UID, because some levels load with a different UID than the backend
	///     lists, and judged on the UID alone they would be replaced forever.
	/// </summary>
	private bool IsBrokenLevel(Level level)
	{
		List<OnlineZeeplevel> playlist = ZeepkistNetwork.CurrentLobby.Playlist;
		int currentIndex = ZeepkistNetwork.CurrentLobby.CurrentPlaylistIndex;

		if (currentIndex < 0 || currentIndex >= playlist.Count)
		{
			Logger.LogWarning(
				$"StateAthWaitingForLevelData: Playlist index {currentIndex} is outside a playlist of {playlist.Count} entries, accepting '{level.Name}' as loaded."
			);
			return false;
		}

		OnlineZeeplevel expected = playlist[currentIndex];

		if (expected.UID == level.LevelUid)
		{
			return false;
		}

		if (expected.Name != level.Name)
		{
			Logger.LogWarning(
				$"StateAthWaitingForLevelData: The playlist asked for '{expected.Name}' (UID {expected.UID}, " +
				$"workshop {expected.WorkshopID}), but '{level.Name}' (UID {level.LevelUid}) loaded."
			);

			return true;
		}

		Logger.LogWarning(
			$"StateAthWaitingForLevelData: '{level.Name}' loaded with UID {level.LevelUid} where the playlist says {expected.UID}, accepting it on its name."
		);

		return false;
	}

	/// <summary>Only a hunt that draws levels rejects a duplicate: a playlist decides itself what comes again.</summary>
	private bool IsDuplicateLevel(Level level)
	{
		RunSettings settings = AthController.Ctx.Settings;

		return (settings.RandomPlaylist || settings.DrawsAfterPlaylist) && settings.RejectDuplicateLevels &&
		       AthController.Ctx.Levels.Contains(level);
	}

	private bool IsNull(LevelScriptableObject level)
	{
		if (level != null)
		{
			return false;
		}

		Logger.LogError("OnPlayerSpawned: Failed to create Level object");
		return true;
	}
}
