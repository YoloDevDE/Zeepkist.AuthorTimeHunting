using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.States.Ath.States;

public class StateAthWaitingForLevelLoad(AthPreparingController phase) : AthState(phase, phase.Ath)
{
	public override async void OnLevelLoaded()
	{
		if (IsRunOut())
		{
			phase.RunOut();
			return;
		}

		if (!IsTakenAlready())
		{
			Controller.TransitionTo(new StateAthWaitingForLevelData(phase));
			return;
		}

		try
		{
			await PlaylistService.SkipLevel();
		}
		catch (Exception ex)
		{
			Logger.LogFatal($"StateAthWaitingForLevelLoad: Could not skip a level already taken: {ex.Message}");
			FrogNotification.Error("The server did not take the playlist - the hunt was stopped");
			phase.Fail();
		}
	}

	/// <summary>
	///     Whether the run has nothing left to play: the clock is up, the targets or levels it ends after are in, or
	///     the playlist is through. A hunt that draws levels never runs out, it just draws another one.
	/// </summary>
	private bool IsRunOut()
	{
		AthCtx ctx = AthController.Ctx;

		if (ctx.IsTimeOver() || ctx.HasReachedEnd)
		{
			return true;
		}

		if (ctx.Settings.RandomPlaylist || ctx.Settings.DrawsAfterPlaylist)
		{
			return false;
		}

		List<OnlineZeeplevel> playlist = ZeepkistNetwork.CurrentLobby.Playlist;

		return ctx.Settings.PlaylistEnd switch
		{
			PlaylistEnd.StartOver => false,
			PlaylistEnd.Missed => playlist.All(level => ctx.Levels.Any(played => IsTaken(played, level))),
			_ => ctx.Levels.Count >= playlist.Count
		};
	}

	/// <summary>On a second pass of a playlist that only plays what was missed, a level taken already is skipped.</summary>
	private bool IsTakenAlready()
	{
		AthCtx ctx = AthController.Ctx;

		if (ctx.Settings.RandomPlaylist || ctx.Settings.PlaylistEnd != PlaylistEnd.Missed)
		{
			return false;
		}

		List<OnlineZeeplevel> playlist = ZeepkistNetwork.CurrentLobby.Playlist;
		int index = ZeepkistNetwork.CurrentLobby.CurrentPlaylistIndex;

		if (index < 0 || index >= playlist.Count)
		{
			return false;
		}

		return ctx.Levels.Any(played => IsTaken(played, playlist[index]));
	}

	private static bool IsTaken(Level played, OnlineZeeplevel level)
	{
		return played.TargetAcquired && played.LevelUid == level.UID;
	}
}
