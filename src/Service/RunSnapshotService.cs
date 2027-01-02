using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The run that is still going, kept on disk while it is played so a quit, a lost connection or a crash leaves it
///     there to resume. A run that ends, or is stopped, takes it away.
/// </summary>
public class RunSnapshotService
{
	/// <summary>The file's name in the mod's storage, without its extension.</summary>
	private readonly string _name = Developer.Developer.File("resume");

	private readonly IModStorage _storage;

	/// <summary>The last write, done beside the game so it never holds up a frame.</summary>
	private Task _writing = Task.CompletedTask;

	public RunSnapshotService(IModStorage storage)
	{
		_storage = storage;
		Saved = Load();

		if (Saved == null)
		{
			return;
		}

		Logger.LogInfo($"RunSnapshotService: A run of {Saved.Levels.Count} finished levels waits for a resume.");
	}

	/// <summary>The run left behind, or null when there is none.</summary>
	public RunSnapshot Saved { get; private set; }

	/// <summary>
	///     The run left behind had no time left or was in overtime, its last chance. Leaving ends it, so it cannot be
	///     resumed.
	/// </summary>
	public bool TimeIsUp => Saved != null && Saved.Settings.Timed && (Saved.Overtime || Saved.ClockMs <= 0d);

	/// <summary>
	///     The level being played is the unfinished one; one already done with counts as finished. While a resume
	///     is still starting, the level it waits for is the unfinished one.
	/// </summary>
	public static RunSnapshot Build(AthCtx ctx, string gamemodeId)
	{
		Level unfinished = ctx.ResumedLevel ?? Unfinished(ctx.CurrentLevel);

		return new RunSnapshot
		{
			SavedAt = DateTime.Now,
			PlayerName = RunArchive.PlayerName(),
			GamemodeId = gamemodeId,
			Settings = ctx.Settings,
			FreeSkips = ctx.AvaiableFreeSkips,
			LivesLeft = ctx.LivesLeft,
			ExtraLives = ctx.Cards.ExtraLives,
			DoublesLeft = ctx.Cards.DoublesLeft,
			Cards = ctx.Cards.ToSnapshot(),
			PickedCards = ctx.Cards.Picked.ToList(),
			CollectedLevels = ctx.Cards.Collected.ToList(),
			Invalid = ctx.Invalid,
			Cheated = ctx.Cheated,
			ClockShiftMs = ctx.ClockShiftMs,
			Levels = ctx.Levels.Where(level => level != unfinished).Select(ToSnapshot).ToList(),
			Unfinished = unfinished == null ? null : ToSnapshot(unfinished),
			ClockMs = ctx.GetClockTime().TotalMilliseconds,
			Overtime = ctx.Overtime,
			TargetMedals = ctx.AuthorMedals,
		};
	}

	/// <summary>The run is through, and the history has it.</summary>
	public void Clear()
	{
		Saved = null;
		Flush();

		if (!_storage.JsonFileExists(_name))
		{
			return;
		}

		_storage.DeleteJsonFile(_name);
	}

	/// <summary>Waits until the last write is on disk: before the file is deleted, or ATH goes.</summary>
	public void Flush()
	{
		_writing.Wait();
	}

	/// <summary>Writes the run as it stands, in the background. A run with nothing played yet is not worth a resume.</summary>
	public void Keep(AthController run)
	{
		RunSnapshot snapshot = Build(run.Ctx, run.Gamemode.Id);

		if (snapshot.Levels.Count == 0 && snapshot.Unfinished == null)
		{
			return;
		}

		Saved = snapshot;
		Flush();
		_writing = Task.Run(() => _storage.SaveToJson(_name, snapshot));
	}

	/// <summary>What the run left behind is: "Author Time Hunt - 7 levels, 4 AT, 41:12 left - 2026-12-19 14:03".</summary>
	public string Summary(GamemodeRegistry gamemodes)
	{
		if (Saved == null)
		{
			return "";
		}

		string gamemode = gamemodes.Resolve(Saved.GamemodeId, Saved.Settings)?.DisplayName ?? Saved.GamemodeId;
		int levels = Saved.Levels.Count + (Saved.Unfinished == null ? 0 : 1);
		string clock = TimeFormatter.FormatDuration((int)Saved.ClockMs);
		string clockText = Saved.Settings.Timed ? $"{clock} left" : $"{clock} played";
		string levelText = levels == 1 ? "1 level" : $"{levels} levels";

		return $"{gamemode} - {levelText}, {Saved.TargetMedals} {Saved.Settings.GoalLabel}, {clockText} - " +
		       Saved.SavedAt.ToString("yyyy-MM-dd HH:mm");
	}

	/// <summary>The player throws the run away: it moves to the deleted files.</summary>
	public void Trash()
	{
		Saved = null;
		Flush();
		ProgressVault.MoveToDeleted(_name);
	}

	/// <summary>Holds copies of what the level still changes, as the snapshot is written while the level is played on.</summary>
	private static LevelSnapshot ToSnapshot(Level level)
	{
		return new LevelSnapshot
		{
			Uid = level.LevelUid,
			WorkshopId = level.WorkshopId,
			Name = level.Name,
			Author = level.Author,
			AuthorTime = level.AuthorTime,
			GoldTime = level.GoldTime,
			SilverTime = level.SilverTime,
			BronzeTime = level.BronzeTime,
			TargetTime = level.TargetTime,
			SkipTime = level.SkipTime,
			Goal = level.Goal,
			BonusTime = level.BonusTime,
			Attempts = level.Attempt,
			AttemptLog = level.Attempts.ToList(),
			Crashes = level.Crashes,
			WheelsLost = level.WheelsLost,
			TopSpeedKmh = level.TopSpeedKmh,
			ArmsUpSeconds = level.ArmsUpSeconds,
			SpinSeconds = level.SpinSeconds,
			LongestAirSeconds = level.LongestAirSeconds,
			Surfaces = level.Surfaces.ToList(),
			FinishedWithoutWheels = level.FinishedWithoutWheels,
			RioluFinish = level.RioluFinish,
			LaterFinishes = level.LaterFinishes,
			HandsFreeFinish = level.HandsFreeFinish,
			DejaVuFinish = level.DejaVuFinish,
			FastestFinishByHand = level.FastestFinishByHand,
			FirstAttemptFinish = level.FirstAttemptFinish,
			Checkpoints = level.Checkpoints,
			InvalidFinish = level.InvalidFinish,
			CatMet = level.CatMet,
			CatHit = level.CatHit,
			AirSeconds = level.AirSeconds,
			LongestTwoWheelSeconds = level.LongestTwoWheelSeconds,
			DistanceMeters = level.DistanceMeters,
			SurfaceSeconds = new Dictionary<string, double>(level.SurfaceSeconds),
			WheelSeconds = level.WheelSeconds.ToArray(),
			ClockAtTargetMs = level.ClockAtTargetMs,
			Skipped = level.Skipped,
			FreeSkipped = level.FreeSkipped,
			Broken = level.LevelBroken,
			AutoBroken = level.AutoBroken,
			BrokenReason = level.BrokenReason,
			Stopped = level.IsStopped,
			Shared = level.Shared,
			TakenByTeam = level.TakenByTeam,
			TakenByAll = level.TakenByAll,
			LobbySize = level.LobbySize,
			MedalPlace = level.MedalPlace,
			PersonalBest = level.PersonalBestTime,
			PlayedMs = level.GetPlayDuration().TotalMilliseconds,
			TimeBonusMs = level.TimeBonusMs,
			PenaltyTime = level.PenaltyTime,
			PenaltyMs = level.PenaltyMs,
			Board = level.Board,
		};
	}

	private static Level Unfinished(Level level)
	{
		if (level == null || level.IsStopped || level.LevelBroken)
		{
			return null;
		}

		return level;
	}

	private RunSnapshot Load()
	{
		if (!_storage.JsonFileExists(_name))
		{
			return null;
		}

		return _storage.LoadFromJson<RunSnapshot>(_name);
	}
}
