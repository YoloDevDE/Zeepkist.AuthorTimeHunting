using System;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.States;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using ZeepSDK.PhotoMode;
using ZeepSDK.Racing;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.States.Ath.StateMachine;

/// <summary>
///     The run's state machine. Its frame loop lives in a <see cref="TickBehaviour" />; it subscribes
///     to the game's events once and forwards them, so states can never leak a handler.
/// </summary>
public class AthController : StateMachineBase
{
	private TickBehaviour _behaviour;
	private bool _eventsSubscribed;

	/// <summary>The ATH Quick Menu stopped the clock when it opened, so closing it starts it again.</summary>
	private bool _quickMenuStoppedClock;

	public AthController(ModServices services, IGamemode gamemode)
	{
		Services = services;
		Gamemode = gamemode;
		Ctx = new AthCtx(gamemode.CreateSettings());
		RandomLevels = services.CreateRandomLevelService();
		InitialState = new StateAthStarting(this);
		FinalState = new StateAthStopping(this);

		_behaviour = TickBehaviour.Create(nameof(AthController), TickWhileRunning);
	}

	public AthCtx Ctx { get; }

	public bool IsTimerRunning { get; private set; }

	public IGamemode Gamemode { get; }

	public ModServices Services { get; }

	public RandomLevelService RandomLevels { get; }

	public RespawnHold RespawnHold { get; } = new();

	public override StateBase InitialState { get; }
	public override StateBase FinalState { get; }

	public bool IsBetweenAttempts =>
		Ctx.CurrentLevel != null && CurrentLeafState is StateAthWaitingForNextRun or StateAthAuthorTaken;

	/// <summary>Whether a held respawn opens the ATH Quick Menu: racing one of the hunt's levels, no break, run not over.</summary>
	public bool CanSkipOnHold =>
		Ctx.CurrentLevel != null && !Ctx.IsPaused && !Ctx.IsOver && GameStateObserver.IsRacing;

	private AthState Current => CurrentState as AthState;

	/// <summary>
	///     Stops the clock and puts the Break Screen up, with the game held in photo mode behind it so the level
	///     cannot be driven or finished during the break.
	/// </summary>
	public void PauseRun()
	{
		if (Ctx.IsPaused)
		{
			return;
		}

		Ctx.IsPaused = true;
		Ctx.CurrentLevel?.PauseTiming();
		Services.RunOverlay.Visible = false;
		Services.LevelCard.Visible = false;
		Services.PhotoLock.Hold();
		Services.Break.Show(this);
		Logger.LogInfo("AthStateMachine: Run paused.");
	}

	/// <summary>Ends the break. Leaving photo mode restarts the level, so the run goes on with a fresh attempt.</summary>
	public void ResumeRun()
	{
		if (!Ctx.IsPaused)
		{
			return;
		}

		Ctx.IsPaused = false;
		Services.Break.Hide();
		Services.PhotoLock.Release();
		Services.RunOverlay.Visible = true;
		Services.LevelCard.Visible = true;

		if (CurrentLeafState is StateAthWaitingForFinish)
		{
			Ctx.CurrentLevel?.ResumeTiming();
		}

		Logger.LogInfo("AthStateMachine: Run resumed.");
	}

	/// <summary>The ATH Quick Menu closed without doing anything: the level goes on.</summary>
	public void CloseQuickMenu()
	{
		RestartClockAfterQuickMenu();
	}

	/// <summary>
	///     Skip from the ATH Quick Menu, at the Skip button's price. The hold that opened the menu is handed back,
	///     unless the clock was not running then.
	/// </summary>
	public async void SkipFromQuickMenu()
	{
		if (_quickMenuStoppedClock)
		{
			Ctx.CurrentLevel.Refund(TimeSpan.FromSeconds(RespawnHold.HoldSeconds));
		}

		try
		{
			await Services.Playlist.SkipLevel();
		}
		catch (Exception ex)
		{
			Logger.LogError($"AthController: The Quick Menu could not skip the level: {ex.Message}");
			FrogNotification.Error("The skip did not go through");
			RestartClockAfterQuickMenu();
		}
	}

	/// <summary>Puts the end-of-run report up, with this run at the top of the history.</summary>
	public void ShowRecap()
	{
		Services.Results.Show(RunReportView.From(Ctx, RunArchive.PlayerName(), Services.History.Records));
	}

	public void StartTimer()
	{
		if (IsTimerRunning)
		{
			return;
		}

		SubscribeEvents();
		IsTimerRunning = true;
	}

	public void StopTimer()
	{
		if (!IsTimerRunning)
		{
			return;
		}

		UnsubscribeEvents();
		IsTimerRunning = false;
	}

	public void Dispose()
	{
		ResumeRun();
		StopTimer();

		if (_behaviour == null)
		{
			return;
		}

		Object.Destroy(_behaviour.gameObject);
		_behaviour = null;
	}

	private void TickWhileRunning()
	{
		if (!IsTimerRunning)
		{
			return;
		}

		if (RespawnHold.Tick())
		{
			OpenQuickMenu();
		}

		if (RespawnHold.LetGo)
		{
			Services.QuickMenu.LetGo();
		}

		if (RespawnHold.Tapped && !Ctx.IsPaused && !Services.ControllerOwned)
		{
			Current?.OnRespawnTapped();
		}

		Update();
	}

	/// <summary>
	///     Respawn held long enough: the ATH Quick Menu opens and the clock stops while it is up. In overtime it
	///     keeps running - there is no time left to hand back. Held after an author time, the level stays to drive on.
	///     Not over another ATH screen that has the controller.
	/// </summary>
	private void OpenQuickMenu()
	{
		if (!CanSkipOnHold || Services.ControllerOwned)
		{
			return;
		}

		(CurrentLeafState as StateAthAuthorTaken)?.Stay();

		_quickMenuStoppedClock = !Ctx.Overtime && Ctx.CurrentLevel.IsTiming;

		if (_quickMenuStoppedClock)
		{
			Ctx.CurrentLevel.PauseTiming();
		}

		Services.QuickMenu.Open(this);
	}

	/// <summary>The clock as it was before the Quick Menu opened: running again if the level is still being driven.</summary>
	private void RestartClockAfterQuickMenu()
	{
		if (!_quickMenuStoppedClock)
		{
			return;
		}

		_quickMenuStoppedClock = false;

		if (Ctx.IsPaused || CurrentLeafState is not StateAthWaitingForFinish)
		{
			return;
		}

		Ctx.CurrentLevel?.ResumeTiming();
	}

	private void OnRoundStarted()
	{
		Current?.OnRoundStarted();
	}

	private void OnRoundEnded()
	{
		Current?.OnRoundEnded();
	}

	private void OnPlayerSpawned()
	{
		Current?.OnPlayerSpawned();
	}

	private void OnCrossedFinishLine(float time)
	{
		Current?.OnCrossedFinishLine(time);
	}

	private void OnLevelLoaded()
	{
		Current?.OnLevelLoaded();
	}

	private void OnPhotoModeEntered()
	{
		Current?.OnPhotoModeEntered();
	}

	private void OnCrashed(CrashReason reason)
	{
		Ctx.CurrentLevel?.RegisterCrash();
	}

	private void OnWheelBroken()
	{
		Ctx.CurrentLevel?.RegisterWheelLost();
	}

	private void SubscribeEvents()
	{
		if (_eventsSubscribed)
		{
			return;
		}

		RacingApi.RoundStarted += OnRoundStarted;
		RacingApi.RoundEnded += OnRoundEnded;
		RacingApi.PlayerSpawned += OnPlayerSpawned;
		RacingApi.CrossedFinishLine += OnCrossedFinishLine;
		RacingApi.LevelLoaded += OnLevelLoaded;
		RacingApi.Crashed += OnCrashed;
		RacingApi.WheelBroken += OnWheelBroken;
		PhotoModeApi.PhotoModeEntered += OnPhotoModeEntered;

		_eventsSubscribed = true;
	}

	private void UnsubscribeEvents()
	{
		if (!_eventsSubscribed)
		{
			return;
		}

		RacingApi.RoundStarted -= OnRoundStarted;
		RacingApi.RoundEnded -= OnRoundEnded;
		RacingApi.PlayerSpawned -= OnPlayerSpawned;
		RacingApi.CrossedFinishLine -= OnCrossedFinishLine;
		RacingApi.LevelLoaded -= OnLevelLoaded;
		RacingApi.Crashed -= OnCrashed;
		RacingApi.WheelBroken -= OnWheelBroken;
		PhotoModeApi.PhotoModeEntered -= OnPhotoModeEntered;

		_eventsSubscribed = false;
	}
}
