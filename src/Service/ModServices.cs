using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Screens;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The mod's composition root: session-scoped services, built once in Plugin.Awake.
///     Run-scoped state does not belong here.
/// </summary>
public class ModServices
{
	private RandomLevelService _preparedLevels;

	public ModServices()
	{
		Playlist = new PlaylistService(WorkshopDownloads);
		RaceTime = new RaceTimeDisplay(Sounds);
		Toolbar = new AthToolbar(this);
		DebugToolbar = new AthDebugToolbar(this);
		Health = new HealthService(GraphQL);
		RunOverlay = new RunOverlay(Medals);
		LevelCard = new LevelCard(Medals);
		Results = new ResultsScreen(Medals);
		LevelSummary = new LevelSummaryOverlay(Medals);
		Loading = new LoadingOverlay(Thumbnail, MenuBackground, Medals);
		Menu = new AthMenu(MenuBackground);
		LoadingBackdrop = new LoadingBackdrop(MenuBackground);
	}

	public AthToolbar Toolbar { get; }

	public AthDebugToolbar DebugToolbar { get; }

	public GamemodeRegistry Gamemodes { get; } = new();

	public LocalLevelCacheService LocalLevelCache { get; } = new();
	public GraphQLService GraphQL { get; } = new();

	public HealthService Health { get; }

	public WorkshopDownloadService WorkshopDownloads { get; } = new();

	public PlaylistService Playlist { get; }

	public GameStateObserver GameState { get; } = new();

	public TraceService Trace { get; } = new();

	public AthMenu Menu { get; }

	public StatusWindow Status { get; } = new();

	public RunOverlay RunOverlay { get; }

	public LevelCard LevelCard { get; }

	public DebugPanel Debug { get; } = new();

	public LevelSummaryOverlay LevelSummary { get; }

	/// <summary>Everything the mod says out loud, shared by the race timer and the run's states.</summary>
	public HudSounds Sounds { get; } = new();

	public RaceTimeDisplay RaceTime { get; }

	public ResultsScreen Results { get; }

	public WelcomeWindow Welcome { get; } = new();

	public HelpWindow Help { get; } = new();

	public LoadingOverlay Loading { get; }

	/// <summary>The mod's picture on the game's loading screen while a hunt starts or runs.</summary>
	public LoadingBackdrop LoadingBackdrop { get; }

	/// <summary>The mod's logo, shared by the Start Window and the run bar.</summary>
	public AthImage Thumbnail { get; } = new("AuthorTimeHunting.Thumbnail.png");

	/// <summary>What the menu, the start of a hunt and the loading screen put behind themselves.</summary>
	public AthImage MenuBackground { get; } = new("AuthorTimeHunting.MenuBackground.jpg");

	/// <summary>The game's medals, copied once and shared by everything that draws one.</summary>
	public MedalArt Medals { get; } = new();

	public LobbySilence Silence { get; } = new();

	public PlayMenuButton PlayMenu { get; } = new();

	public MatchHistoryService History { get; } = new();

	public void PublishRun(AthController run)
	{
		RunHudView.Clear();

		RunOverlay.ActiveRun = run;
		LevelCard.ActiveRun = run;
		Debug.ActiveRun = run;
		Status.ActiveRun = run;
		RaceTime.ActiveRun = run;
		Loading.ActiveRun = run;
	}

	/// <summary>
	///     Closes the windows a player opened before a loading screen. The run's overlays stay,
	///     because nothing switches them back on.
	/// </summary>
	public void CloseMenus()
	{
		Menu.Visible = false;
		Status.Visible = false;
		Welcome.Visible = false;
		Help.Visible = false;
		Debug.Visible = false;
		Results.Close();
	}

	/// <summary>
	///     The level pool for a new hunt: the one prepared ahead, whose first level is already downloaded, and a
	///     fresh one is prepared for the hunt after it.
	/// </summary>
	public RandomLevelService CreateRandomLevelService()
	{
		RandomLevelService levels = _preparedLevels ?? new RandomLevelService(GraphQL, LocalLevelCache);

		PrepareNextHunt();

		return levels;
	}

	/// <summary>
	///     Picks the first level of the next hunt now and downloads it, so its picture is ready by the time the hunt
	///     shows it. Called once the game is up, and again whenever a hunt takes the prepared pool.
	/// </summary>
	public void PrepareNextHunt()
	{
		_preparedLevels = new RandomLevelService(GraphQL, LocalLevelCache);
		_ = PrepareAsync(_preparedLevels);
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

			await WorkshopDownloads.EnsureDownloadedAsync(first.ToOnlineZeepLevel());
			LevelThumbnails.Get(first.FileUid);
			Logger.LogInfo($"ModServices: The next hunt starts on '{first.Name}', downloaded ahead.");
		}
		catch (Exception e)
		{
			Logger.LogWarning($"ModServices: Could not prepare the next hunt's first level: {e.Message}");
		}
	}
}
