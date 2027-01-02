using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States.Ath;
using UnityEngine;
using ZeepSDK.Level;
using ZeepSDK.Racing;

namespace AuthorTimeHunting.States;

/// <summary>
///     The made-up hunt Adjust UI puts on the HUD: the level being driven, on the rules picked on the Play page,
///     and whatever its buttons simulate. Its clock counts down from where the simulation starts it, sounds the way a
///     hunt's does, and starts over at zero. Its HUD's buttons do nothing.
/// </summary>
public class AdjustUiRun : IHuntRun
{
	/// <summary>The medals the made-up hunt can pretend are taken, which stand as a best time on the level.</summary>
	private const HudSimulation _medals = HudSimulation.GoldTaken | HudSimulation.AuthorTaken;

	/// <summary>The clock's warnings show one at a time, so turning one on turns the others off.</summary>
	public const HudSimulation ClockWarnings = HudSimulation.HalfTime | HudSimulation.LowTime | HudSimulation.SkipEndsRun |
	                                           HudSimulation.LastMinute | HudSimulation.LastTenSeconds | HudSimulation.Overtime |
	                                           HudSimulation.Snipe;

	/// <summary>Where the clock starts without a warning: well into an hour.</summary>
	private const int _sampleClockMs = 42 * 60000 + 17000;

	/// <summary>Where the clock starts for half time: the middle of an hour.</summary>
	private const int _halfTimeMs = 30 * 60000;

	/// <summary>The skip's price when the rules have none, so the clock's warnings still have a place to start.</summary>
	private const int _fallbackPenaltyMs = 300000;

	private const int _lastMinuteMs = 60000;

	private const int _lastTenSecondsMs = 10000;

	private const int _snipeMs = 20000;

	private const int _overtimeMs = 42000;

	/// <summary>How many made-up levels the Level Summary preview stacks under its cards: as many as it ever shows.</summary>
	private const int _runSoFar = 8;

	private readonly Heartbeat _heartbeat = new();

	/// <summary>What the clock showed last frame, for the sounds that play as it passes a mark.</summary>
	private int _shownMs;

	/// <summary>How long the clock has run since it last started, in milliseconds.</summary>
	private double _spentMs;

	public AdjustUiRun(RunSettings settings)
	{
		settings.PenaltyExtra = PenaltyExtra.None;

		if (settings.PenaltyTimeMs <= 0)
		{
			settings.PenaltyTimeMs = _fallbackPenaltyMs;
		}

		Ctx = new AthCtx(settings);
		Restart();
		TakeLevel();
		RacingApi.LevelLoaded += TakeLevel;
		RacingApi.PlayerSpawned += OnPlayerSpawned;
		RacingApi.CrossedFinishLine += OnCrossedFinishLine;
		RacingApi.Crashed += OnCrashed;
	}

	public HudSimulation Simulated { get; private set; }

	/// <summary>The made-up lobby the Level Summary shows, or null for singleplayer's.</summary>
	public LobbyLevelView Lobby { get; set; }

	/// <summary>The time left on the made-up clock, starting over from its start at zero.</summary>
	public int ClockMs => StartMs - (int)(_spentMs % StartMs);

	public AthCtx Ctx { get; }

	public bool IsDriving => GameStateObserver.IsRacing;

	private int StartMs => StartOf(Simulated);

	private int PenaltyMs => Ctx.PenaltyTimeInMilliseconds;

	/// <summary>Both simulations together. The clock can only warn of one thing, so a warning takes the place of the last.</summary>
	public static HudSimulation With(HudSimulation simulated, HudSimulation added)
	{
		if ((added & ClockWarnings) == 0)
		{
			return simulated | added;
		}

		return (simulated & ~ClockWarnings) | added;
	}

	public void Dispose()
	{
		RacingApi.LevelLoaded -= TakeLevel;
		RacingApi.PlayerSpawned -= OnPlayerSpawned;
		RacingApi.CrossedFinishLine -= OnCrossedFinishLine;
		RacingApi.Crashed -= OnCrashed;
	}

	public LevelItem Drawn(string levelUid)
	{
		return null;
	}

	public RunHudView Hud()
	{
		return RunHudView.Sample(Ctx, Simulated, ClockMs);
	}

	public NextLevelView Next()
	{
		return NextLevelView.From(this);
	}

	public void ReopenRecap()
	{
	}

	/// <summary>
	///     Simulates <paramref name="simulated" /> from now on. A new warning starts the clock at its mark; overtime
	///     and a medal taken sound right away, the warnings as the clock passes their mark.
	/// </summary>
	public void Simulate(HudSimulation simulated, HudSounds sounds)
	{
		HudSimulation added = simulated & ~Simulated;
		bool newClock = (simulated & ClockWarnings) != (Simulated & ClockWarnings);

		bool newMedals = (simulated & _medals) != (Simulated & _medals);

		Simulated = simulated;
		Announce(added, sounds);

		if (newMedals)
		{
			TakeLevel();
		}

		if (!newClock)
		{
			return;
		}

		Restart();
	}

	/// <summary>Respawns the way the game does, so the start lights count down with their beeps like on any attempt.</summary>
	public void SimulateStartLights()
	{
		GameMaster master = PlayerManager.Instance == null ? null : PlayerManager.Instance.currentMaster;

		if (master == null)
		{
			return;
		}

		master.RestartLevel();
	}

	public void SkipLevel()
	{
	}

	/// <summary>The level being driven, over a made-up run so far that is gone again once the summary has it.</summary>
	public LevelSummaryView Summary()
	{
		MakeUpRunSoFar();

		LevelSummaryView view = LevelSummaryView.From(Ctx, Plugin.Instance.Services.Gamemodes.CodeOf(Ctx.Settings));

		Ctx.Levels.Clear();

		return Lobby == null ? view : view.WithLobby(Lobby);
	}

	/// <summary>The clock runs on, unless it is on a break, and plays what it passes.</summary>
	public void Tick(HudSounds sounds)
	{
		if (Simulated.HasFlag(HudSimulation.Break))
		{
			return;
		}

		_spentMs += Time.unscaledDeltaTime * 1000d;

		int shown = ClockMs;
		int before = shown > _shownMs ? StartMs + 1 : _shownMs;

		_shownMs = shown;

		if (Simulated.HasFlag(HudSimulation.Overtime))
		{
			_heartbeat.Follow(TimeSpan.FromMilliseconds(shown), sounds);
			return;
		}

		Sound(sounds, before, shown);
	}

	public void TogglePause()
	{
	}

	private static void Announce(HudSimulation added, HudSounds sounds)
	{
		if (added.HasFlag(HudSimulation.Overtime))
		{
			sounds.Overtime();
		}

		if (added.HasFlag(HudSimulation.Snipe))
		{
			sounds.SnipeStart();
		}

		if (added.HasFlag(HudSimulation.GoldTaken))
		{
			sounds.Gold();
			RunMessage.MedalTaken(HuntMedal.Gold);
		}

		if (!added.HasFlag(HudSimulation.AuthorTaken))
		{
			return;
		}

		sounds.Author();
		RunMessage.MedalTaken(HuntMedal.Author);
	}

	/// <summary>The level ending as the author time, a gold, a free skip or a penalty skip, by turns.</summary>
	private static Level MadeUpLevel(LevelScriptableObject loaded, int turn)
	{
		Level level = new(loaded);

		switch (turn % 4)
		{
			case 0:
				level.PersonalBestTime = (float)(level.AuthorTime * 0.99d);
				break;

			case 1:
				level.PersonalBestTime = (float)((level.AuthorTime + level.GoldTime) * 0.5d);
				break;

			case 2:
				level.FreeSkipped = true;
				break;

			default:
				level.Skipped = true;
				break;
		}

		return level;
	}

	/// <summary>A crash, two finishes, one given up and the one being driven, so the Level Card has something to show.</summary>
	private static List<LevelAttempt> MakeUpAttempts(double authorTime)
	{
		return
		[
			new LevelAttempt { Number = 1, Seconds = authorTime * 0.4d, Checkpoints = 1, Crashed = true },
			new LevelAttempt { Number = 2, Seconds = authorTime * 1.2d, Time = (float)(authorTime * 1.2d) },
			new LevelAttempt { Number = 3, Seconds = authorTime * 1.02d, Time = (float)(authorTime * 1.02d) },
			new LevelAttempt { Number = 4, Seconds = authorTime * 0.2d },
			new LevelAttempt { Number = 5, Seconds = authorTime * 0.5d },
		];
	}

	private static bool Passed(int before, int shown, int mark)
	{
		return before > mark && shown <= mark;
	}

	/// <summary>The last minute's clockwork and the last ten seconds' beeps.</summary>
	private static void SoundCountdown(HudSounds sounds, int before, int shown)
	{
		int quarter = (int)Math.Ceiling(shown / 250d);

		if (quarter < (int)Math.Ceiling(before / 250d) && quarter > 0 && quarter <= AthCtx.ClockworkQuarters)
		{
			sounds.LastMinuteTick(quarter % 4 == 0, 1f - (float)quarter / AthCtx.ClockworkQuarters);
		}

		int second = (int)Math.Ceiling(shown / 1000d);

		if (second >= (int)Math.Ceiling(before / 1000d) || second <= 0 || second > _lastTenSecondsMs / 1000)
		{
			return;
		}

		sounds.LastTenSeconds();
	}

	/// <summary>The snipe window only beeps through its last ten seconds.</summary>
	private static void SoundSnipe(HudSounds sounds, int before, int shown)
	{
		int second = (int)Math.Ceiling(shown / 1000d);

		if (second >= (int)Math.Ceiling(before / 1000d) || second <= 0 || second > _lastTenSecondsMs / 1000)
		{
			return;
		}

		sounds.SnipeTick();
	}

	/// <summary>A time just inside the author time, between gold and author for gold, or none.</summary>
	private float BestFor(Level level)
	{
		if (Simulated.HasFlag(HudSimulation.AuthorTaken))
		{
			return (float)(level.AuthorTime * 0.99d);
		}

		if (!Simulated.HasFlag(HudSimulation.GoldTaken))
		{
			return -1f;
		}

		return (float)((level.AuthorTime + level.GoldTime) * 0.5d);
	}

	/// <summary>The level being driven, played as often as the summary stacks levels, each time ending another way.</summary>
	private void MakeUpRunSoFar()
	{
		LevelScriptableObject loaded = LevelApi.CurrentLevel;

		Ctx.Levels.Clear();

		if (loaded == null)
		{
			return;
		}

		for (int i = 0; i < _runSoFar; i++)
		{
			Ctx.Levels.Add(MadeUpLevel(loaded, i));
		}
	}

	private void OnCrashed(CrashReason reason)
	{
		Ctx.CurrentLevel?.PauseTiming();
	}

	private void OnCrossedFinishLine(float time)
	{
		Ctx.CurrentLevel?.PauseTiming();
	}

	/// <summary>Every spawn is a new attempt, which starts its clock anew.</summary>
	private void OnPlayerSpawned()
	{
		Ctx.CurrentLevel?.PauseTiming();
		Ctx.CurrentLevel?.ResumeTiming();
	}

	private void Restart()
	{
		_spentMs = 0d;
		_shownMs = StartMs + 1;
	}

	/// <summary>
	///     What a hunt's clock plays on the way from <paramref name="before" /> to <paramref name="shown" />: the
	///     warnings at their marks and the countdown.
	/// </summary>
	private void Sound(HudSounds sounds, int before, int shown)
	{
		if (Simulated.HasFlag(HudSimulation.Snipe))
		{
			SoundSnipe(sounds, before, shown);
			return;
		}

		if (Simulated.HasFlag(HudSimulation.HalfTime) && Passed(before, shown, _halfTimeMs))
		{
			sounds.HalfTime();
			RunMessage.HalfTime();
		}

		if (Passed(before, shown, 2 * PenaltyMs))
		{
			sounds.ClockLow();
			RunMessage.LowTime();
		}

		if (Passed(before, shown, PenaltyMs))
		{
			sounds.LastSkip();
			RunMessage.SkipEndsRun();
		}

		SoundCountdown(sounds, before, shown);
	}

	private int StartOf(HudSimulation simulated)
	{
		if (simulated.HasFlag(HudSimulation.Snipe))
		{
			return _snipeMs;
		}

		if (simulated.HasFlag(HudSimulation.Overtime))
		{
			return _overtimeMs;
		}

		if (simulated.HasFlag(HudSimulation.HalfTime))
		{
			return _halfTimeMs;
		}

		if (simulated.HasFlag(HudSimulation.LowTime))
		{
			return 2 * PenaltyMs;
		}

		if (simulated.HasFlag(HudSimulation.SkipEndsRun))
		{
			return PenaltyMs;
		}

		if (simulated.HasFlag(HudSimulation.LastMinute))
		{
			return _lastMinuteMs;
		}

		return simulated.HasFlag(HudSimulation.LastTenSeconds) ? _lastTenSecondsMs : _sampleClockMs;
	}

	/// <summary>
	///     The level being driven, fresh, with a best time for the medals simulated as taken. An attempt being driven
	///     carries on.
	/// </summary>
	private void TakeLevel()
	{
		LevelScriptableObject loaded = LevelApi.CurrentLevel;
		bool timing = Ctx.CurrentLevel?.IsTiming == true;

		Ctx.CurrentLevel = loaded == null ? null : new Level(loaded);

		if (Ctx.CurrentLevel == null)
		{
			return;
		}

		Ctx.CurrentLevel.PersonalBestTime = BestFor(Ctx.CurrentLevel);
		Ctx.CurrentLevel.CarryAttempts(MakeUpAttempts(Ctx.CurrentLevel.AuthorTime));

		if (!timing)
		{
			return;
		}

		Ctx.CurrentLevel.ResumeTiming();
	}
}
