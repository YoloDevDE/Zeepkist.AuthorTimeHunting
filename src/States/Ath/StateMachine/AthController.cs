using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States.Ath.States;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;
using ZeepSDK.PhotoMode;
using ZeepSDK.Racing;
using Color = UnityEngine.Color;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.States.Ath.StateMachine;

/// <summary>
///     The run's state machine. Its frame loop lives in a <see cref="TickBehaviour" />; it subscribes
///     to the game's events once and forwards them, so states can never leak a handler.
/// </summary>
public class AthController : StateMachineBase, IHuntRun
{
	/// <summary>What the player reads as the run turns invalid, and for how many seconds.</summary>
	public const string InvalidNote = "Another level was added to the playlist - this hunt is invalid and earns no trophies";

	public const float InvalidNoteSeconds = 8f;

	/// <summary>How often the run is written to disk for a resume.</summary>
	private static readonly TimeSpan _keepInterval = TimeSpan.FromSeconds(5);

	private readonly ClockClicks _clicks;

	private TickBehaviour _behaviour;
	private bool _eventsSubscribed;
	private DateTime _keptAt;

	/// <summary><paramref name="resume" /> is the run left behind to carry on, or null for a fresh run.</summary>
	public AthController(ModServices services, Gamemode gamemode, RunSnapshot resume)
	{
		Services = services;
		Gamemode = gamemode;
		_clicks = new ClockClicks(services.Sounds);
		Ctx = resume == null ? new AthCtx(gamemode.CreateSettings().ForNewRun()) : new AthCtx(resume);
		KeepRealLevels(resume);
		Ctx.Cheated |= Developer.Developer.TestLevels;
		RuleCode = services.Gamemodes.CodeOf(Ctx.Settings);
		Logger.LogInfo($"AthController: A {gamemode.DisplayName} run with the rules {RuleCode}.");
		RandomLevels = services.CreateRandomLevelService(Ctx.Settings);

		if (resume != null)
		{
			PickUp(resume);
		}

		InitialState = new StateAthStarting(this);
		FinalState = new StateAthStopping(this);

		_behaviour = TickBehaviour.Create(nameof(AthController), TickWhileRunning);
	}

	public bool IsTimerRunning { get; private set; }

	/// <summary>The player left the run without ending it: it is kept for a resume instead of being saved.</summary>
	public bool Abandoned { get; set; }

	/// <summary>The player gave the run up for a new one: it is saved, but without a recap.</summary>
	public bool Restarted { get; set; }

	public Gamemode Gamemode { get; }

	/// <summary>The code of the run's rules, which stay the same until it ends.</summary>
	public string RuleCode { get; }

	public ModServices Services { get; }

	public RandomLevelService RandomLevels { get; }

	public override StateBase InitialState { get; }
	public override StateBase FinalState { get; }

	public bool IsBetweenAttempts =>
		Ctx.CurrentLevel != null && CurrentLeafState is StateAthWaitingForNextRun or StateAthAuthorTaken;

	/// <summary>Whether the level's last attempt is being driven. A break would end in a respawn and lose the level.</summary>
	public bool IsDrivingLastAttempt => CurrentLeafState is StateAthWaitingForFinish && Ctx.OnLastAttempt;

	public AthCtx Ctx { get; }

	/// <summary>
	///     Whether the run drives the level on screen: an attempt counts, or a taken level is driven on by choice.
	///     Between levels, and on a level Autoskip is already leaving, nothing is.
	/// </summary>
	public bool IsDriving =>
		CurrentLeafState switch
		{
			StateAthWaitingForFirstRun or StateAthWaitingForFinish or StateAthWaitingForNextRun => true,
			StateAthAuthorTaken taken => !taken.MovingOn,
			_ => false,
		};

	private AthState Current => CurrentState as AthState;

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

	/// <summary>
	///     The next level under the rules its cards give it. Where no level fits them, one under the hunt's own rules is
	///     better than none. A duel's levels come in the order its players share, whatever the cards.
	/// </summary>
	public async Task<OnlineZeeplevel> DrawNextLevelAsync()
	{
		if (Ctx.Settings.Duel)
		{
			return await RandomLevels.DrawRandomLevelAsync();
		}

		RunSettings rules = Ctx.NextRules;

		RandomLevels.Follow(rules);

		try
		{
			return await RandomLevels.DrawRandomLevelAsync();
		}
		catch (Exception ex) when (!rules.DrawsLike(Ctx.Settings))
		{
			Logger.LogWarning($"AthController: No level fits the cards, drawing any the hunt allows: {ex.Message}");
			RandomLevels.Follow(Ctx.Settings);

			return await RandomLevels.DrawRandomLevelAsync();
		}
	}

	public LevelItem Drawn(string levelUid)
	{
		return RandomLevels.Drawn(levelUid);
	}

	/// <summary>The attempt being driven is the last one: it ends the hunt as in overtime. Without one, the hunt ends now.</summary>
	public void EndAfterAttempt()
	{
		if (CurrentLeafState is not StateAthWaitingForFinish)
		{
			EndEarly();
			return;
		}

		Ctx.Overtime = true;
	}

	/// <summary>Ends the hunt at once while a level is played, else before the next one, and shows its recap.</summary>
	public void EndEarly()
	{
		Ctx.EndedEarly = true;

		if (CurrentState is not StateAthPlayingLevel playing)
		{
			return;
		}

		playing.Phase.RunOut();
	}

	public RunHudView Hud()
	{
		return RunHudView.From(this);
	}

	/// <summary>
	///     Whether the run has nothing left to play: the clock is up, the targets or levels it ends after are in, or
	///     the playlist is through. A hunt that draws levels never runs out, it just draws another one.
	/// </summary>
	public bool IsRunOut()
	{
		if (Ctx.IsTimeOver() || Ctx.HasReachedEnd)
		{
			return true;
		}

		if (Ctx.Settings.RandomPlaylist || Ctx.Settings.DrawsAfterPlaylist)
		{
			return false;
		}

		List<OnlineZeeplevel> playlist = ZeepkistNetwork.CurrentLobby.Playlist;

		return Ctx.Settings.PlaylistEnd switch
		{
			PlaylistEnd.StartOver => false,
			PlaylistEnd.Missed => playlist.All(level => Ctx.HasTaken(level.UID)),
			_ => Ctx.Levels.Count >= playlist.Count,
		};
	}

	/// <summary>
	///     The duel is lost, but the player keeps the level they are driving. False when there is none to keep: its target is
	///     taken, or the hunt is between two levels.
	/// </summary>
	public bool KeepLevel()
	{
		if (CurrentLeafState is not (StateAthWaitingForFirstRun or StateAthWaitingForFinish or StateAthWaitingForNextRun))
		{
			return false;
		}

		ResumeRun();
		Ctx.Overtime = false;
		Ctx.DuelLost = true;
		Services.Sounds.Overtime();

		return true;
	}

	public NextLevelView Next()
	{
		return IsRunOut() ? NextLevelView.Recap() : NextLevelView.From(this);
	}

	/// <summary>
	///     Stops the clock and opens the game's pause menu over the level's picture, with the game held in photo mode
	///     behind it so the level cannot be driven or finished during the break.
	/// </summary>
	public void PauseRun()
	{
		if (Ctx.IsPaused)
		{
			return;
		}

		if (!Ctx.LevelRules.PauseAllowed)
		{
			RunMessage.Show("No Pause Allowed", Color.Style.Status.Negative);
			return;
		}

		if (IsDrivingLastAttempt)
		{
			RunMessage.Show("Final Attempt: No Pause", Color.Style.Status.Negative);
			return;
		}

		Ctx.StartBreak();
		Ctx.CurrentLevel?.PauseTiming();
		Services.RunOverlay.Visible = false;
		Services.HudElements.Visible = false;
		Services.Menu.Visible = false;
		Services.PhotoLock.Hold();
		RunHudView.Clear();
		Logger.LogInfo("AthStateMachine: Run paused.");
		Services.Break.Show(this);
	}

	/// <summary>The player asks for the recap, so it comes up in a duel too, before the opponent's is there.</summary>
	public void ReopenRecap()
	{
		if (Services.Recap.Visible && !Services.Recap.ShowsPast)
		{
			return;
		}

		Services.Recap.Show(this, Report(), !Ctx.RecapShown);
		Ctx.RecapShown = true;
	}

	/// <summary>Ends the break. Leaving photo mode restarts the level, so the run goes on with a fresh attempt.</summary>
	public void ResumeRun()
	{
		if (!Ctx.IsPaused)
		{
			return;
		}

		Ctx.EndBreak();
		Services.Break.Hide();
		Services.PauseMenu.Close();
		Services.Backdrop.Hide();
		RunHudView.Clear();
		Services.PhotoLock.Release();
		Services.RunOverlay.Visible = true;
		Services.HudElements.Visible = true;

		if (CurrentLeafState is StateAthWaitingForFinish)
		{
			Ctx.CurrentLevel?.ResumeTiming();
		}

		Logger.LogInfo("AthStateMachine: Run resumed.");
	}

	/// <summary>
	///     Puts the recap up over the race. Only the first time animates; while it is up, this leaves it as it is,
	///     so a respawn does not start it over. In a duel it waits for the opponent's.
	/// </summary>
	public void ShowRecap()
	{
		if (Services.Duel.HoldsRecap)
		{
			return;
		}

		if (Services.Recap.Visible && !Services.Recap.ShowsPast)
		{
			return;
		}

		Services.Recap.Show(this, Report(), !Ctx.RecapShown);
		Ctx.RecapShown = true;
	}

	/// <summary>A hunt with cards deals them before it leaves the level.</summary>
	public async void SkipLevel()
	{
		if (Ctx.Settings.DealsCards && CurrentState is StateAthPlayingLevel { Phase: AthPlayingController playing })
		{
			playing.LeaveLevel();
			return;
		}

		try
		{
			await Services.Playlist.SkipLevel();
		}
		catch (Exception ex)
		{
			Logger.LogError($"AthController: Could not skip the level: {ex.Message}");
			RunMessage.Show("Skip Failed", Color.Style.Status.Bad);
		}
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

	public LevelSummaryView Summary()
	{
		return LevelSummaryView.From(Ctx, RuleCode);
	}

	/// <summary>A break while the run is on, back to the race during one. In a duel the opponent has to agree to a break.</summary>
	public void TogglePause()
	{
		if (Ctx.IsPaused)
		{
			ResumeRun();
			return;
		}

		if (Services.Duel.Controls.MustAsk(DuelAsk.Pause))
		{
			return;
		}

		PauseRun();
	}

	/// <summary>Devmode's test levels start turned on, but a real hunt goes on without them, or the history would lose it.</summary>
	private static void KeepRealLevels(RunSnapshot resume)
	{
		if (resume == null || resume.Cheated)
		{
			return;
		}

		Developer.Developer.TestLevels = false;
	}

	/// <summary>Writes the run to disk every few seconds, so even a crash leaves little of it behind.</summary>
	private void KeepForResume()
	{
		if (Ctx.IsOver || DateTime.Now - _keptAt < _keepInterval)
		{
			return;
		}

		_keptAt = DateTime.Now;
		Services.Snapshots.Keep(this);
	}

	private void OnCatHit()
	{
		Ctx.CurrentLevel?.RegisterCatHit();
	}

	private void OnCrashed(CrashReason reason)
	{
		Ctx.CurrentLevel?.RegisterCrash();
	}

	private void OnCrossedFinishLine(float time)
	{
		Current?.OnCrossedFinishLine(time);
	}

	/// <summary>Another mod put a level between the drawn ones: the run goes on, but it is invalid. Devmode may add levels.</summary>
	private void OnForeignLevelFound(OnlineZeeplevel level)
	{
		if (Ctx.Invalid || Ctx.IsOver || !Ctx.DrawsLevels || Developer.Developer.On)
		{
			return;
		}

		Ctx.Invalid = true;
		Logger.LogWarning($"AthController: '{level.Name}' (UID {level.UID}) is none of ATH's levels, the run is invalid.");
		FrogNotification.Error(InvalidNote, InvalidNoteSeconds);
	}

	private void OnLevelLoaded()
	{
		Current?.OnLevelLoaded();
	}

	private void OnPhotoModeEntered()
	{
		Ctx?.EnterPhotoMode();
		Current?.OnPhotoModeEntered();
	}

	private void OnPhotoModeExited()
	{
		Ctx?.ExitPhotoMode();
	}

	private void OnPlayerSpawned()
	{
		Current?.OnPlayerSpawned();
	}

	private void OnRoundEnded()
	{
		Current?.OnRoundEnded();
	}

	private void OnRoundStarted()
	{
		Current?.OnRoundStarted();
	}

	private void OnWheelBroken()
	{
		Ctx.CurrentLevel?.RegisterWheelLost();
	}

	/// <summary>A resumed run draws none of the levels it has already had, and says where it picks up.</summary>
	private void PickUp(RunSnapshot saved)
	{
		RandomLevels.Exclude(saved.Levels.Select(level => level.Uid));

		LevelSnapshot unfinished = saved.Unfinished;

		if (unfinished == null)
		{
			Logger.LogInfo($"AthController: Resuming after {saved.Levels.Count} levels, on a new one.");
			return;
		}

		RandomLevels.Exclude([unfinished.Uid]);
		Logger.LogInfo(
			$"AthController: Resuming after {saved.Levels.Count} levels, on '{unfinished.Name}' " +
			$"(UID {unfinished.Uid}, workshop {unfinished.WorkshopId})."
		);
	}

	private RunReportView Report()
	{
		return RunReportView.From(Ctx, RunArchive.PlayerName())
			.WithEnding(Ctx.IsTimeOver())
			.WithRules(Gamemode?.DisplayName, RuleCode, Services.Gamemodes.Recognize(Ctx.Settings) != null, Ctx.Settings);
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
		GameCats.Hit += OnCatHit;
		PhotoModeApi.PhotoModeEntered += OnPhotoModeEntered;
		PhotoModeApi.PhotoModeExited += OnPhotoModeExited;
		Services.Playlist.ForeignLevelFound += OnForeignLevelFound;

		_eventsSubscribed = true;
	}

	private void TickWhileRunning()
	{
		if (!IsTimerRunning)
		{
			return;
		}

		Update();
		_clicks.Tick(!Ctx.IsPaused && Ctx.CurrentLevel?.IsTiming == true, Ctx.IsPaused);
		KeepForResume();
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
		GameCats.Hit -= OnCatHit;
		PhotoModeApi.PhotoModeEntered -= OnPhotoModeEntered;
		PhotoModeApi.PhotoModeExited -= OnPhotoModeExited;
		Services.Playlist.ForeignLevelFound -= OnForeignLevelFound;

		_eventsSubscribed = false;
	}
}
