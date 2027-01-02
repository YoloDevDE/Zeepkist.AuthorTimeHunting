using System;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZeepSDK.Racing;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Start;

/// <summary>
///     The start of a hunt. Until the hunt's lobby loads, the mod's picture with what the mod is doing, so the
///     menu behind it never looks stuck. Then the Start Window in the middle of the screen, over the lobby: the
///     gamemode first, then its <see cref="StartGuide" />, then the hunt's first level and the Start button. A
///     resumed hunt has no window: the picture stays until its level loads. Both go when the game's own loading screen
///     takes over.
/// </summary>
public class LoadingOverlay : IZeepGUIDrawer, IDisposable
{
	private const string _windowTitle = "ATH Start";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const string _title = "AUTHOR TIME HUNTING";

	private const string _gamemodeLabel = "GAMEMODE";

	private const string _firstLevel = "FIRST LEVEL";

	private const string _by = "by ";

	private const string _pickingLevel = "Picking the level";

	private const string _loadingLevel = "Good luck, have fun - starting the next level";

	private const string _whenReady = "Start when you are ready";

	private const string _startNow = "Start";

	private const string _nextLabel = "Next";

	private const string _readyLabel = "Ready";

	private const string _cancelLabel = "Cancel Hunt";

	private const string _cancelHint = "Hold Cancel Hunt to stop the hunt";

	private const string _rerollLabel = "Reroll";

	private const string _adjustUiLabel = "HUD Editor";

	private const string _rerolling = "Drawing another first level";

	private const string _backLabel = "Back";

	private const string _continuing = "Continuing the hunt";

	/// <summary>The scene the hunt's lobby plays in. Its first load ends the picture shown over the menu.</summary>
	private const string _gameScene = "GameScene";

	private const float _widthFraction = 0.56f;
	private const float _minWidth = 860f;
	private const float _maxWidth = 1200f;

	private const float _lineHeight = 1.9f;

	/// <summary>
	///     Heights in lines: the header's label, the mode's name, the gaps, the hairline, the bottom row and the
	///     row of the box under it.
	/// </summary>
	private const float _labelLines = 0.75f;

	private const float _nameLines = 1.6f;
	private const float _gapLines = 0.45f;
	private const float _dividerLines = 0.6f;
	private const float _bottomLines = 2.6f;
	private const float _toggleLines = 0.7f;

	/// <summary>The start page under the overview: the first level, what the window waits for, the buttons.</summary>
	private const float _levelLines = 7.6f;

	/// <summary>How much of its row the first level takes, the trophies the hunt can earn have the rest.</summary>
	private const float _levelShare = 0.42f;

	/// <summary>How tall the line under the mode's name is: the preset a custom mode came from, or a preset's code.</summary>
	private const float _subtitleLines = 0.8f;

	/// <summary>The rows of the first level's card under its picture: the label over it, the name, the author, the times.</summary>
	private const float _cardLabelLines = 0.7f;

	private const float _cardNameLines = 1.1f;

	private const float _cardAuthorLines = 0.8f;

	private const float _cardTimesLines = 1f;

	private const float _statusLines = 1f;

	/// <summary>How wide each button of the start page is, as a share of the window.</summary>
	private const float _startButtonShare = 0.2f;

	private const string _skipTutorialLabel = "Skip Tutorial next time";

	private const string _rushedMessage =
		"You clicked right through the tutorial, so it is off now. Turn on Show Tutorial in the settings to see it again.";

	private const float _rushedMessageSeconds = 7f;

	/// <summary>Leaving the pages faster than this on average is clicking through, not reading.</summary>
	private const float _rushedPageSeconds = 1f;

	/// <summary>The last ten seconds' beeps the page about the timer plays, one a second, and how long it waits first.</summary>
	private const int _timerBeeps = 3;

	private const float _beepDelay = 0.5f;

	/// <summary>How tall the buttons of the bottom row are, in lines.</summary>
	private const float _buttonLines = 1.3f;

	/// <summary>How tall the mod's name is on the cover over the menu, in lines.</summary>
	private const float _titleLines = 1.4f;

	/// <summary>How much of the header the clock takes, at its right.</summary>
	private const float _clockShare = 0.2f;

	private const float _thumbnailAspect = 16f / 9f;

	/// <summary>How much wider the first level's card is than its picture, so both times fit side by side.</summary>
	private const float _levelCardWidening = 1.3f;

	private const float _levelNameSize = 1.2f;

	private const float _dotsPerSecond = 2f;

	/// <summary>
	///     Thirty seconds of no progress at all - every step resets the clock. Past that something has gone wrong,
	///     and the window must not stay behind.
	/// </summary>
	private const float _maxSeconds = 30f;

	/// <summary>How long after the window the rules are faded in, and hop.</summary>
	private const float _rulesDelay = 1.2f;

	private static readonly string _spacedTitle = UiScreen.Spaced(_title);

	/// <summary>The four dot counts the animation cycles through, so no draw builds a string.</summary>
	private static readonly string[] _dotSteps = ["", ".", "..", "..."];

	private readonly AthImage _background;

	/// <summary>
	///     The window comes in first, with the Hunt Bar and the Level Card around it. Its parts follow it one after
	///     the other: the header, the page, the level, the buttons.
	/// </summary>
	private readonly UiFadeIn _fade = new(0f);

	private readonly UiFadeIn _headerFade = new(0.3f);

	private readonly UiFadeIn _levelFade = new(0.9f);

	private readonly MedalArt _medals;

	/// <summary>A new page slides in from the right.</summary>
	private readonly UiSlideIn _paging = new();

	private readonly AthImage _pauseMenu;

	private readonly UiFadeIn _rulesFade = new(0.6f);

	private readonly UiFoldedWindow _small = new("ATH Start Folded", UiIcon.Play, 6f);

	private readonly UiFadeIn _statusFade = new(1.2f);

	private readonly AthImage _thumbnail;

	/// <summary>Set while Adjust UI is open in place of the window.</summary>
	private bool _adjusting;

	/// <summary>
	///     Set from the start of a hunt until its first level loads. While set, the podium brings the window up even
	///     when the lobby never had a round start to open it.
	/// </summary>
	private bool _armed;

	/// <summary>When Autostart presses Start by itself. Never while it is turned off.</summary>
	private float _autostartAt = float.PositiveInfinity;

	/// <summary>How many beeps the page about the timer has played.</summary>
	private int _beeps;

	/// <summary>The clock is the opponent, so its time is red. No clock is green.</summary>
	private Color32 _clockColour;

	/// <summary>Set for a resumed hunt: the picture stays up and the hunt goes to its level without asking.</summary>
	private bool _continues;

	private string _duration = "";

	/// <summary>When the tutorial's first page was left for the first time, or null while it was not.</summary>
	private float? _firstPageLeftAt;

	/// <summary>The next button drawn takes the controller's focus: the page just changed.</summary>
	private bool _focusPending;

	private string _gamemode = "";

	/// <summary>The guide to the run about to start.</summary>
	private StartGuide _guide;

	private float _hideAt;

	/// <summary>The middle of the window in lines, measured with its height.</summary>
	private float _middleLines;

	private bool _mouseOverWindow;

	/// <summary>The hunt's first level, once there is one to name.</summary>
	private NextLevelView _nextLevel;

	/// <summary>The tutorial page shown. One past its last page is the overview that starts the hunt.</summary>
	private int _page;

	/// <summary>Set when the podium starts. From here the countdown runs.</summary>
	private bool _podium;

	/// <summary>How often this hunt has drawn its first level anew.</summary>
	private int _rerollsUsed;

	/// <summary>When the hop along the start page's rules begins.</summary>
	private float _rulesAt;

	/// <summary>The made-up hunt the window is only looked at with, or null.</summary>
	private IHuntRun _sample;

	/// <summary>
	///     Finished once the hunt may go to its first level, or false once Reroll asked for another one. See
	///     <see cref="WaitForStartAsync" />. The waiting state goes on next frame rather than in the middle of this
	///     window's draw.
	/// </summary>
	private TaskCompletionSource<bool> _start = new(TaskCreationOptions.RunContinuationsAsynchronously);

	/// <summary>What the mod is doing right now.</summary>
	private string _status = "";

	/// <summary>The line under the mode's name, or null: the preset a custom mode came from, or a preset's code.</summary>
	private string _subtitle;

	/// <summary>Set while the mod's picture covers the menu, from the start until the hunt's lobby loads.</summary>
	private bool _transition;

	/// <summary>When the page shown was turned to.</summary>
	private float _turnedAt;

	public LoadingOverlay(AthImage thumbnail, AthImage background, MedalArt medals, AthImage pauseMenu)
	{
		_thumbnail = thumbnail;
		_pauseMenu = pauseMenu;
		_background = background;
		_medals = medals;
		RacingApi.RoundEnded += OnRoundEnded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	public bool Visible { get; private set; }

	/// <summary>Whether Escape put the window away. The hunt still waits for Start, and a small button brings the window back.</summary>
	public bool Folded { get; private set; }

	/// <summary>
	///     The hunt this window is waiting for. The window is only drawn once there is one, so it comes in after
	///     the run's own HUD.
	/// </summary>
	public AthController ActiveRun { get; set; }

	/// <summary>Whether the window is up and waits for a word to start.</summary>
	public bool AsksToStart => Visible && ActiveRun != null && WaitsForPlayer();

	/// <summary>
	///     How many more times the hunt may draw its first level anew, as many as its rules give it. There is no way
	///     back to one rerolled away.
	/// </summary>
	public int RerollsLeft => Math.Max(0, (Rules?.Rerolls ?? 0) - _rerollsUsed);

	/// <summary>How many pages the window has: the tutorial's and the one that starts the hunt.</summary>
	public int Pages => _guide.Tutorial.Length + 1;

	/// <summary>The ready check that starts the hunt in place of the Start button, or null outside a duel.</summary>
	private static DuelReadyCheck ReadyCheck
	{
		get
		{
			DuelService duel = Plugin.Instance.Services.Duel;

			return duel.Phase is DuelPhase.Starting or DuelPhase.Racing ? duel.ReadyCheck : null;
		}
	}

	private RunSettings Rules => ActiveRun?.Ctx.Settings ?? _sample?.Ctx.Settings;

	/// <summary>A resumed hunt goes to its level by itself, as soon as that is downloaded.</summary>
	public void Continue()
	{
		_continues = true;
		_start.TrySetResult(true);
	}

	public void Dispose()
	{
		RacingApi.RoundEnded -= OnRoundEnded;
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	/// <summary>Everyone in the duel is ready, whatever page or window the player is on.</summary>
	public void Go()
	{
		_page = StartPage();
		Plugin.Instance.Services.AdjustUi.Close();
		Start("The ready check is through");
	}

	public void Hide()
	{
		_start.TrySetResult(true);
		_sample = null;
		Visible = false;
		_adjusting = false;
		_autostartAt = float.PositiveInfinity;
		_armed = false;
		_transition = false;
		_continues = false;
		_guide = null;
		_gamemode = "";
		_subtitle = null;
		_status = "";
		_nextLevel = null;
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (_armed && ActiveRun?.Ctx.CurrentLevel != null)
		{
			Hide();

			return;
		}

		if (_transition)
		{
			DrawTransition(gui);

			return;
		}

		if (!Visible)
		{
			return;
		}

		if (Done())
		{
			Hide();

			return;
		}

		if (ActiveRun == null && _sample == null)
		{
			return;
		}

		if (Plugin.Instance.Services.AdjustUi.Visible && _sample == null)
		{
			_adjusting = true;
			return;
		}

		ComeBack();

		if (!Plugin.Instance.Services.Menu.Visible && Input.GetKeyDown(KeyCode.Escape))
		{
			Folded = true;
			return;
		}

		if (Folded)
		{
			Unfold(_small.Clicked(gui, "Start Hunt"));
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"LoadingOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	/// <summary>The hunt drew another first level: the window shows it and waits for Start again.</summary>
	public void Rerolled()
	{
		_start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		_nextLevel = null;
		_autostartAt = AutostartAt();
	}

	/// <summary>The hunt's lobby stands, so the window opens over it. A resumed hunt keeps the picture instead.</summary>
	public void Reveal()
	{
		if (!_armed)
		{
			return;
		}

		_transition = _continues;
		Open();
		Folded = false;
		_hideAt = Time.unscaledTime + _maxSeconds;
		_autostartAt = AutostartAt();
		_rulesAt = Time.unscaledTime + _rulesDelay;
		_focusPending = true;
		UiFocus.Reset();
		Logger.LogDebug($"LoadingOverlay: {(_continues ? "Continuing without the start window" : "Opening the start window")}.");
	}

	/// <summary>A hunt starts getting ready: the mod's picture covers the menu until the lobby loads or <see cref="Reveal" />.</summary>
	public void Show(string message)
	{
		_armed = true;
		_transition = true;
		_podium = false;
		_continues = false;
		_nextLevel = null;
		_status = message;
		_start.TrySetResult(true);
		_start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		_rerollsUsed = 0;
		Visible = false;
		Logger.LogInfo($"LoadingOverlay: {message}");
	}

	/// <summary>The window over a made-up hunt, to look at until <see cref="Hide" />. Nothing starts by itself.</summary>
	public void ShowSample(Gamemode gamemode, IHuntRun sample)
	{
		ShowWelcome(gamemode);
		_sample = sample;
		_nextLevel = NextLevelView.From(sample);
		_start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		_rerollsUsed = 0;
		_podium = false;
		_page = 0;
		Folded = false;
		Open();
	}

	/// <summary>The gamemode and the guide to it.</summary>
	public void ShowWelcome(Gamemode gamemode)
	{
		RunSettings settings = gamemode.CreateSettings();

		_gamemode = gamemode.DisplayName;
		Name(gamemode, settings);
		_clockColour = settings.Timed || settings.LevelLimitMinutes > 0 ? Color.Style.Status.Bad : Color.Style.Status.Good;
		_duration = RulebookText.ClockName(settings);
		_guide = new StartGuide(settings, gamemode.Description, _medals, _pauseMenu.Texture);
		_page = Plugin.Instance.MyConfig.ShowTutorial.Value ? 0 : StartPage();
		_firstPageLeftAt = null;
	}

	/// <summary>
	///     Says what the mod is doing now. A step never puts the window back up once it has gone.
	/// </summary>
	public void Step(string label)
	{
		if (!_armed)
		{
			return;
		}

		_status = label;
		_hideAt = Time.unscaledTime + _maxSeconds;

		Logger.LogInfo($"LoadingOverlay: {label}");
	}

	public void TurnTo(int page)
	{
		_page = page;
	}

	/// <summary>
	///     Finishes when the player is ready for the first level: Start was pressed, or the window went. False when
	///     Reroll was pressed instead: the hunt draws another first level and calls <see cref="Rerolled" />.
	/// </summary>
	public Task<bool> WaitForStartAsync()
	{
		return _armed ? _start.Task : Task.FromResult(true);
	}

	/// <summary>
	///     The countdown starts as a page opens, never shorter than the page takes to be read. In a duel there is none, as
	///     nobody is ready by themselves.
	/// </summary>
	private static float AutostartAt()
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		if (!config.Autostart.Value || Plugin.Instance.Services.Duel.Phase != DuelPhase.Idle)
		{
			return float.PositiveInfinity;
		}

		return Time.unscaledTime + Mathf.Max(PluginConfig.MinAutostartSeconds, config.AutostartSeconds.Value);
	}

	private static string Dots()
	{
		return _dotSteps[(int)(Time.unscaledTime * _dotsPerSecond) % _dotSteps.Length];
	}

	/// <summary>Stops the hunt before it starts and opens the ATH Menu, held so it is not pressed by mistake.</summary>
	private static void DrawCancel(ImGui gui, ImRect rect)
	{
		if (!UiHold.Button(
			    gui,
			    rect,
			    _cancelHint,
			    () => UiWidgets.IconButton(gui, rect, UiIcon.Stop, _cancelLabel, Color.Style.Action.Stop)
		    ))
		{
			return;
		}

		if (ReadyCheck != null)
		{
			Plugin.Instance.Services.Duel.Controls.GiveUp();
			return;
		}

		Logger.LogInfo("LoadingOverlay: Cancel Run held, stopping the hunt and opening the ATH Menu.");
		AthRequests.Stop();
		Plugin.Instance.Services.Menu.ShowPlay();
	}

	/// <summary>In a duel the hunt starts for everyone at once and by itself, so the button only says how far it is.</summary>
	private static void DrawReady(ImGui gui, ImRect row, int? countdown)
	{
		string label = countdown == null ? "Waiting for both of you" : $"Starting in {countdown}";

		UiWidgets.IconButton(gui, row, UiIcon.Hourglass, label, Color.Style.Action.Resume, false);
	}

	/// <summary>
	///     The box in the middle of <paramref name="area" /> that skips the tutorial from the next hunt on: Show Tutorial
	///     in the settings, the other way around. With the controller, A flips it.
	/// </summary>
	private static void DrawSkipTutorial(ImGui gui, ImRect area)
	{
		ConfigEntry<bool> showTutorial = Plugin.Instance.MyConfig.ShowTutorial;
		float width = UiText.Width(gui, _skipTutorialLabel, gui.Style.Layout.TextSize) + area.H * 2f;
		ImRect box = new(area.Center.x - width * 0.5f, area.Y, width, area.H);
		bool skip = !showTutorial.Value;
		uint id = gui.GetNextControlId();

		UiFocus.Register(id, box);

		if (!gui.Checkbox(ref skip, _skipTutorialLabel.AsSpan(), box) && !UiFocus.Accepted(id))
		{
			return;
		}

		showTutorial.Value = !showTutorial.Value;
	}

	/// <summary>Where the button at <paramref name="index" /> of <paramref name="count" /> goes, the row centered.</summary>
	private static ImRect Slot(ImGui gui, ImRect row, int index, int count)
	{
		float width = row.W * _startButtonShare;
		float gap = gui.Style.Layout.Spacing * 2f;
		float left = row.Center.x - (width * count + gap * (count - 1)) * 0.5f;

		return new ImRect(left + (width + gap) * index, row.Y, width, row.H);
	}

	/// <summary>A medal and the time it stands for beside it, the two centered in the row.</summary>
	private static void Target(ImGui gui, ImRect row, Texture2D medal, string value, Color32 colour)
	{
		float icon = row.H * 1.3f;
		float width = UiText.Width(gui, value, gui.Style.Layout.TextSize);
		float left = row.Center.x - (icon + width) * 0.5f;

		UiWidgets.Medal(gui, new ImRect(left, row.Y, row.H, row.H), medal, colour);
		UiText.Left(gui, value, colour, new ImRect(left + icon, row.Y, width + 2f, row.H));
	}

	/// <summary>Whether B goes back: to the page before, on the tutorial. Once on the start page there is no way back.</summary>
	private bool CanGoBack()
	{
		return _statusFade.Shown && OnTutorial() && _page > 0;
	}

	/// <summary>Back from Adjust UI: the window takes the focus again and Autostart counts down anew.</summary>
	private void ComeBack()
	{
		if (!_adjusting)
		{
			return;
		}

		_adjusting = false;
		Refresh();
	}

	/// <summary>A button's label with the seconds Autostart has left while it counts down: "Start (12)".</summary>
	private string Counted(string label)
	{
		if (float.IsPositiveInfinity(_autostartAt))
		{
			return label;
		}

		return $"{label} ({Mathf.CeilToInt(Mathf.Max(0f, _autostartAt - Time.unscaledTime))})";
	}

	/// <summary>The mod's picture over the whole screen, its name and what it is doing, until the lobby loads.</summary>
	private void Cover(ImGui gui)
	{
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Logger.LogDebug("LoadingOverlay: Picture dismissed with Escape.");
			Dismiss();

			return;
		}

		gui.Canvas.PushOrder(UiScreen.Order);

		try
		{
			PaintCover(gui);
		}
		finally
		{
			gui.Canvas.PopOrder();
		}
	}

	/// <summary>A new hunt still has its window to come. A resumed one goes on without anything over it.</summary>
	private void Dismiss()
	{
		if (_continues)
		{
			Hide();
			return;
		}

		_transition = false;
	}

	/// <summary>
	///     Two ways this window ends early: the hunt got its level, or nothing has happened for long enough that
	///     nothing is going to. Escape is not one: it only folds the window, as closing it would start the hunt.
	/// </summary>
	private bool Done()
	{
		if (ActiveRun?.Ctx.CurrentLevel != null)
		{
			return true;
		}

		return TimedOut();
	}

	private void Draw(ImGui gui)
	{
		Preview();

		float text = gui.Style.Layout.TextSize;
		float line = text * _lineHeight;
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float inner = width - gui.Style.Window.ContentPadding.Horizontal - gui.Style.Layout.Spacing * 2f;
		_middleLines = MiddleLines(gui, inner, line);

		float height = Height(gui, _middleLines, line);

		ImRect screen = gui.Canvas.SafeScreenRect;
		ImRect rect = new(screen.Left + (screen.W - width) * 0.5f, screen.Bottom + (screen.H - height) * 0.5f, width, height);

		_fade.Begin(gui);

		bool began;

		try
		{
			began = OpenWindow(gui, rect);
		}
		finally
		{
			_fade.End(gui);
		}

		if (!began)
		{
			return;
		}

		try
		{
			DrawFocused(gui, new UiColumn(gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetLayoutHeight()), line));
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>Stops Autostart and opens Adjust UI in place of the window, which comes back after Done.</summary>
	private void DrawAdjustUi(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Sliders, _adjustUiLabel, Color.Style.Action.Skip))
		{
			return;
		}

		Logger.LogInfo("LoadingOverlay: Adjust UI was pressed, the countdown stops.");
		_autostartAt = float.PositiveInfinity;
		Plugin.Instance.Services.AdjustUi.Open(false);
	}

	/// <summary>"by" in the plain color and the author in orange after it, the two centered as one.</summary>
	private void DrawAuthor(ImGui gui, ImRect row, float size)
	{
		float by = UiText.Width(gui, _by, size);
		float author = UiText.Width(gui, _nextLevel.Author, size);
		float left = row.Center.x - (by + author) * 0.5f;

		UiText.Draw(gui, _by, UiText.Default(gui), new ImRect(left, row.Y, by, row.H), size, 0f);
		UiText.Draw(gui, _nextLevel.Author, Color.Style.Text.AuthorName, new ImRect(left + by, row.Y, author, row.H), size, 0f);
	}

	/// <summary>Back to the page before, by the button or by B. Not on the first page.</summary>
	private void DrawBack(ImGui gui, ImRect rect)
	{
		if (_page <= 0)
		{
			return;
		}

		bool pressed = UiWidgets.IconButton(gui, rect, UiIcon.Back, _backLabel, Color.Style.Action.Restart);

		if (!pressed && !UiFocus.Cancelled)
		{
			return;
		}

		Turn(_page - 1);
	}

	/// <summary>The header on a back in ATH's purple, so the window is known for what it is.</summary>
	private void DrawBanner(ImGui gui, ImRect banner, float line)
	{
		float pad = line * 0.4f;

		UiTile.Back(gui, banner, Color.Zeepkist.Medal.AuthorText, UiTile.BannerTint, pad * 0.6f);
		DrawHeader(gui, new UiColumn(new ImRect(banner.X + pad, banner.Y, banner.W - pad * 2f, banner.H), line));
	}

	/// <summary>The time the run starts with, on a tile with a stopwatch.</summary>
	private void DrawClock(ImGui gui, ImRect rect)
	{
		float pad = rect.H * 0.15f;
		float icon = rect.H - pad * 2f;

		gui.Canvas.Rect(rect, Color.Style.Surface.Tile, pad);
		UiIcons.Draw(gui, new ImRect(rect.X + pad, rect.Y + pad, icon, icon), UiIcon.Stopwatch, _clockColour);
		UiText.Draw(
			gui,
			_duration,
			_clockColour,
			new ImRect(rect.X + icon + pad * 2f, rect.Y, rect.W - icon - pad * 3f, rect.H),
			UiText.Fit(gui, _duration, rect.H * 0.6f, rect.W - icon - pad * 3f),
			0.5f
		);
	}

	/// <summary>
	///     The gamemode, then the tutorial's page, its last page that asks whether you are ready, or the overview, then
	///     at the bottom the way on: Back and Next through the tutorial, or the first level with
	///     Start, Reroll and Cancel Run.
	/// </summary>
	private void DrawContent(ImGui gui, UiColumn body)
	{
		float line = gui.Style.Layout.TextSize * _lineHeight;

		_headerFade.Begin(gui);
		DrawBanner(gui, body.Row(HeadLines()), line);
		_headerFade.End(gui);

		body.Space(_gapLines);
		DrawMiddle(gui, new UiColumn(body.Row(_middleLines), line), line);
		body.Space(_gapLines);

		UiScreen.Rule(gui, body.Row(_dividerLines), Color.Zeepkist.Medal.Author);

		if (OnTutorial())
		{
			_statusFade.Begin(gui);
			DrawPaging(gui, body.Row(_bottomLines), line);
			_statusFade.End(gui);

			return;
		}

		DrawStartPage(gui, body);
	}

	/// <summary>A dot for every page, the page shown in its color.</summary>
	private void DrawDots(ImGui gui, ImRect rect)
	{
		int count = _guide.Tutorial.Length;
		float step = rect.H * 0.6f;
		float x = rect.Center.x - step * (count - 1) * 0.5f;

		for (int page = 0; page < count; page++)
		{
			bool shown = page == _page;
			Color32 colour = shown ? Color.Style.Action.Resume : UiText.Muted(gui);

			gui.Canvas.Circle(new Vector2(x + step * page, rect.Center.y), rect.H * (shown ? 0.14f : 0.09f), colour);
		}
	}

	/// <summary>
	///     The first level as a card in the middle: its picture, the name under it, the author, and the two times to
	///     beat side by side.
	/// </summary>
	private void DrawFirstLevel(ImGui gui, ImRect row)
	{
		float line = row.H / _levelLines;
		float pad = gui.Style.Layout.Spacing * 2f;
		float words = line * (_cardLabelLines + _cardNameLines + _cardAuthorLines + _cardTimesLines);
		float pictureHeight = row.H - words - pad * 3f;
		float width = pictureHeight * _thumbnailAspect * _levelCardWidening + pad * 2f;
		ImRect card = new(row.Center.x - width * 0.5f, row.Y, width, row.H);
		UiColumn rows = new(card.WithPadding(pad), line);

		_levelFade.Begin(gui);
		gui.Canvas.Rect(card, Color.Style.Surface.Tile, pad);
		UiText.Draw(gui, _firstLevel, UiText.Muted(gui), rows.Row(_cardLabelLines), gui.Style.Layout.TextSize * 0.75f, 0.5f);
		DrawPicture(gui, rows.Row(pictureHeight / line));
		rows.Space(pad / line);
		DrawLevel(gui, rows);
		_levelFade.End(gui);
	}

	/// <summary>The content, with the controller on its buttons and its box - unless the ATH Menu has it.</summary>
	private void DrawFocused(ImGui gui, UiColumn body)
	{
		if (Plugin.Instance.Services.Menu.Visible)
		{
			DrawContent(gui, body);

			return;
		}

		UiFocus.Begin(gui);

		try
		{
			DrawContent(gui, body);
			ButtonHints.Draw(gui, UiScreen.Full(gui), CanGoBack() ? _backLabel : null, UiFocus.PadInUse ? null : "Hide");
		}
		finally
		{
			UiFocus.End(gui);
		}
	}

	/// <summary>The mode's name big and the clock it gives at its right.</summary>
	private void DrawHeader(ImGui gui, UiColumn body)
	{
		float text = gui.Style.Layout.TextSize;
		ImRect name = body.Row(_nameLines + _labelLines);
		float clock = name.W * _clockShare;

		UiText.Draw(
			gui,
			_title + "  -  " + _gamemodeLabel,
			UiText.Muted(gui),
			new ImRect(name.X, name.Top - name.H * 0.3f, name.W - clock, name.H * 0.3f),
			text * _labelLines,
			0f
		);
		UiText.Draw(
			gui,
			_gamemode,
			Color.Style.Text.Strong,
			new ImRect(name.X, name.Y, name.W - clock, name.H * 0.7f),
			text * _nameLines,
			0f
		);
		DrawClock(gui, new ImRect(name.Right - clock, name.Y + name.H * 0.1f, clock, name.H * 0.8f));
		DrawSubtitle(gui, body, text);
	}

	/// <summary>The name, "by" and the author in the game's orange, then the two times to beat, all centered.</summary>
	private void DrawLevel(ImGui gui, UiColumn rows)
	{
		float text = gui.Style.Layout.TextSize;

		if (_nextLevel == null)
		{
			UiText.Draw(gui, _pickingLevel + Dots(), UiText.Muted(gui), rows.Row(_cardNameLines), text, 0.5f);

			return;
		}

		UiText.Draw(gui, _nextLevel.Name, Color.Style.Text.LevelName, rows.Row(_cardNameLines), text * _levelNameSize, 0.5f);
		DrawAuthor(gui, rows.Row(_cardAuthorLines), text * 0.9f);
		DrawTimes(gui, rows.Row(_cardTimesLines));
	}

	/// <summary>The first level, in the middle while the hunt has no trophies to show beside it.</summary>
	private void DrawLevelRow(ImGui gui, ImRect row)
	{
		if (_guide == null || _guide.Trophies.Count == 0)
		{
			DrawFirstLevel(gui, row);
			return;
		}

		ImRect level = row.TakeLeft(row.W * _levelShare, UiMetrics.Gap(gui) * 2f, out ImRect trophies);

		DrawFirstLevel(gui, level);
		_statusFade.Begin(gui);
		TrophyGrid.Draw(gui, trophies, _guide.Trophies);
		_statusFade.End(gui);
	}

	/// <summary>The page, sliding in when it is new: the tutorial's or the overview.</summary>
	private void DrawMiddle(ImGui gui, UiColumn middle, float line)
	{
		_rulesFade.Begin(gui);
		_paging.Begin(gui);

		try
		{
			DrawPage(gui, middle, line);
		}
		finally
		{
			_paging.End(gui);
			_rulesFade.End(gui);
		}
	}

	private void DrawPage(ImGui gui, UiColumn middle, float line)
	{
		if (_guide == null)
		{
			return;
		}

		if (OnTutorial())
		{
			_guide.Draw(gui, middle, line, _page);
			PointAtHud(_guide.Tutorial[_page]);
			return;
		}

		_guide.DrawOverview(gui, middle, line, _rulesAt);
	}

	/// <summary>Back and Next, between them a dot for each page over the box that skips the tutorial next time.</summary>
	private void DrawPaging(ImGui gui, ImRect bottom, float line)
	{
		if (!_statusFade.Shown)
		{
			return;
		}

		float height = line * _buttonLines;
		float width = bottom.W * 0.22f;
		float y = bottom.Y + (bottom.H - height) * 0.5f;

		FocusIfPending();

		if (Time.unscaledTime >= _autostartAt)
		{
			Turn(_page + 1);
			return;
		}

		if (UiWidgets.IconButton(
			    gui,
			    new ImRect(bottom.Right - width, y, width, height),
			    UiIcon.Play,
			    Counted(OnReady() ? _readyLabel : _nextLabel),
			    Color.Style.Action.Resume
		    ))
		{
			Turn(_page + 1);
		}

		DrawDots(gui, new ImRect(bottom.X + width, bottom.Center.y, bottom.W - width * 2f, height));
		DrawSkipTutorial(gui, new ImRect(bottom.X + width, y, bottom.W - width * 2f, line * _toggleLines));
		DrawBack(gui, new ImRect(bottom.X, y, width, height));
	}

	/// <summary>The level's own picture once the game has one, the mod's logo until then.</summary>
	private void DrawPicture(ImGui gui, ImRect rect)
	{
		Texture2D level = _nextLevel == null ? null : LevelThumbnails.Get(_nextLevel.LevelUid);
		Texture2D picture = level == null ? _thumbnail.Texture : level;

		if (picture == null)
		{
			gui.Canvas.Rect(rect, Color.Style.Surface.Track, rect.H * 0.05f);

			return;
		}

		gui.Image(picture, rect, true);
	}

	/// <summary>
	///     A first level you do not like goes back, and the next one the hunt already downloaded takes its place.
	///     The button says how many rerolls are left and grays out once there are none, or while one is drawn.
	/// </summary>
	private void DrawReroll(ImGui gui, ImRect rect)
	{
		bool enabled = RerollsLeft > 0 && _nextLevel != null && !_start.Task.IsCompleted;

		if (!UiWidgets.IconButton(gui, rect, UiIcon.Restart, $"{_rerollLabel} ({RerollsLeft})", Color.Style.Action.Skip, enabled))
		{
			return;
		}

		Logger.LogInfo($"LoadingOverlay: Rerolled away '{_nextLevel.Name}', {RerollsLeft - 1} rerolls left.");
		_rerollsUsed++;
		Step(_rerolling);
		_autostartAt = float.PositiveInfinity;
		_start.TrySetResult(false);
	}

	/// <summary>
	///     Start, then Reroll for a new hunt on random levels, then Adjust UI and Cancel Run, side by side in the
	///     middle.
	/// </summary>
	private void DrawStartButtons(ImGui gui, ImRect row)
	{
		if (!_statusFade.Shown || _start.Task.IsCompleted)
		{
			return;
		}

		bool reroll = OffersReroll();
		int count = reroll ? 4 : 3;

		DrawStartNow(gui, Slot(gui, row, 0, count));
		DrawAdjustUi(gui, Slot(gui, row, count - 2, count));
		DrawCancel(gui, Slot(gui, row, count - 1, count));

		if (!reroll)
		{
			return;
		}

		DrawReroll(gui, Slot(gui, row, 1, count));
	}

	/// <summary>The button that starts the hunt, there once the window is read and until the hunt goes.</summary>
	private void DrawStartNow(ImGui gui, ImRect row)
	{
		if (!_statusFade.Shown || _start.Task.IsCompleted)
		{
			return;
		}

		FocusIfPending();

		if (ReadyCheck != null)
		{
			DrawReady(gui, row, ReadyCheck.Countdown);
			return;
		}

		if (Time.unscaledTime >= _autostartAt)
		{
			Start("Autostart counted down");
			return;
		}

		if (!UiWidgets.IconButton(gui, row, UiIcon.Play, Counted(_startNow), Color.Style.Action.Resume))
		{
			return;
		}

		Start("Start was pressed");
	}

	/// <summary>The first level beside the trophies, what it waits for under them, and its buttons in the middle.</summary>
	private void DrawStartPage(ImGui gui, UiColumn body)
	{
		ImRect level = body.Row(_levelLines);
		ImRect status = body.Row(_statusLines);
		ImRect buttons = body.Row(_buttonLines);

		DrawLevelRow(gui, level);
		_statusFade.Begin(gui);
		UiText.Draw(gui, Status(), UiText.Default(gui), status, gui.Style.Layout.TextSize, 0.5f);
		DrawStartButtons(gui, buttons);
		_statusFade.End(gui);
	}

	private void DrawSubtitle(ImGui gui, UiColumn body, float text)
	{
		if (_subtitle == null)
		{
			return;
		}

		UiText.Draw(gui, _subtitle, UiText.Muted(gui), body.Row(_subtitleLines), text * 0.9f, 0f);
	}

	/// <summary>The target and the skip medal, if there is one, side by side under the name, each with its medal.</summary>
	private void DrawTimes(ImGui gui, ImRect row)
	{
		if (!_nextLevel.HasSkipMedal)
		{
			Target(gui, row, _medals.Of(_nextLevel.Goal), _nextLevel.TargetTime, MedalColours.Of(_nextLevel.Goal));
			return;
		}

		ImRect target = row.TakeLeft(row.W * 0.5f, gui.Style.Layout.Spacing, out ImRect skip);

		Target(gui, target, _medals.Of(_nextLevel.Goal), _nextLevel.TargetTime, MedalColours.Of(_nextLevel.Goal));
		Target(gui, skip, _medals.Of(_nextLevel.SkipMedal), _nextLevel.SkipTime, MedalColours.Of(_nextLevel.SkipMedal));
	}

	/// <summary>The picture. A resumed hunt's goes like the window does, should nothing happen anymore.</summary>
	private void DrawTransition(ImGui gui)
	{
		if (Visible && Done())
		{
			Hide();
			return;
		}

		Cover(gui);
	}

	private void FocusIfPending()
	{
		if (!_focusPending)
		{
			return;
		}

		_focusPending = false;
		UiFocus.FocusNext();
	}

	/// <summary>The banner on top: the mode's name and the line under it.</summary>
	private float HeadLines()
	{
		return _labelLines + _nameLines + (_subtitle == null ? 0f : _subtitleLines);
	}

	/// <summary>
	///     How tall the window is around a middle of <paramref name="middle" /> lines. It is the same on every page of
	///     the tutorial, so the window stands still and Next never moves under the mouse.
	/// </summary>
	private float Height(ImGui gui, float middle, float line)
	{
		float bottom = OnTutorial() ? _bottomLines : _levelLines + _statusLines + _buttonLines;
		float lines = HeadLines() + _gapLines * 2f + middle + _dividerLines + bottom;

		return lines * line + UiMetrics.ContentPadding(gui) + UiMetrics.Slack(gui);
	}

	/// <summary>The tutorial's tallest page, or the overview on the start page, in lines.</summary>
	private float MiddleLines(ImGui gui, float width, float line)
	{
		if (_guide == null)
		{
			return 0f;
		}

		return OnTutorial() ? _guide.TutorialLines(gui, width, line) : _guide.OverviewLines(gui, width, line);
	}

	/// <summary>
	///     A preset goes by its name with its code under it. A mode of your own goes by its code - what you would
	///     share - with the preset it came from under it.
	/// </summary>
	private void Name(Gamemode gamemode, RunSettings settings)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;
		string code = registry.CodeOf(settings);

		if (registry.All.Contains(gamemode))
		{
			_subtitle = code;
			return;
		}

		_gamemode = code;
		_subtitle = gamemode.DisplayName;
	}

	/// <summary>Only a new hunt on random levels with rerolls in its rules rerolls its first level.</summary>
	private bool OffersReroll()
	{
		RunSettings settings = Rules;

		return settings != null && settings.RandomPlaylist && settings.Rerolls > 0 && !_podium && _statusFade.Shown;
	}

	private bool OnReady()
	{
		return _guide != null && _page == _guide.Tutorial.Length - 1;
	}

	/// <summary>
	///     The round ending in the hunt's lobby: the window comes up if it is not already. The server decides how long
	///     the round end and the podium take, so it does not count down.
	/// </summary>
	private void OnRoundEnded()
	{
		if (!_armed || ActiveRun == null)
		{
			return;
		}

		_podium = true;
		Folded = false;
		Open();
		Step(_loadingLevel);
	}

	/// <summary>
	///     The hunt's lobby loading ends the picture over the menu, unless the hunt was resumed. The scene load after the podium is the
	///     game's
	///     loading screen, which takes over from the window.
	/// </summary>
	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (scene.name == _gameScene && !_continues)
		{
			_transition = false;
		}

		if (!Visible || !_podium)
		{
			return;
		}

		Logger.LogDebug("LoadingOverlay: The level is loading, closing the start window.");
		Hide();
	}

	/// <summary>Whether a page of the tutorial is up rather than the page that starts the hunt.</summary>
	private bool OnTutorial()
	{
		return _guide != null && _page < StartPage();
	}

	/// <summary>Brings the window up. Only one that was closed fades in.</summary>
	private void Open()
	{
		if (Visible)
		{
			return;
		}

		Visible = true;

		foreach (UiFadeIn fade in (UiFadeIn[])[_fade, _headerFade, _rulesFade, _levelFade, _statusFade])
		{
			fade.Restart();
		}
	}

	private bool OpenWindow(ImGui gui, ImRect rect)
	{
		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		return began;
	}

	private void PaintCover(ImGui gui)
	{
		ImRect screen = gui.Canvas.ScreenRect;
		float text = gui.Style.Layout.TextSize;
		float line = text * _lineHeight;
		float middle = screen.Y + screen.H * 0.5f;

		UiScreen.Picture(gui, screen, _background.Texture);
		UiScreen.Credit(gui, screen);
		UiText.Centre(
			gui,
			_spacedTitle,
			Color.Zeepkist.Medal.AuthorText,
			new ImRect(screen.X, middle, screen.W, line * _titleLines),
			text * _titleLines
		);
		UiText.Centre(
			gui,
			(_continues ? _continuing : _status) + Dots(),
			Color.Style.Text.Strong,
			new ImRect(screen.X, middle - line, screen.W, line),
			text
		);
	}

	/// <summary>Lights up the part of the HUD the page is about. The timer counts a few seconds down as well.</summary>
	private void PointAtHud(GuidePage page)
	{
		UiSpotlight.Shine(page.Spot, page.Colour);

		if (page.Spot != HudSpot.Timer || _beeps >= _timerBeeps || Time.unscaledTime < _turnedAt + _beepDelay + _beeps)
		{
			return;
		}

		_beeps++;
		Plugin.Instance.Services.Sounds.LastTenSeconds();
	}

	/// <summary>
	///     Asked every frame until a level is known, then kept. Before the podium the lobby still queues its own
	///     levels, so the hunt's pool names the first one.
	/// </summary>
	private void Preview()
	{
		if (_nextLevel != null)
		{
			return;
		}

		_nextLevel = _podium ? NextLevelView.From(ActiveRun) : NextLevelView.FirstOf(ActiveRun);
	}

	/// <summary>The window is back in view, so the focus and Autostart begin anew.</summary>
	private void Refresh()
	{
		_focusPending = true;
		_autostartAt = AutostartAt();
		UiFocus.Reset();
	}

	private void Start(string reason)
	{
		if (_start.Task.IsCompleted)
		{
			return;
		}

		Logger.LogInfo($"LoadingOverlay: {reason}, going to the first level.");
		_hideAt = Time.unscaledTime + _maxSeconds;
		_start.TrySetResult(true);
	}

	/// <summary>The page that starts the hunt: after every page of the tutorial.</summary>
	private int StartPage()
	{
		return _guide.Tutorial.Length;
	}

	/// <summary>The wait for Start, and what the mod is doing otherwise.</summary>
	private string Status()
	{
		if (WaitsForPlayer())
		{
			return ReadyCheck?.Status(Plugin.Instance.Services.Duel.Rivals) ?? _whenReady;
		}

		return _status + Dots();
	}

	/// <summary>
	///     Who clicks through every page without reading does not want the tutorial, so it is off from now on, with a
	///     message that says so.
	/// </summary>
	private void SwitchOffIfRushed()
	{
		ConfigEntry<bool> showTutorial = Plugin.Instance.MyConfig.ShowTutorial;
		float reading = (_guide.Tutorial.Length - 1) * _rushedPageSeconds;

		if (OnTutorial() || !showTutorial.Value || _firstPageLeftAt == null)
		{
			return;
		}

		if (Time.unscaledTime - _firstPageLeftAt.Value > reading)
		{
			return;
		}

		showTutorial.Value = false;
		FrogNotification.Info(_rushedMessage, _rushedMessageSeconds);
		Logger.LogInfo("LoadingOverlay: The tutorial was clicked through, Show Tutorial is off now.");
	}

	/// <summary>A window waiting for the player to read is not stuck, so it does not time out.</summary>
	private bool TimedOut()
	{
		if (Time.unscaledTime <= _hideAt || WaitsForPlayer())
		{
			return false;
		}

		Logger.LogWarning($"LoadingOverlay: '{_status}' has been up for {_maxSeconds:0} seconds. Standing down.");

		return true;
	}

	/// <summary>
	///     Shows another page: it slides in, and the controller's focus starts on its first button. Forward, Autostart
	///     counts down anew on it; back, the page is being read, so the countdown stops.
	/// </summary>
	private void Turn(int page)
	{
		bool back = page < _page;

		if (_page == 0)
		{
			_firstPageLeftAt ??= Time.unscaledTime;
		}

		_page = Mathf.Clamp(page, 0, StartPage());
		_rulesAt = Time.unscaledTime;
		_turnedAt = Time.unscaledTime;
		_beeps = 0;
		_focusPending = true;
		_paging.Restart(back);
		_autostartAt = back ? float.PositiveInfinity : AutostartAt();
		SwitchOffIfRushed();
	}

	private void Unfold(bool clicked)
	{
		if (!clicked)
		{
			return;
		}

		Folded = false;
		Plugin.Instance.Services.PauseMenu.Close();
		Refresh();
	}

	/// <summary>The window waits for Start until it is pressed. The podium does not wait for anyone.</summary>
	private bool WaitsForPlayer()
	{
		return !_podium && !_start.Task.IsCompleted;
	}
}
