using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.States.Ath.StateMachine;
using UnityEngine;
using ZeepkistClient;
using ZeepkistNetworking;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The level is being driven; the clock runs here and nowhere else. Which finish stops it until the next attempt
///     is the rules' <see cref="RunSettings.ClockStop" />: any crossing of the line, only one with every checkpoint, or none.
///     When the clock runs out mid-attempt the attempt goes into overtime: an author time still counts, anything
///     else ends the run.
/// </summary>
public class StateAthWaitingForFinish(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	private readonly Gremlin _gremlin = new(phase.Ath.Ctx);

	private readonly Heartbeat _heartbeat = new();

	/// <summary>The attempt is over at the finish without the target, and the clock runs on until the respawn.</summary>
	private bool _attemptOver;

	private double _gameStart;

	/// <summary>When the attempt began, in real seconds and in the game's own seconds, for the drift check.</summary>
	private double _realStart = -1d;

	/// <summary>The longest frame of the attempt, in real seconds. Only a frame over Unity's cap can slow the game.</summary>
	private float _worstFrame;

	public override void Enter()
	{
		BeginAttempt();

		if (!AthController.Ctx.IsPaused)
		{
			AthController.Ctx.CurrentLevel.ResumeTiming();
		}

		Update();
	}

	public override void Exit()
	{
		AthController.Ctx.CurrentLevel.PauseTiming();
		LogDrift();
	}

	public override void OnRoundEnded()
	{
		phase.Skip();
	}

	public override void OnCrossedFinishLine(float time)
	{
		LogFinishFrame();

		if (!GameStateObserver.AllCheckpointsPassed)
		{
			CrossedWithoutCheckpoints();
			return;
		}

		ZeepkistNetworkPlayer networkPlayer = ZeepkistNetwork.LocalPlayer;
		PlayerBase.Result currentResult = networkPlayer?.CurrentResult;
		Level currentLevel = AthController.Ctx.CurrentLevel;

		currentLevel.NoteFinish(time, GameStateObserver.WheelsLeft);

		if (currentResult == null)
		{
			Controller.TransitionTo(new StateAthWaitingForNextRun(phase));
			return;
		}

		Finish(time);
	}

	/// <summary>The attempt ends with this time and all that follows from it. Devmode ends one the same way, unknown to the game.</summary>
	public void Finish(float time)
	{
		AthController.Ctx.RecordFinish(time);
		AnnounceMedal(AthController.Ctx.LastRunNewMedal);

		if (AthController.Ctx.CurrentLevel.Status == LevelStatus.Target)
		{
			Controller.TransitionTo(new StateAthAuthorTaken(phase));
			return;
		}

		if (AthController.Ctx.Overtime)
		{
			phase.RunOut();
			return;
		}

		if (AthController.Ctx.Settings.ClockStop == FinishPause.Never)
		{
			_attemptOver = true;
			Logger.LogInfo("StateAthWaitingForFinish: Finished, and the rules keep the clock running until the respawn.");
			return;
		}

		Controller.TransitionTo(new StateAthWaitingForNextRun(phase));
	}

	public override void OnRoundStarted()
	{
		BeginAttempt();
		Update();
	}

	/// <summary>
	///     Before the new attempt is counted: a respawn in overtime gives up the last chance, one after the level's last
	///     attempt loses the level.
	/// </summary>
	public override void OnPlayerSpawned()
	{
		if (AthController.Ctx.Overtime)
		{
			phase.RunOut();
			return;
		}

		if (!AthController.Ctx.OnLastAttempt)
		{
			return;
		}

		Controller.TransitionTo(new StateAthLevelLost(phase));
	}

	public override void Update()
	{
		_worstFrame = Mathf.Max(_worstFrame, Time.unscaledDeltaTime);
		AthController.Ctx.CurrentLevel.TrackSplits(GameStateObserver.CurrentSplits);
		AthController.Ctx.CurrentLevel.TrackDriving(GameStateObserver.CurrentDriving, Time.deltaTime);
		AthController.Ctx.CurrentLevel.NoteCheckpoints(GameStateObserver.CheckpointCount);

		if (AthController.Ctx.Overtime)
		{
			EndIfTargetGone();
			_heartbeat.Follow(AthController.Ctx.OvertimeLeft, AthController.Services.Sounds);
			return;
		}

		if (AthController.Ctx.DuelLost)
		{
			AutoRespawn.Check(AthController.Ctx);
			return;
		}

		if (AthController.Ctx.IsTimeOver())
		{
			StartOvertime();
			return;
		}

		if (AthController.Ctx.LevelClock.IsUp && TargetGone())
		{
			Logger.LogInfo("StateAthWaitingForFinish: The level's time is up and its target out of reach.");
			Controller.TransitionTo(new StateAthLevelLost(phase));
			return;
		}

		WarnOfLevelTime();

		SoundCountdown();

		if (AthController.Ctx.CheckAndNotifyHalfTime())
		{
			AthController.Services.Sounds.HalfTime();
			RunMessage.HalfTime();
		}

		if (AthController.Ctx.CheckAndNotifyTimeAfterSkipRunningLow())
		{
			AthController.Services.Sounds.ClockLow();
			RunMessage.LowTime();
		}

		if (AthController.Ctx.CheckAndNotifyTimeRunningLow())
		{
			AthController.Services.Sounds.LastSkip();
			RunMessage.SkipEndsRun();
		}

		_gremlin.Check();
		AutoRespawn.Check(AthController.Ctx);
	}

	/// <summary>
	///     A finish with a checkpoint missed counts for nothing but ANY%, and stops the clock where the rules say
	///     so.
	/// </summary>
	private void CrossedWithoutCheckpoints()
	{
		AthController.Ctx.CurrentLevel.NoteInvalidFinish(GameStateObserver.CheckpointCount);

		if (AthController.Ctx.Settings.ClockStop != FinishPause.FinishLine)
		{
			_attemptOver = true;
			Logger.LogInfo(
				"StateAthWaitingForFinish: Finish crossed without every checkpoint, the level keeps running.");
			return;
		}

		Logger.LogInfo("StateAthWaitingForFinish: Finish crossed without every checkpoint, the clock stops until the "
		               + "respawn.");
		Controller.TransitionTo(new StateAthWaitingForNextRun(phase));
	}

	private static void AnnounceMedal(HuntMedal? medal)
	{
		if (medal == null)
		{
			return;
		}

		RunMessage.MedalTaken(medal.Value);
	}

	/// <summary>
	///     The last minute of the clock ticks like an analog clock, louder the less is left, and its last ten seconds beep.
	/// </summary>
	private void SoundCountdown()
	{
		if (AthController.Ctx.CheckAndNotifyCountdownTick())
		{
			AthController.Services.Sounds.LastTenSeconds();
		}

		int quarter = AthController.Ctx.CheckClockworkTick();

		if (quarter == 0)
		{
			return;
		}

		AthController.Services.Sounds.LastMinuteTick(quarter % 4 == 0, 1f - (float)quarter / AthCtx.ClockworkQuarters);
	}

	/// <summary>The level's own clock: a minute left, the last seconds, and that the attempt under way is the last one.</summary>
	private void WarnOfLevelTime()
	{
		LevelClock clock = AthController.Ctx.LevelClock;

		if (clock.CheckCountdown())
		{
			AthController.Services.Sounds.LastTenSeconds();
		}

		if (clock.CheckLow())
		{
			AthController.Services.Sounds.ClockLow();
			RunMessage.LevelTimeLow();
		}

		if (!clock.CheckUp())
		{
			return;
		}

		AthController.Services.Sounds.Overtime();
		RunMessage.LastAttempt();
	}

	private void StartOvertime()
	{
		if (!AthController.Ctx.Settings.Overtime)
		{
			Logger.LogInfo("StateAthWaitingForFinish: The clock ran out and the mode has no overtime, the run is over.");
			phase.RunOut();
			return;
		}

		if (TargetGone())
		{
			Logger.LogInfo("StateAthWaitingForFinish: The clock ran out past the author time, the run is over.");
			phase.RunOut();
			return;
		}

		AthController.Ctx.Overtime = true;
		AthController.Services.Snapshots.Keep(AthController);
		AthController.Services.Sounds.Overtime();
		Logger.LogInfo("StateAthWaitingForFinish: The clock ran out mid-attempt, overtime.");
	}

	/// <summary>Overtime is only worth driving while the author time can still be beaten.</summary>
	private void EndIfTargetGone()
	{
		if (!TargetGone())
		{
			return;
		}

		Logger.LogInfo("StateAthWaitingForFinish: The target is out of reach in overtime, the run is over.");
		phase.RunOut();
	}

	private bool TargetGone()
	{
		return _attemptOver || AthController.Ctx.CurrentLevel.MedalFor(GameStateObserver.RunTime) != LevelStatus.Target;
	}

	/// <summary>
	///     Seals the last attempt's splits into the level's reference before the game's split list
	///     starts belonging to the new attempt. The last finish time goes, since this attempt has none yet.
	/// </summary>
	private void BeginAttempt()
	{
		LogDrift();
		_realStart = Time.realtimeSinceStartupAsDouble;
		_gameStart = Time.timeAsDouble;
		_worstFrame = 0f;
		_attemptOver = false;

		AthController.Ctx.CurrentLevel.SealAttempt();
		AthController.Ctx.CurrentLevel.Attempt++;
		Logger.LogInfo($"StateAthWaitingForFinish: Attempt {AthController.Ctx.CurrentLevel.Attempt}.");
		AthController.Ctx.LastRunTime = -1;
		_gremlin.Arm();
		AnnounceFinalAttempt();
	}

	/// <summary>The last of several attempts begins. Where a level only ever gives one, there is nothing to warn of.</summary>
	private void AnnounceFinalAttempt()
	{
		int limit = AthController.Ctx.LevelRules.AttemptLimit;

		if (limit <= 1 || AthController.Ctx.CurrentLevel.Attempt != limit || AthController.Ctx.DuelLost)
		{
			return;
		}

		AthController.Services.Sounds.FinalAttempt();
		RunMessage.LastAttempt();
	}

	/// <summary>
	///     How far the game's clock fell behind the real one during the attempt that just ended. The run clock
	///     counts real time, so a drift here is time a slow machine loses that a fast one does not.
	/// </summary>
	private void LogDrift()
	{
		if (_realStart < 0d)
		{
			return;
		}

		double real = Time.realtimeSinceStartupAsDouble - _realStart;
		double game = Time.timeAsDouble - _gameStart;

		Logger.LogDebug($"StateAthWaitingForFinish: Drift on attempt {AthController.Ctx.CurrentLevel.Attempt}: "
		                + $"real {real:F3} s, game {game:F3} s, behind {real - game:F3} s, "
		                + $"worst frame {_worstFrame * 1000f:F0} ms, cap {Time.maximumDeltaTime * 1000f:F0} ms.");
		_realStart = -1d;
	}

	/// <summary>
	///     How long the game and other mods spent in this frame before ATH heard of the finish. A big number here is
	///     a hitch on the finish line that is not ATH's own.
	/// </summary>
	private static void LogFinishFrame()
	{
		double spent = Time.realtimeSinceStartupAsDouble - Time.unscaledTimeAsDouble;

		Logger.LogDebug($"StateAthWaitingForFinish: The finish frame was {spent * 1000d:F0} ms old when ATH got it.");
	}
}
