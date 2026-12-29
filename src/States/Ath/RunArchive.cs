using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.Util;
using ZeepkistClient;

namespace AuthorTimeHunting.States.Ath;

/// <summary>Writes a finished run into the match history and, when the settings say so, saves its playlist.</summary>
public static class RunArchive
{
	public static void Save(AthController ath)
	{
		ath.Ctx.NewBest = BeatsHistory(ath.Ctx, ath.RuleCode, ath.Services.History.Records);

		if (ath.Ctx.Cheated && !Developer.Developer.FreshProfile)
		{
			Logger.LogInfo("RunArchive: A Devmode cheat touched the run, so it stays out of the history.");
			ath.Services.Snapshots.Clear();
			return;
		}

		RunRecord record = BuildRecord(ath.Ctx, ath.Gamemode?.DisplayName, ath.RuleCode, PlayerName(),
			DateTime.Now);

		ath.Services.History.Add(record);
		Collect(ath.Services, record);
		ath.Services.Snapshots.Clear();
		SavePlaylistIfConfigured(ath.Ctx);
	}

	/// <summary>
	///     A player's part in a multiplayer hunt goes into the history, with its trophies. Without a single finish
	///     there is nothing to keep.
	/// </summary>
	public static void SaveLobby(ModServices services, AthCtx ctx, string gamemode, string ruleCode, bool aborted,
		bool ranOutOfTime)
	{
		if (ctx.Levels.All(level => level.PersonalBestTime < 0))
		{
			Logger.LogInfo("RunArchive: No level of the multiplayer hunt was finished, so nothing is saved.");
			return;
		}

		RunRecord record = BuildRecord(ctx, gamemode, ruleCode, PlayerName(), DateTime.Now);

		record.Aborted = aborted;
		record.RanOutOfTime = ranOutOfTime;
		services.History.Add(record);
		Collect(services, record);
	}

	/// <summary>
	///     The run left behind goes into the history as aborted, instead of being resumed, and its recap opens in the
	///     ATH Menu.
	/// </summary>
	public static void SaveAbandoned(ModServices services)
	{
		RunSnapshot saved = services.Snapshots.Saved;

		if (saved == null)
		{
			return;
		}

		AthCtx ctx = Restored(saved);
		string gamemode = services.Gamemodes.Resolve(saved.GamemodeId, saved.Settings)?.DisplayName;
		RunRecord record = BuildRecord(ctx, gamemode, services.Gamemodes.CodeOf(saved.Settings), saved.PlayerName,
			saved.SavedAt);

		record.Aborted = true;
		services.History.Add(record);
		Collect(services, record);
		services.Snapshots.Clear();
		SavePlaylistIfConfigured(ctx);
		services.Menu.ShowRecap(HistoryPage.Report(record));
	}

	/// <summary>The run left behind is thrown away: it never reaches the history, and its trophies count for nothing.</summary>
	public static void Trash(ModServices services)
	{
		services.Snapshots.Clear();
		FrogNotification.Info("Run thrown away");
		Logger.LogInfo("RunArchive: The run left behind was thrown away.");
	}

	/// <summary>
	///     Whether the run took more targets than every finished run in the history under the same rules - the same
	///     rule code, or the same target for runs older than codes. None for a run that took no target or is invalid.
	/// </summary>
	public static bool BeatsHistory(AthCtx ctx, string code, IReadOnlyList<RunRecord> records)
	{
		if (ctx.AuthorMedals == 0 || ctx.Invalid)
		{
			return false;
		}

		return records
			.Where(record => !record.Aborted && !record.Invalid && SameRules(record, code, ctx.Settings.GoalName))
			.All(record => record.AuthorMedals < ctx.AuthorMedals);
	}

	private static bool SameRules(RunRecord record, string code, string goalName)
	{
		if (string.IsNullOrEmpty(code))
		{
			return string.IsNullOrEmpty(record.RuleCode) && record.TargetName == goalName;
		}

		return record.RuleCode == code;
	}

	public static string PlayerName()
	{
		return ZeepkistNetwork.LocalPlayer?.Username;
	}

	/// <summary>The run's trophies go into the collection, its stats do not.</summary>
	private static void Collect(ModServices services, RunRecord record)
	{
		services.Trophies.Collect(record.Awards.Where(award => !IsStat(award)).Select(award => award.Title),
			record.EndedAt);
	}

	private static bool IsStat(RunAwardRecord award)
	{
		return TrophyCatalog.Named(award.Title, award.Fun).Tier == TrophyTier.Stats;
	}

	/// <summary>The run as it was left, the level it was left on included.</summary>
	private static AthCtx Restored(RunSnapshot saved)
	{
		AthCtx ctx = new(saved);

		if (ctx.ResumedLevel == null)
		{
			return ctx;
		}

		ctx.Levels.Add(ctx.ResumedLevel);

		return ctx;
	}

	private static RunRecord BuildRecord(AthCtx ctx, string gamemode, string ruleCode, string playerName,
		DateTime endedAt)
	{
		RunStatistics stats = new(ctx.Levels);

		return new RunRecord
		{
			EndedAt = endedAt,
			PlayerName = playerName,
			Invalid = ctx.Invalid,
			Gamemode = gamemode,
			LevelsPlayed = ctx.Levels.Count,
			AuthorMedals = ctx.AuthorMedals,
			GoldMedals = ctx.GoldMedals,
			Penalties = ctx.Penalties,
			TotalAttempts = stats.TotalAttempts,
			DurationMs = ctx.Duration,
			DrivenMs = ctx.GetTotalLevelPlayDuration().TotalMilliseconds,
			RanOutOfTime = ctx.IsTimeOver(),
			Levels = ctx.Levels.Select(ToRecord).ToList(),
			Awards = RunAwards.Build(ctx).Select(ToRecord).ToList(),
			TargetName = ctx.Settings.GoalName,
			Goal = ctx.Settings.Goal.ToString(),
			SkipMedal = ctx.Settings.SkipMedal.ToString(),
			RuleCode = ruleCode
		};
	}

	private static RunAwardRecord ToRecord(RunAward award)
	{
		return new RunAwardRecord
		{
			Title = award.Title,
			Value = award.Value,
			Caption = award.Caption,
			Detail = award.Detail,
			LevelUids = award.LevelUids.ToList(),
			Fun = award.Fun,
			Colour = RecordColours.ToHex(award.Colour)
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
			TargetTime = level.TargetTime,
			SkipTime = level.SkipTime,
			PersonalBest = level.PersonalBestTime,
			Medal = level.BestMedal()?.ToString()
		};
	}

	private static void SavePlaylistIfConfigured(AthCtx ctx)
	{
		if (!Plugin.Instance.MyConfig.SavePlaylistOnRunEnd.Value)
		{
			return;
		}

		if (ctx.Levels.Count == 0)
		{
			Logger.LogInfo("RunArchive: Run too short to save a playlist, skipping.");
			return;
		}

		string playlistName =
			$"ATH-RUN-{DateTime.Now.ToString($"yyyy-MM-dd_HH-mm-ss_{ctx.AuthorMedals}_{ctx.GoldMedals}_{ctx.Penalties}")}";
		PlaylistSaveJSON playlistSaveFile = new();
		playlistSaveFile.name = playlistName;
		playlistSaveFile.levels = ctx.Levels.Select(level => level.ToOnlineZeepLevel()).ToList();
		playlistSaveFile.roundLength = 420;
		playlistSaveFile.amountOfLevels = ctx.Levels.Count;
		playlistSaveFile.CreateEditor().Save();
	}
}
