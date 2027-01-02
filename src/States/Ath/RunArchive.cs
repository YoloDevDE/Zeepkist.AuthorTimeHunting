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
	private const float _savedSeconds = 4f;

	/// <summary>Says that the last hunt is in the history, and how many trophies it added to the <paramref name="known" /> ones.</summary>
	public static void AnnounceSaved(ModServices services, int known)
	{
		int earned = services.Trophies.Records.Count - known;

		if (earned == 0)
		{
			FrogNotification.Info("Last hunt saved in History", _savedSeconds);
			return;
		}

		string trophies = earned == 1 ? "1 new trophy" : $"{earned} new trophies";

		FrogNotification.Gold($"Last hunt saved in History - {trophies}", _savedSeconds);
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

		return records.Where(record => !record.Aborted && !record.Invalid && SameRules(record, code, ctx.Settings.GoalName))
			.All(record => record.AuthorMedals < ctx.AuthorMedals);
	}

	public static string PlayerName()
	{
		return ZeepkistNetwork.LocalPlayer?.Username;
	}

	/// <summary>The run as the history keeps it, once it is saved.</summary>
	public static RunRecord RecordOf(AthController ath)
	{
		return BuildRecord(ath.Ctx, ath.Gamemode?.DisplayName, ath.RuleCode, PlayerName(), DateTime.Now);
	}

	/// <summary>True when the run went into the history.</summary>
	public static bool Save(AthController ath)
	{
		ath.Ctx.NewBest = BeatsHistory(ath.Ctx, ath.RuleCode, ath.Services.History.Records);

		if (StaysOut(ath.Ctx))
		{
			ath.Services.Snapshots.Clear();
			return false;
		}

		RunRecord record = BuildRecord(ath.Ctx, ath.Gamemode?.DisplayName, ath.RuleCode, PlayerName(), DateTime.Now);

		ath.Services.History.Add(record);
		Collect(ath.Services, record);
		ath.Services.Snapshots.Clear();
		SavePlaylistIfConfigured(ath.Ctx);

		return true;
	}

	/// <summary>
	///     The run left behind goes into the history as aborted, instead of being resumed, and its recap plays like after any
	///     hunt.
	/// </summary>
	public static void SaveAbandoned(ModServices services)
	{
		if (services.Snapshots.Saved == null)
		{
			return;
		}

		services.Recap.ShowPast(HistoryPage.Report(SaveLeftBehind(services, true)));
	}

	/// <summary>
	///     A player's part in a multiplayer hunt goes into the history, with its trophies. Without a single finish
	///     there is nothing to keep. True when it went into the history.
	/// </summary>
	public static bool SaveLobby(
		ModServices services,
		AthCtx ctx,
		string gamemode,
		string ruleCode,
		bool aborted,
		bool ranOutOfTime
	)
	{
		if (!HasFinish(ctx))
		{
			Logger.LogInfo("RunArchive: No level of the multiplayer hunt was finished, so nothing is saved.");
			return false;
		}

		if (StaysOut(ctx))
		{
			return false;
		}

		RunRecord record = BuildRecord(ctx, gamemode, ruleCode, PlayerName(), DateTime.Now);

		record.Aborted = aborted;
		record.RanOutOfTime = ranOutOfTime;
		services.History.Add(record);
		Collect(services, record);

		return true;
	}

	/// <summary>
	///     The run a restart gave up goes into the history without a recap, only a notification says so. Without a single
	///     finish there is nothing to keep.
	/// </summary>
	public static void SaveRestarted(AthController ath)
	{
		if (!HasFinish(ath.Ctx))
		{
			Logger.LogInfo("RunArchive: No level was finished before the restart, so nothing is saved.");
			ath.Services.Snapshots.Clear();
			return;
		}

		int known = ath.Services.Trophies.Records.Count;

		if (!Save(ath))
		{
			return;
		}

		AnnounceSaved(ath.Services, known);
	}

	/// <summary>
	///     The run left behind in overtime goes into the history like any run whose time ran out, and its recap plays once
	///     the ATH Menu opens.
	/// </summary>
	public static void SaveTimedOut(ModServices services)
	{
		services.Recap.Postpone(HistoryPage.Report(SaveLeftBehind(services, false)));
		Logger.LogInfo("RunArchive: The run left behind was in overtime, so it is over and in the history.");
	}

	/// <summary>
	///     The run left behind is thrown away: it never reaches the history, and its trophies count for nothing. Its file is
	///     kept among the deleted ones.
	/// </summary>
	public static void Trash(ModServices services)
	{
		services.Snapshots.Trash();
		FrogNotification.Info("Hunt thrown away");
		Logger.LogInfo("RunArchive: The run left behind was thrown away.");
	}

	private static RunRecord BuildRecord(AthCtx ctx, string gamemode, string ruleCode, string playerName, DateTime endedAt)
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
			RuleCode = ruleCode,
			Cards = ctx.Cards.Picked.ToList(),
		};
	}

	/// <summary>The run's trophies go into the collection, its stats do not.</summary>
	private static void Collect(ModServices services, RunRecord record)
	{
		services.Trophies.Collect(record.Awards.Where(award => !IsStat(award)).Select(award => award.Title), record.EndedAt);
	}

	private static bool HasFinish(AthCtx ctx)
	{
		return ctx.Levels.Any(level => level.PersonalBestTime >= 0);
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

	private static bool SameRules(RunRecord record, string code, string goalName)
	{
		if (string.IsNullOrEmpty(code))
		{
			return string.IsNullOrEmpty(record.RuleCode) && record.TargetName == goalName;
		}

		return record.RuleCode == code;
	}

	private static RunRecord SaveLeftBehind(ModServices services, bool aborted)
	{
		RunSnapshot saved = services.Snapshots.Saved;
		AthCtx ctx = Restored(saved);
		string gamemode = services.Gamemodes.Resolve(saved.GamemodeId, saved.Settings)?.DisplayName;
		string code = services.Gamemodes.CodeOf(saved.Settings);

		ctx.NewBest = !aborted && BeatsHistory(ctx, code, services.History.Records);

		RunRecord record = BuildRecord(ctx, gamemode, code, saved.PlayerName, saved.SavedAt);

		record.Aborted = aborted;
		record.RanOutOfTime = !aborted;

		if (StaysOut(ctx))
		{
			services.Snapshots.Clear();
			return record;
		}

		services.History.Add(record);
		Collect(services, record);
		services.Snapshots.Clear();
		SavePlaylistIfConfigured(ctx);

		return record;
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
			$"ATH-HUNT-{DateTime.Now.ToString($"yyyy-MM-dd_HH-mm-ss_{ctx.AuthorMedals}_{ctx.GoldMedals}_{ctx.Penalties}")}";
		PlaylistSaveJSON playlistSaveFile = new();
		playlistSaveFile.name = playlistName;
		playlistSaveFile.levels = ctx.Levels.Select(level => level.ToOnlineZeepLevel()).ToList();
		playlistSaveFile.roundLength = 420;
		playlistSaveFile.amountOfLevels = ctx.Levels.Count;
		playlistSaveFile.CreateEditor().Save();
	}

	/// <summary>Whether Devmode touched the hunt, which keeps it out of the history but a fresh profile's.</summary>
	private static bool StaysOut(AthCtx ctx)
	{
		if (!ctx.Cheated || Developer.Developer.FreshProfile)
		{
			return false;
		}

		Logger.LogInfo("RunArchive: Devmode touched the hunt, so it stays out of the history.");

		return true;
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
			Colour = RecordColours.ToHex(award.Colour),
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
			BrokenReason = level.BrokenReason,
			Attempts = level.Attempt,
			Crashes = level.Crashes,
			WheelsLost = level.WheelsLost,
			DurationMs = level.GetPlayDuration().TotalMilliseconds,
			AuthorTime = level.AuthorTime,
			GoldTime = level.GoldTime,
			TargetTime = level.TargetTime,
			SkipTime = level.SkipTime,
			PersonalBest = level.PersonalBestTime,
			Medal = level.BestMedal()?.ToString(),
		};
	}
}
