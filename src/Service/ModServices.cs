using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Developer;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using ZeepSDK.Controls;
using ZeepSDK.Storage;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The mod's composition root: session-scoped services, built once in Plugin.Awake.
///     Run-scoped state does not belong here.
/// </summary>
public class ModServices
{
	/// <summary>How often the next hunt's first level is tried. Right after the game starts, Steam may not answer yet.</summary>
	private const int _downloadTries = 5;

	private const int _retryMilliseconds = 5000;

	/// <summary>While an ATH screen has the controller, the game's own hotkeys do nothing.</summary>
	private readonly IDisposable _defaultOff;

	/// <summary>While an ATH screen has the controller, the stick does not steer the soapbox.</summary>
	private readonly IDisposable _gameplayOff;

	/// <summary>While an ATH screen has the controller, its buttons are read - even mid-race, where the game turns them off.</summary>
	private readonly IDisposable _menuOn;

	/// <summary>While an ATH screen has the controller, the online buttons - chat and leaderboard - do nothing.</summary>
	private readonly IDisposable _onlineOff;

	/// <summary>While an ATH screen has the controller, the spectator camera stays where it is.</summary>
	private readonly IDisposable _spectateOff;

	private RandomLevelService _preparedLevels;

	public ModServices()
	{
		Playlist = new PlaylistService(WorkshopDownloads, ServerReplies);
		Medals = new MedalArt(WorldRecordMedal);
		RaceTime = new RaceTimeDisplay(Sounds, WorldRecordMedal);
		Toolbar = new AthToolbar(this);
		Health = new HealthService(GraphQL);
		RunOverlay = new RunOverlay(Medals);
		LevelCard = new LevelCard.LevelCard(Medals);
		Results = new ResultsScreen(Medals, false);
		LevelSummary = new LevelSummaryOverlay(Medals, Sounds);
		Recap = new RecapOverlay(Medals, Sounds);
		Loading = new LoadingOverlay(Thumbnail, MenuBackground, Medals, PauseMenuPicture);
		Recovery = new RecoveryOverlay(MenuBackground);
		Menu = new AthMenu(MenuBackground, MenuPattern, Results);
		Watch = new CommunityWatch(GameState);
		Finishes = new FinishWatch(Watch);
		CommunityOverlay = new CommunityOverlay(Watch, Finishes, Medals);
		LoadingBackdrop = new LoadingBackdrop(MenuBackground);
		Overhaul = new OverhaulWindow(Thumbnail);
		FrameCost = new FrameCost([
			QuickEditPicker, HuntHotkeys, RunOverlay, LevelCard, CommunityOverlay, AdjustUi, HudSimulate, QuickEdit, LevelSummary,
			Recap,
			Break, PauseRules, Menu,
			Loading, Recovery, ResumePrompt, LeavePrompt, LobbySetup, Overhaul, DevOverlay, TrophyDebug
		]);
		CommunityRun = new CommunityRun(this);
		Trophies = new TrophyCabinet(StorageApi.CreateModStorage(Plugin.Instance), History);
		_gameplayOff = ControlsApi.GameplayInputOverride.Override(false, () => ControllerOwned);
		_menuOn = ControlsApi.MenuInputOverride.Override(true, () => ControllerOwned);
		_onlineOff = ControlsApi.OnlineInputOverride.Override(false, () => ControllerOwned);
		_spectateOff = ControlsApi.SpectateInputOverride.Override(false, () => ControllerOwned);
		_defaultOff = ControlsApi.DefaultInputOverride.Override(false, () => ControllerOwned);
	}

	public AthToolbar Toolbar { get; }

	/// <summary>The welcome to 3.0, on its first start.</summary>
	public OverhaulWindow Overhaul { get; }

	/// <summary>The debug numbers Devmode shows in the top left corner.</summary>
	public DevOverlay DevOverlay { get; } = new();

	/// <summary>The numbers behind one trophy, for Devmode.</summary>
	public TrophyDebugWindow TrophyDebug { get; } = new();

	public GamemodeRegistry Gamemodes { get; } = new();

	/// <summary>What the lobby's Community Medal Hunt says on its server message, read for the HUD.</summary>
	public CommunityWatch Watch { get; }

	/// <summary>Who in that hunt is past the finish.</summary>
	public FinishWatch Finishes { get; }

	public CommunityOverlay CommunityOverlay { get; }

	/// <summary>The local player's part in a Community Medal Hunt, for the race timer, the summaries and their sounds.</summary>
	public CommunityRun CommunityRun { get; }

	public LocalLevelCacheService LocalLevelCache { get; } = new();
	public GraphQLService GraphQL { get; } = new();

	public HealthService Health { get; }

	public WorkshopDownloadService WorkshopDownloads { get; } = new();

	public PlaylistService Playlist { get; }

	public ServerReplyFilter ServerReplies { get; } = new();

	public GameStateObserver GameState { get; } = new();

	public TraceService Trace { get; } = new();

	public AthMenu Menu { get; }

	/// <summary>The popup that offers the run left behind.</summary>
	public ResumePrompt ResumePrompt { get; } = new();

	/// <summary>The question before the game's own Quit leaves a hunt.</summary>
	public LeavePrompt LeavePrompt { get; } = new();

	/// <summary>The HUD Editor: the HUD settings beside a made-up hunt.</summary>
	public AdjustUiWindow AdjustUi { get; } = new();

	/// <summary>The Simulate window beside the HUD Editor.</summary>
	public HudSimulateWindow HudSimulate { get; } = new();

	/// <summary>One HUD window's settings, opened by the Edit button on it.</summary>
	public QuickEditWindow QuickEdit { get; } = new();

	/// <summary>Picks the HUD window Quick Edit sets up, before any HUD window takes the click.</summary>
	public QuickEditPicker QuickEditPicker { get; } = new();

	/// <summary>The host's window while a Community Medal Hunt's lobby is set up.</summary>
	public LobbySetupPanel LobbySetup { get; } = new();

	/// <summary>The teams of the multiplayer hunt the player hosts.</summary>
	public TeamRoster Roster { get; } = new();

	/// <summary>The singleplayer run being hunted, or null. A Community Hunt is never one.</summary>
	public AthController SoloRun { get; private set; }

	/// <summary>The hunt's own hotkeys, for its buttons and for Autoskip and Autorespawn.</summary>
	public HuntHotkeys HuntHotkeys { get; } = new();

	public RunOverlay RunOverlay { get; }

	public LevelCard.LevelCard LevelCard { get; }

	/// <summary>The drawers above in their timers, as ZeepSDK gets them, and what a frame costs.</summary>
	public FrameCost FrameCost { get; }

	public LevelSummaryOverlay LevelSummary { get; }

	/// <summary>The recap over the race once a run is over. <see cref="Results" /> is its full version in the menu.</summary>
	public RecapOverlay Recap { get; }

	/// <summary>What a paused run shows instead of the race.</summary>
	public BreakScreen Break { get; } = new();

	/// <summary>The run's actions in the game's own pause menu.</summary>
	public PauseMenuButtons PauseMenu { get; } = new();

	/// <summary>The hunt's rules and code under them.</summary>
	public PauseMenuRules PauseRules { get; } = new();

	/// <summary>"Grind This Level" in the game's race results.</summary>
	public StayButton Stay { get; } = new();

	/// <summary>Keeps the game's playlist menu out of a random hunt.</summary>
	public PlaylistLock PlaylistLock { get; } = new();

	/// <summary>Holds the game's replay save back while a level is being hunted.</summary>
	public ReplaySaveDeferral ReplaySaves { get; } = new();

	/// <summary>
	///     Whether an ATH screen has the controller: the stick and buttons drive it, not the soapbox, and the game's
	///     own menus stay out of the way.
	/// </summary>
	public bool ControllerOwned => KeepsPauseMenuShut || BreakShown;

	/// <summary>
	///     Whether an ATH screen keeps the game's pause menu shut. The Break Screen lets it open over it, and the Start
	///     Window lets go while Adjust UI takes its place.
	/// </summary>
	public bool KeepsPauseMenuShut =>
		Menu.Visible || LeavePrompt.OwnsController || StartWindowShown || Recap.Visible
		|| Overhaul.Visible;

	private bool StartWindowShown => Loading.Visible && !AdjustUi.Visible;

	/// <summary>The Break Screen, while none of the game's menus is open over it.</summary>
	public bool BreakShown => Break.Visible && !GameStateObserver.IsGamePaused;

	/// <summary>The level's picture behind the game's menus during a break.</summary>
	public BreakBackdrop Backdrop { get; } = new();

	/// <summary>Keeps the game in photo mode behind the Break Screen.</summary>
	public PhotoModeLock PhotoLock { get; } = new();

	/// <summary>Everything the mod says out loud, shared by the race timer and the run's states.</summary>
	public HudSounds Sounds { get; } = new();

	public RaceTimeDisplay RaceTime { get; }

	public ResultsScreen Results { get; }

	public LoadingOverlay Loading { get; }

	/// <summary>The cover over a wrong level while a replacement is drawn.</summary>
	public RecoveryOverlay Recovery { get; }

	/// <summary>The mod's picture on the game's loading screen while a hunt starts or runs.</summary>
	public LoadingBackdrop LoadingBackdrop { get; }

	/// <summary>The mod's logo, shared by the Start Window and the run bar.</summary>
	public AthImage Thumbnail { get; } = new("AuthorTimeHunting.Thumbnail.png");

	/// <summary>What the menu, the start of a hunt and the loading screen put behind themselves.</summary>
	public AthImage MenuBackground { get; } = new("AuthorTimeHunting.MenuBackground.jpg");

	/// <summary>The hex grid tile the menu repeats over its backdrop.</summary>
	public AthImage MenuPattern { get; } = new("AuthorTimeHunting.MenuPattern.png");

	/// <summary>The game's secret medal, which the world record wears.</summary>
	public AthImage WorldRecordMedal { get; } = new("AuthorTimeHunting.WorldRecordMedal.png");

	/// <summary>The screenshot of the pause menu in the tutorial. Without the file, its page has only text.</summary>
	public AthImage PauseMenuPicture { get; } = new("AuthorTimeHunting.PauseMenu.png");

	/// <summary>Akane's medal in cherry red, which the Survival card wears.</summary>
	public AthImage SurvivalMedal { get; } = new("AuthorTimeHunting.SurvivalMedal.png");

	/// <summary>The game's medals, copied once and shared by everything that draws one.</summary>
	public MedalArt Medals { get; }

	/// <summary>The player's Steam profile picture, which the menu's player bar wears.</summary>
	public SteamAvatar Avatar { get; } = new();

	/// <summary>The controller buttons and keys the menu's hint bar shows.</summary>
	public PromptArt Prompts { get; } = new();

	public LobbySilence Silence { get; } = new();

	public PlayMenuButton PlayMenu { get; } = new();

	public MatchHistoryService History { get; } = new(StorageApi.CreateModStorage(Plugin.Instance));

	/// <summary>Every trophy earned on this machine, counted, for the trophy collection.</summary>
	public TrophyCabinet Trophies { get; }

	/// <summary>The run left behind by a quit or a lost connection, kept for a resume.</summary>
	public RunSnapshotService Snapshots { get; } = new(StorageApi.CreateModStorage(Plugin.Instance));

	/// <summary>
	///     Whether a run waits to be resumed or stopped. Not while a hunt is on or its Start Window is up: a running one
	///     keeps its own snapshot, and one joined in multiplayer has nothing to do with it.
	/// </summary>
	public bool HasUnfinishedRun => Snapshots.Saved != null && RunOverlay.ActiveRun == null && !Loading.Visible;

	public GamemodeLibrary SavedGamemodes { get; } = new(StorageApi.CreateModStorage(Plugin.Instance));

	/// <summary>Gives the controller back to the game for good, when ATH is turned off.</summary>
	public void ReleaseController()
	{
		_gameplayOff.Dispose();
		_menuOn.Dispose();
		_onlineOff.Dispose();
		_spectateOff.Dispose();
		_defaultOff.Dispose();
	}

	public void PublishRun(AthController run)
	{
		SoloRun = run;
		ShowHunt(run);
		Stay.ActiveRun = run;
		Results.ActiveRun = run;
		Loading.ActiveRun = run;
	}

	/// <summary>Puts a hunt on the Hunt Bar, the Level Card, the pause menu and the race timer, or takes it off.</summary>
	public void ShowHunt(IHuntRun run)
	{
		RunHudView.Clear();

		RunOverlay.ActiveRun = run;
		LevelCard.ActiveRun = run;
		PauseMenu.ActiveRun = run;
		RaceTime.ActiveRun = run;
	}

	/// <summary>
	///     Closes the windows a player opened before a loading screen. The run's overlays stay,
	///     because nothing switches them back on.
	/// </summary>
	public void CloseMenus()
	{
		Menu.Visible = false;
		ResumePrompt.Hide();
		Results.Close();

		if (!Recap.ShowsPast)
		{
			return;
		}

		Recap.Close();
	}

	/// <summary>
	///     The level pool for a new hunt: for a random hunt on any level, the one prepared ahead, whose first level is
	///     already downloaded, and a fresh one is prepared for the hunt after it. Other pools, repeats, a hunt for
	///     records and one on a fixed playlist start cold.
	/// </summary>
	public RandomLevelService CreateRandomLevelService(RunSettings settings)
	{
		bool prepared = settings.RandomPlaylist && settings.Pool == LevelPool.Any && settings.RejectDuplicateLevels
		                && !settings.NeedsRecordTimes;

		if (!prepared)
		{
			return new RandomLevelService(GraphQL, LocalLevelCache, settings);
		}

		RandomLevelService levels = _preparedLevels ?? AnyLevels();

		PrepareNextHunt();

		return levels;
	}

	/// <summary>
	///     Picks the first level of the next hunt now and downloads it, so its picture is ready by the time the hunt
	///     shows it. Called once the game is up, and again whenever a hunt takes the prepared pool.
	/// </summary>
	public void PrepareNextHunt()
	{
		_preparedLevels = AnyLevels();
		_ = PrepareAsync(_preparedLevels);
	}

	private RandomLevelService AnyLevels()
	{
		return new RandomLevelService(GraphQL, LocalLevelCache, new RunSettings());
	}

	private async Task PrepareAsync(RandomLevelService levels)
	{
		try
		{
			LevelItem first = await levels.PeekNextLevelAsync();

			if (first == null)
			{
				return;
			}

			if (!await DownloadAheadAsync(first))
			{
				Logger.LogWarning($"ModServices: The next hunt starts on '{first.Name}', but it could not be downloaded ahead.");
				return;
			}

			LevelThumbnails.Get(first.FileUid);
			Logger.LogInfo($"ModServices: The next hunt starts on '{first.Name}', downloaded ahead.");
		}
		catch (Exception e)
		{
			Logger.LogWarning($"ModServices: Could not prepare the next hunt's first level: {e.Message}");
		}
	}

	/// <summary>
	///     Downloads the levels in the background, each with its picture, so a screen that shows one of them later
	///     has it at once. A level that does not come is only logged.
	/// </summary>
	public void DownloadAhead(IEnumerable<LevelItem> levels)
	{
		foreach (LevelItem level in levels)
		{
			_ = DownloadWithPictureAsync(level);
		}
	}

	private async Task DownloadWithPictureAsync(LevelItem level)
	{
		try
		{
			if (!await DownloadAheadAsync(level))
			{
				Logger.LogWarning($"ModServices: '{level.Name}' could not be downloaded ahead.");
				return;
			}

			LevelThumbnails.Get(level.FileUid);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"ModServices: Could not download '{level.Name}' ahead: {e.Message}");
		}
	}

	/// <summary>Downloads the level, a few seconds apart until Steam answers or the tries run out.</summary>
	private async Task<bool> DownloadAheadAsync(LevelItem level)
	{
		for (int attempt = 1; attempt <= _downloadTries; attempt++)
		{
			if (await WorkshopDownloads.EnsureDownloadedAsync(level.ToOnlineZeepLevel()))
			{
				return true;
			}

			await Task.Delay(_retryMilliseconds);
		}

		return false;
	}
}
