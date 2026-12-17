using System;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;

namespace AuthorTimeHunting.States.Ath;

/// <summary>Writes a finished run into the match history and, when the settings say so, saves its playlist.</summary>
public static class RunArchive
{
	public static void Save(AthController ath)
	{
		ath.Services.History.Add(BuildRecord(ath));
		SavePlaylistIfConfigured(ath.Ctx);
	}

	public static string PlayerName()
	{
		return ZeepkistNetwork.LocalPlayer?.Username;
	}

	private static RunRecord BuildRecord(AthController ath)
	{
		AthCtx ctx = ath.Ctx;

		return new RunRecord
		{
			EndedAt = DateTime.Now,
			PlayerName = PlayerName(),
			Gamemode = ath.Gamemode?.DisplayName,
			LevelsPlayed = ctx.Levels.Count,
			AuthorMedals = ctx.AuthorMedals,
			GoldMedals = ctx.GoldMedals,
			Penalties = ctx.Penalties,
			TotalAttempts = new RunStatistics(ctx.Levels).TotalAttempts,
			DurationMs = ctx.Duration,
			DrivenMs = ctx.GetTotalLevelPlayDuration().TotalMilliseconds,
			RanOutOfTime = ctx.IsTimeOver(),
			Levels = ctx.Levels.Select(ToRecord).ToList()
		};
	}

	private static RunLevelRecord ToRecord(Level level)
	{
		return new RunLevelRecord
		{
			Uid = level.LevelUid,
			Name = level.Name,
			Author = level.Author,
			Status = level.StatusString,
			Attempts = level.Attempt,
			Crashes = level.Crashes,
			WheelsLost = level.WheelsLost,
			DurationMs = level.GetPlayDuration().TotalMilliseconds,
			AuthorTime = level.AuthorTime,
			GoldTime = level.GoldTime,
			PersonalBest = level.PersonalBestTime
		};
	}

	private static void SavePlaylistIfConfigured(AthCtx ctx)
	{
		if (!Plugin.Instance.MyConfig.SavePlaylistOnRunEnd.Value)
		{
			return;
		}

		int playedCount = Math.Max(0, ZeepkistNetwork.CurrentLobby.Playlist.Count - 2);

		if (playedCount == 0)
		{
			Logger.LogInfo("RunArchive: Run too short to save a playlist, skipping.");
			return;
		}

		string playlistName =
			$"ATH-RUN-{DateTime.Now.ToString($"yyyy-MM-dd_HH-mm-ss_{ctx.AuthorMedals}_{ctx.GoldMedals}_{ctx.Penalties}")}";
		PlaylistSaveJSON playlistSaveFile = new();
		playlistSaveFile.name = playlistName;
		playlistSaveFile.levels = ZeepkistNetwork.CurrentLobby.Playlist.GetRange(0, playedCount);
		playlistSaveFile.roundLength = 420;
		playlistSaveFile.amountOfLevels = playedCount;
		playlistSaveFile.CreateEditor().Save();
	}
}
