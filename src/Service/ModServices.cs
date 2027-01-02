using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Developer;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.Link;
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
using UnityEngine;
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
	/// <summary>How many frames a closed screen still has the keys: the game may read the press up to two frames later.</summary>
	private const int _closingFrames = 2;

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

	private readonly ControllerLock _controllerLock;

	private readonly MenuPointer _menuPointer;

	/// <summary>The last frame ATH had the keys, from <see cref="NoteKeys" />.</summary>
	private int _hadKeysAt = -1;

	private RandomLevelService _preparedLevels;

	public ModServices()
	{
		Playlist = new PlaylistService(WorkshopDownloads, ServerReplies);
		Medals = new MedalArt(WorldRecordMedal);
		RaceTime = new RaceTimeDisplay(Sounds, WorldRecordMedal);
		FinishPanel = new FinishPanel(this);
		Toolbar = new AthToolbar(this);
		UiSwitch = new UiSwitch(this);
		Health = new HealthService(GraphQL);
		RunOverlay = new RunOverlay(Medals);
		Results = new ResultsScreen(Medals, false);
		LevelSummary = new LevelSummaryOverlay(Medals, Sounds);
		Recap = new RecapOverlay(Medals, Sounds);
		Loading = new LoadingOverlay(Thumbnail, MenuBackground, Medals, PauseMenuPicture);
		Recovery = new RecoveryOverlay(MenuBackground);
		Menu = new AthMenu(MenuBackground, MenuPattern, Results);
		_menuPointer = new MenuPointer(this);
		_controllerLock = new ControllerLock();
		Watch = new CommunityWatch(GameState);
		Votes = new LobbyVotes();
		Link = new HuntLink(Watch);
		Duel = new DuelService(this);
		DuelPanel = new DuelPanel(Duel);
		DuelWait = new DuelWaitOverlay(Duel);
		DuelLobby = new DuelLobbyOverlay(Duel);
		DuelRecap = new DuelRecapOverlay(Medals, Recap);
		Finishes = new FinishWatch(Watch);
		TeamPanel = new TeamPanel(Watch, Finishes, Snipes, Medals);
		HudElements = new HudElements([
			new LevelCard.LevelCard(), new MedalsCard(Medals), new SplitsPanel(), TeamPanel, new DuelProgress(Duel)
		]);
		CommunityRun = new CommunityRun(this);
		Reconnect = new ReconnectPrompt(CommunityRun);
		LoadingBackdrop = new LoadingBackdrop(MenuBackground);
		Overhaul = new OverhaulWindow(Thumbnail);
		AnimationTest = new AnimationTestWindow(this);
		ScreenshotTour = new ScreenshotTour(this);
		HuntDebug = new HuntDebugWindow(this);
		FrameCost = new FrameCost([
			QuickEditPicker, HuntHotkeys, FinishPanel, RunOverlay, HudElements, AdjustUi, HudSimulate,
			AnimationTest,
			HudToolbar,
			LevelSummary,
			DuelLobby, DuelWait, DuelRecap,
			Recap,
			CardPick, Break, PauseRules, Menu,
			Loading, Recovery, ResumePrompt, LeavePrompt, LobbySetup, DuelPanel, Reconnect, Overhaul, DevOverlay, TrophyDebug,
			NetworkLog, HuntDebug
		]);
		Trophies = new TrophyCabinet(StorageApi.CreateModStorage(Plugin.Instance), History);
		_gameplayOff = ControlsApi.GameplayInputOverride.Override(false, () => KeepsPauseMenuShut);
		_menuOn = ControlsApi.MenuInputOverride.Override(true, () => KeepsPauseMenuShut);
		_onlineOff = ControlsApi.OnlineInputOverride.Override(false, () => KeepsPauseMenuShut);
		_spectateOff = ControlsApi.SpectateInputOverride.Override(false, () => KeepsPauseMenuShut);
		_defaultOff = ControlsApi.DefaultInputOverride.Override(false, () => KeepsPauseMenuShut);
	}

	public AthToolbar Toolbar { get; }

	/// <summary>Hides all of ATH's UI and brings it back.</summary>
	public UiSwitch UiSwitch { get; }

	/// <summary>The welcome to 3.0, on its first start.</summary>
	public OverhaulWindow Overhaul { get; }

	/// <summary>The debug numbers Devmode shows in the top left corner.</summary>
	public DevOverlay DevOverlay { get; } = new();

	/// <summary>The numbers behind one trophy, for Devmode.</summary>
	public TrophyDebugWindow TrophyDebug { get; } = new();

	/// <summary>Changes the running hunt, for Devmode.</summary>
	public HuntDebugWindow HuntDebug { get; }

	/// <summary>Everything ATH sends and gets, for Devmode.</summary>
	public NetworkLogWindow NetworkLog { get; } = new();

	public GamemodeRegistry Gamemodes { get; } = new();

	/// <summary>What the lobby's Community Medal Hunt says on its server message, read for the HUD.</summary>
	public CommunityWatch Watch { get; }

	/// <summary>Who sniped the level's medal.</summary>
	public SnipeLog Snipes { get; } = new();

	/// <summary>The lobby's votes to skip the level.</summary>
	public LobbyVotes Votes { get; }

	/// <summary>The direct connection between a multiplayer hunt's host and its players.</summary>
	public HuntLink Link { get; }

	/// <summary>The duel the player is in, or could be challenged to.</summary>
	public DuelService Duel { get; }

	/// <summary>Where a duel's opponent is picked and a challenge is answered.</summary>
	public DuelPanel DuelPanel { get; }

	/// <summary>The way back into a multiplayer hunt the player is out of.</summary>
	public ReconnectPrompt Reconnect { get; }

	/// <summary>The screen for who is done first in the duel.</summary>
	public DuelWaitOverlay DuelWait { get; }

	/// <summary>The lobby a duel is hosted in, for its host and everyone invited.</summary>
	public DuelLobbyOverlay DuelLobby { get; }

	/// <summary>The recap of both players of the duel.</summary>
	public DuelRecapOverlay DuelRecap { get; }

	/// <summary>Who in that hunt is past the finish.</summary>
	public FinishWatch Finishes { get; }

	public TeamPanel TeamPanel { get; }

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

	/// <summary>The three cards a hunt deals between two levels.</summary>
	public CardOverlay CardPick { get; } = new();

	/// <summary>The question before the game's own Quit leaves a hunt.</summary>
	public LeavePrompt LeavePrompt { get; } = new();

	/// <summary>The HUD Editor: the HUD settings beside a made-up hunt.</summary>
	public AdjustUiWindow AdjustUi { get; } = new();

	/// <summary>The Simulate window beside the HUD Editor.</summary>
	public HudSimulateWindow HudSimulate { get; } = new();

	/// <summary>Devmode's buttons for every animation, on the HUD Editor's made-up hunt.</summary>
	public AnimationTestWindow AnimationTest { get; }

	/// <summary>Has Steam take a picture of every UI, for Devmode.</summary>
	public ScreenshotTour ScreenshotTour { get; }

	/// <summary>What the HUD Editor has under its general settings: the HUD, one element at a time.</summary>
	public HudEditorPanel HudPanel { get; } = new();

	/// <summary>The small toolbar at the HUD element picked in the HUD Editor.</summary>
	public HudToolbar HudToolbar { get; } = new();

	/// <summary>Picks the HUD window the HUD Editor sets up, before any HUD window takes the click.</summary>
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

	/// <summary>Everything on the HUD but the Hunt Bar: Level Card, Medals, Splits, Team Panel and Duel Progress.</summary>
	public HudElements HudElements { get; }

	/// <summary>The drawers above in their timers, as ZeepSDK gets them, and what a frame costs.</summary>
	public FrameCost FrameCost { get; }

	public LevelSummaryOverlay LevelSummary { get; }

	/// <summary>The recap over the race once a run is over. <see cref="Results" /> is its full version in the menu.</summary>
	public RecapOverlay Recap { get; }

	/// <summary>What a paused run shows instead of the race.</summary>
	public BreakMenu Break { get; } = new();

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
	///     own menus stay shut. A screen that closes keeps the keys for a moment, or the same Escape would also step back
	///     in the game's menu behind it. Nothing has them while ATH's UI is hidden.
	/// </summary>
	public bool KeepsPauseMenuShut =>
		!UiSwitch.Hidden && (HasKeys || Time.frameCount - _hadKeysAt <= _closingFrames);

	private bool HasKeys => CoversGame || DuelPanel.OwnsController || Reconnect.Open || UiEscape.Takes;

	/// <summary>Whether an ATH screen is up that the game cannot be played behind.</summary>
	public bool CoversGame =>
		Menu.Visible || LeavePrompt.OwnsController || StartWindowShown || Recap.Visible || Overhaul.Visible || CardPick.Open
		|| DuelLobby.Visible || DuelWait.Open || DuelRecap.Visible;

	private bool StartWindowShown => Loading.Visible && !Loading.Folded && !AdjustUi.Visible;

	/// <summary>The level's picture behind the game's menus during a break.</summary>
	public BreakBackdrop Backdrop { get; } = new();

	/// <summary>Keeps the game in photo mode during a break.</summary>
	public PhotoModeLock PhotoLock { get; } = new();

	/// <summary>Everything the mod says out loud, shared by the race timer and the run's states.</summary>
	public HudSounds Sounds { get; } = new();

	public RaceTimeDisplay RaceTime { get; }

	/// <summary>What a finish was worth, in the middle of the screen.</summary>
	public FinishPanel FinishPanel { get; }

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

	/// <summary>The player's part in a multiplayer hunt, kept for a way back.</summary>
	public LobbySnapshots LobbySnapshots { get; } = new(StorageApi.CreateModStorage(Plugin.Instance));

	/// <summary>
	///     Whether a run waits to be resumed or stopped. Not while a hunt is on or its Start Window is up: a running one
	///     keeps its own snapshot, and one joined in multiplayer has nothing to do with it.
	/// </summary>
	public bool HasUnfinishedRun => Snapshots.Saved != null && RunOverlay.ActiveRun == null && !Loading.Visible;

	public GamemodeLibrary SavedGamemodes { get; } = new(StorageApi.CreateModStorage(Plugin.Instance));

	public BrokenLevels BrokenLevels { get; } = new(StorageApi.CreateModStorage(Plugin.Instance));

	public PlaylistPicks PlaylistPicks { get; } = new(StorageApi.CreateModStorage(Plugin.Instance));

	/// <summary>Called every frame, so the keys stay with ATH for a moment after its last screen closed.</summary>
	public void NoteKeys()
	{
		if (!HasKeys)
		{
			return;
		}

		_hadKeysAt = Time.frameCount;
	}

	/// <summary>Gives the controller back to the game for good, when ATH is turned off.</summary>
	public void ReleaseController()
	{
		_gameplayOff.Dispose();
		_menuOn.Dispose();
		_onlineOff.Dispose();
		_spectateOff.Dispose();
		_defaultOff.Dispose();
		_menuPointer.Dispose();
		_controllerLock.Dispose();
	}

	public void PublishRun(AthController run)
	{
		SoloRun = run;
		ShowHunt(run);
		Stay.ActiveRun = run;
		Results.ActiveRun = run;
		Loading.ActiveRun = run;
	}

	/// <summary>The Hunt Bar and the Level Card fade in at the start of a hunt, and only then.</summary>
	public void FadeInHud()
	{
		RunOverlay.FadeIn();
		HudElements.FadeIn();
	}

	/// <summary>Puts a hunt on the Hunt Bar, the Level Card, the pause menu and the race timer, or takes it off.</summary>
	public void ShowHunt(IHuntRun run)
	{
		RunHudView.Clear();

		RunOverlay.ActiveRun = run;
		HudElements.ActiveRun = run;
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
	///     records and one on a fixed playlist start cold. A duel's hunt plays the levels its players share.
	/// </summary>
	public RandomLevelService CreateRandomLevelService(RunSettings settings)
	{
		if (Duel.Phase == DuelPhase.Starting)
		{
			return Duel.Levels();
		}

		bool prepared = settings.RandomPlaylist && settings.Pool == LevelPool.Any && settings.RejectDuplicateLevels
		                && !settings.MixesAdventure && !settings.NeedsRecordTimes && !Developer.Developer.TestLevels;

		if (!prepared)
		{
			return ColdLevels(settings);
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
		// A pool filled with test levels would outlive their switch.
		if (Developer.Developer.TestLevels)
		{
			_preparedLevels = null;
			return;
		}

		_preparedLevels = AnyLevels();
		_ = PrepareAsync(_preparedLevels);
	}

	/// <summary>A pool with nothing fetched yet. What it draws behind a playlist is none of the playlist's own levels.</summary>
	private RandomLevelService ColdLevels(RunSettings settings)
	{
		RandomLevelService levels = new(GraphQL, LocalLevelCache, settings);

		if (settings.DrawsAfterPlaylist)
		{
			levels.Exclude(settings.Playlist.Select(level => level.UID));
		}

		return levels;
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
