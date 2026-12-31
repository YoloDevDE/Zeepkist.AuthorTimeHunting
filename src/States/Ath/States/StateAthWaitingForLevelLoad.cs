using System;
using System.Collections.Generic;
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
		if (AthController.IsRunOut())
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

		return ctx.HasTaken(playlist[index].UID);
	}
}
