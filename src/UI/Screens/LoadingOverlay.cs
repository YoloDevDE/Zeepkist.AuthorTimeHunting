using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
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

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The start of a hunt. Until the hunt's lobby loads, the mod's picture with what the mod is doing, so the
///     menu behind it never looks stuck. Then the Start Window in the middle of the screen, over the lobby: the
///     gamemode first, then its <see cref="StartGuide" />, then the hunt's first level and the Start button. A
///     resumed run shows its <see cref="ResumeBrief" /> instead of the guide and the first level. The first hunt of a
///     session waits longer before it goes on its own, and so does every resume. The window goes when the game's own
///     loading screen takes over.
/// </summary>
public class LoadingOverlay : IZeepGUIDrawer, IDisposable
{
	private const string _windowTitle = "ATH Start";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const string _title = "AUTHOR TIME HUNTING";

	private const string _gamemodeLabel = "GAMEMODE";

	private const string _resumeLabel = "RESUME";

	private const string _resumeDescription = "Pick up where you left off. The time you were away did not count.";

	private const string _firstLevel = "FIRST LEVEL";

	private const string _pickingLevel = "Picking the level";

	private const string _loadingLevel = "Good luck, have fun - starting the next level";

	private const string _whenReady = "Start when you are ready";

	private const string _startNow = "Start";

	private const string _nextLabel = "Next";

	private const string _backLabel = "Back";

	private const string _resumeNow = "Resume";

	/// <summary>The scene the hunt's lobby plays in. Its first load ends the picture shown over the menu.</summary>
	private const string _gameScene = "GameScene";

	private const float _widthFraction = 0.62f;
	private const float _minWidth = 900f;
	private const float _maxWidth = 1320f;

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

	private const string _skipTutorialLabel = "Skip the tutorial next time - bring it back any time in the settings";

	/// <summary>How tall the buttons of the bottom row are, in lines.</summary>
	private const float _buttonLines = 1.3f;

	/// <summary>How tall the mod's name is on the cover over the menu, in lines.</summary>
	private const float _titleLines = 1.4f;

	/// <summary>How much of the header the clock takes, at its right.</summary>
	private const float _clockShare = 0.2f;

	/// <summary>How the bottom row is shared out after the level's picture: the level, its times, the start.</summary>
	private const float _infoShare = 0.42f;

	private const float _timesShare = 0.26f;

	private const float _thumbnailAspect = 16f / 9f;

	private const float _levelNameSize = 1.2f;

	private const float _dotsPerSecond = 2f;

	/// <summary>
	///     Thirty seconds of no progress at all - every step resets the clock. Past that something has gone wrong,
	///     and the window must not stay behind.
	/// </summary>
	private const float _maxSeconds = 30f;


	private static readonly string _spacedTitle = UiScreen.Spaced(_title);

	/// <summary>The four dot counts the animation cycles through, so no draw builds a string.</summary>
	private static readonly string[] _dotSteps = ["", ".", "..", "..."];

	private readonly AthImage _background;

	/// <summary>
	///     The window comes in first, with the Run Bar and the Level Card around it. Its parts follow it one after
	///     the other: the header, the page, the level, the buttons.
	/// </summary>
	private readonly UiFadeIn _fade = new(0f);

	private readonly UiFadeIn _headerFade = new(0.3f);

	private readonly UiFadeIn _levelFade = new(0.9f);

	private readonly MedalArt _medals;

	/// <summary>A new page slides in from the right.</summary>
	private readonly UiSlideIn _paging = new();

	private readonly UiFadeIn _rulesFade = new(0.6f);

	private readonly UiFadeIn _statusFade = new(1.2f);

	private readonly AthImage _thumbnail;

	/// <summary>
	///     Set from the start of a hunt until its first level loads. While set, the podium brings the window up even
	///     when the lobby never had a round start to open it.
	/// </summary>
	private bool _armed;

	private string _description = "";

	private string _duration = "";

	/// <summary>The next button drawn takes the controller's focus: the page just changed.</summary>
	private bool _focusPending;

	private string _gamemode = "";

	/// <summary>The guide to the run about to start.</summary>
	private StartGuide _guide;

	private float _hideAt;

	/// <summary>The middle of the window in lines, measured with its height: the tallest page, or the resume's brief.</summary>
	private float _middleLines;

	private bool _mouseOverWindow;

	/// <summary>The hunt's first level, once there is one to name.</summary>
	private NextLevelView _nextLevel;

	/// <summary>The tutorial page shown. One past its last page is the overview that starts the hunt.</summary>
	private int _page;

	/// <summary>Set when the podium starts. From here the countdown runs.</summary>
	private bool _podium;

	/// <summary>The run picked back up, in place of the guide. Null for a new run.</summary>
	private ResumeBrief _resume;

	/// <summary>
	///     Finished once the hunt may go to its first level. See <see cref="WaitForStartAsync" />. The waiting state
	///     goes on next frame rather than in the middle of this window's draw.
	/// </summary>
	private TaskCompletionSource<bool> _start = new(TaskCreationOptions.RunContinuationsAsynchronously);

	/// <summary>What the mod is doing right now.</summary>
	private string _status = "";

	/// <summary>Set while the mod's picture covers the menu, from the start until the hunt's lobby loads.</summary>
	private bool _transition;

	public LoadingOverlay(AthImage thumbnail, AthImage background, MedalArt medals)
	{
		_thumbnail = thumbnail;
		_background = background;
		_medals = medals;
		RacingApi.RoundEnded += OnRoundEnded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	public bool Visible { get; private set; }

	/// <summary>
	///     The hunt this window is waiting for. The window is only drawn once there is one, so it comes in after
	///     the run's own HUD.
	/// </summary>
	public AthController ActiveRun { get; set; }

	public void Dispose()
	{
		RacingApi.RoundEnded -= OnRoundEnded;
		SceneManager.sceneLoaded -= OnSceneLoaded;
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
			Cover(gui);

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

		if (ActiveRun == null)
		{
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

	/// <summary>A hunt starts getting ready: the mod's picture covers the menu until the lobby loads or <see cref="Reveal" />.</summary>
	public void Show(string message)
	{
		_armed = true;
		_transition = true;
		_podium = false;
		_nextLevel = null;
		_status = message;
		_start.TrySetResult(true);
		_start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		Visible = false;
		Logger.LogInfo($"LoadingOverlay: {message}");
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

	/// <summary>
	///     The gamemode and the guide to it. A run to <paramref name="resume" /> shows where it was left and the
	///     time it has left instead.
	/// </summary>
	public void ShowWelcome(Gamemode gamemode, RunSnapshot resume)
	{
		_gamemode = gamemode.DisplayName;

		if (resume == null)
		{
			RunSettings settings = gamemode.CreateSettings();

			_description = gamemode.Description;
			_duration = settings.Timed ? TimeFormatter.FormatDuration(settings.DurationMs) : "No clock";
			_guide = new StartGuide(settings, gamemode.Description, _medals);
			_page = Plugin.Instance.MyConfig.SkipTutorial.Value ? _guide.Tutorial.Length : 0;
			_resume = null;
			return;
		}

		_description = _resumeDescription;
		_duration = TimeFormatter.FormatDuration((int)resume.ClockMs);
		_guide = null;
		_resume = new ResumeBrief(resume, _medals);
	}

	/// <summary>The hunt's lobby stands, so the window opens over it.</summary>
	public void Reveal()
	{
		if (!_armed)
		{
			return;
		}

		_transition = false;
		Visible = true;
		_hideAt = Time.unscaledTime + _maxSeconds;
		_focusPending = true;
		UiFocus.Reset();
		Logger.LogInfo("LoadingOverlay: Opening the start window.");
	}

	/// <summary>
	///     Finishes when the player is ready for the first level: Start was pressed, or the window went.
	/// </summary>
	public Task WaitForStartAsync()
	{
		return _armed ? _start.Task : Task.CompletedTask;
	}

	public void Hide()
	{
		_start.TrySetResult(true);
		Visible = false;
		_armed = false;
		_transition = false;
		_guide = null;
		_resume = null;
		_gamemode = "";
		_status = "";
		_nextLevel = null;
	}

	/// <summary>
	///     Two ways this window ends early: the hunt got its level, or nothing has happened for long enough that
	///     nothing is going to. Escape is not one - it opens the game's own menu, and closing the window would start
	///     the hunt. Start now is how to skip the wait.
	/// </summary>
	private bool Done()
	{
		if (ActiveRun?.Ctx.CurrentLevel != null)
		{
			return true;
		}

		return TimedOut();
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

	/// <summary>The window waits for Start until it is pressed. The podium does not wait for anyone.</summary>
	private bool WaitsForPlayer()
	{
		return !_podium && !_start.Task.IsCompleted;
	}

	/// <summary>
	///     The hunt's lobby loading ends the picture over the menu. The scene load after the podium is the game's
	///     loading screen, which takes over from the window.
	/// </summary>
	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (scene.name == _gameScene)
		{
			_transition = false;
		}

		if (!Visible || !_podium)
		{
			return;
		}

		Logger.LogInfo("LoadingOverlay: The level is loading, closing the start window.");
		Hide();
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
		Visible = true;
		Step(_loadingLevel);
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

	private void Draw(ImGui gui)
	{
		Preview();

		float text = gui.Style.Layout.TextSize;
		float line = text * _lineHeight;
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float inner = width - gui.Style.Window.ContentPadding.Horizontal - gui.Style.Layout.Spacing * 2f;
		_middleLines = MiddleLines(gui, inner, line);

		float height = Lines() * line + UiMetrics.ContentPadding(gui) + UiMetrics.Slack(gui);

		ImRect screen = gui.Canvas.SafeScreenRect;
		ImRect rect = new(screen.Left + (screen.W - width) * 0.5f, screen.Bottom + (screen.H - height) * 0.5f, width,
			height);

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
		}
		finally
		{
			UiFocus.End(gui);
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

	/// <summary>The mod's picture over the whole screen, its name and what it is doing, until the lobby loads.</summary>
	private void Cover(ImGui gui)
	{
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Logger.LogInfo("LoadingOverlay: Picture dismissed with Escape.");
			_transition = false;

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

	private void PaintCover(ImGui gui)
	{
		ImRect screen = gui.Canvas.ScreenRect;
		float text = gui.Style.Layout.TextSize;
		float line = text * _lineHeight;
		float middle = screen.Y + screen.H * 0.5f;

		UiScreen.Picture(gui, screen, _background.Texture);
		UiText.Centre(gui, _spacedTitle, Color.Zeepkist.Medal.AuthorText,
			new ImRect(screen.X, middle, screen.W, line * _titleLines), text * _titleLines);
		UiText.Centre(gui, _status + Dots(), Color.Style.Text.Strong, new ImRect(screen.X, middle - line, screen.W, line),
			text);
	}

	/// <summary>Every row of the window, in lines. The guide's text is as tall as the window's width makes it.</summary>
	private float Lines()
	{
		float head = _labelLines + _nameLines + (_guide == null ? 1f : 0f);

		return head + _gapLines * 2f + _middleLines + _dividerLines + _bottomLines + _toggleLines;
	}

	/// <summary>The guide's tallest page, or for a resume its brief, in lines.</summary>
	private float MiddleLines(ImGui gui, float width, float line)
	{
		if (_resume != null)
		{
			return _resume.Lines;
		}

		return _guide == null ? 0f : _guide.Lines(gui, width, line);
	}

	/// <summary>
	///     The gamemode, then the tutorial's page, the overview or the resume's brief, then at the bottom the way
	///     on: Back and Next through the tutorial, or the first level and Start.
	/// </summary>
	private void DrawContent(ImGui gui, UiColumn body)
	{
		float line = gui.Style.Layout.TextSize * _lineHeight;

		_headerFade.Begin(gui);
		DrawHeader(gui, body);
		_headerFade.End(gui);

		body.Space(_gapLines);
		DrawMiddle(gui, new UiColumn(body.Row(_middleLines), line), line);
		body.Space(_gapLines);

		UiScreen.Rule(gui, body.Row(_dividerLines), Color.Zeepkist.Medal.Author);
		ImRect bottom = body.Row(_bottomLines);
		ImRect box = body.Row(_toggleLines);

		if (OnTutorial())
		{
			_statusFade.Begin(gui);
			DrawPaging(gui, bottom, line);
			_statusFade.End(gui);

			return;
		}

		ImRect start = _resume == null ? DrawFirstLevel(gui, bottom) : bottom;

		_statusFade.Begin(gui);
		DrawStart(gui, start);
		DrawBottomBox(gui, box, line);
		_statusFade.End(gui);
	}

	/// <summary>The page, sliding in when it is new: the tutorial's, the overview, or the resume's brief.</summary>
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
			_resume?.Draw(gui, middle);
			return;
		}

		_guide.Draw(gui, middle, line, OnTutorial() ? _guide.Tutorial[_page] : _guide.Overview);
	}

	/// <summary>Whether a tutorial page is up, rather than the page that starts the hunt.</summary>
	private bool OnTutorial()
	{
		return _guide != null && _page < _guide.Tutorial.Length;
	}

	/// <summary>Back and Next through the tutorial, a dot for each page between them. B goes back too.</summary>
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

		if (UiWidgets.IconButton(gui, new ImRect(bottom.Right - width, y, width, height), UiIcon.Play, _nextLabel,
			    Color.Style.Action.Resume))
		{
			Turn(_page + 1);
		}

		DrawDots(gui, new ImRect(bottom.X + width, y, bottom.W - width * 2f, height));
		DrawBack(gui, new ImRect(bottom.X, y, width, height));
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

	/// <summary>A dot for every page and the overview, the page shown in its color.</summary>
	private void DrawDots(ImGui gui, ImRect rect)
	{
		int count = _guide.Tutorial.Length + 1;
		float step = rect.H * 0.6f;
		float x = rect.Center.x - step * (count - 1) * 0.5f;

		for (int page = 0; page < count; page++)
		{
			bool shown = page == _page;
			Color32 colour = shown ? Color.Style.Action.Resume : UiText.Muted(gui);

			gui.Canvas.Circle(new Vector2(x + step * page, rect.Center.y), rect.H * (shown ? 0.14f : 0.09f), colour);
		}
	}

	/// <summary>Shows another page: it slides in, and the controller's focus starts on its first button.</summary>
	private void Turn(int page)
	{
		_page = Mathf.Clamp(page, 0, _guide.Tutorial.Length);
		_focusPending = true;
		_paging.Restart();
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

	/// <summary>
	///     Under Start: the box that skips the tutorial next time, with Back to the tutorial beside it. A resume has
	///     neither. B goes back too.
	/// </summary>
	private void DrawBottomBox(ImGui gui, ImRect row, float line)
	{
		if (_guide == null || !_statusFade.Shown)
		{
			return;
		}

		float width = row.W * 0.18f;

		DrawToggle(gui, new ImRect(row.X, row.Y, row.W - width, row.H), Plugin.Instance.MyConfig.SkipTutorial,
			_skipTutorialLabel);

		bool pressed = UiWidgets.IconButton(gui, new ImRect(row.Right - width, row.Y, width, row.H), UiIcon.Back,
			_backLabel, Color.Style.Action.Restart);

		if (!pressed && !UiFocus.Cancelled)
		{
			return;
		}

		Turn(_guide.Tutorial.Length - 1);
	}

	/// <summary>The first level's picture, name and times along the bottom row. Returns the room left for the start.</summary>
	private ImRect DrawFirstLevel(ImGui gui, ImRect bottom)
	{
		float picture = bottom.H * _thumbnailAspect;
		float gap = gui.Style.Layout.Spacing * 4f;
		float rest = bottom.W - picture - gap * 3f;
		float info = rest * _infoShare;
		float times = rest * _timesShare;

		_levelFade.Begin(gui);
		DrawPicture(gui, new ImRect(bottom.X, bottom.Y, picture, bottom.H));
		DrawLevel(gui, new ImRect(bottom.X + picture + gap, bottom.Y, info, bottom.H));
		DrawTimes(gui, new ImRect(bottom.X + picture + info + gap * 2f, bottom.Y, times, bottom.H));
		_levelFade.End(gui);

		return new ImRect(bottom.Right - (rest - info - times), bottom.Y, rest - info - times, bottom.H);
	}

	/// <summary>
	///     The mode's name big and the clock it gives at its right. What the mode is about goes under both, unless
	///     the guide's Object of the Hunt says it.
	/// </summary>
	private void DrawHeader(ImGui gui, UiColumn body)
	{
		float text = gui.Style.Layout.TextSize;
		ImRect name = body.Row(_nameLines + _labelLines);
		float clock = name.W * _clockShare;

		string label = _resume == null ? _gamemodeLabel : _resumeLabel;

		UiText.Draw(gui, _title + "  -  " + label, UiText.Muted(gui),
			new ImRect(name.X, name.Top - name.H * 0.3f, name.W - clock, name.H * 0.3f), text * _labelLines, 0f);
		UiText.Draw(gui, _gamemode, Color.Style.Text.Strong, new ImRect(name.X, name.Y, name.W - clock, name.H * 0.7f),
			text * _nameLines, 0f);
		DrawClock(gui, new ImRect(name.Right - clock, name.Y + name.H * 0.1f, clock, name.H * 0.8f));

		if (_guide != null)
		{
			return;
		}

		UiText.Draw(gui, _description, UiText.Default(gui), body.Row(1f), text, 0f);
	}

	/// <summary>The time the run starts with, on a tile with a stopwatch.</summary>
	private void DrawClock(ImGui gui, ImRect rect)
	{
		float pad = rect.H * 0.15f;
		float icon = rect.H - pad * 2f;

		gui.Canvas.Rect(rect, Color.Style.Surface.Tile, pad);
		UiIcons.Draw(gui, new ImRect(rect.X + pad, rect.Y + pad, icon, icon), UiIcon.Stopwatch,
			Color.Style.Status.Good);
		UiText.Draw(gui, _duration, Color.Style.Status.Good, new ImRect(rect.X + icon + pad * 2f, rect.Y,
			rect.W - icon - pad * 3f, rect.H), rect.H * 0.6f, 0.5f);
	}

	/// <summary>What the window is waiting for, and the button that starts the hunt under it.</summary>
	private void DrawStart(ImGui gui, ImRect block)
	{
		float text = gui.Style.Layout.TextSize;
		float line = block.H / _bottomLines;

		UiText.Draw(gui, Status(), UiText.Default(gui), new ImRect(block.X, block.Top - line, block.W, line), text, 1f);
		DrawStartNow(gui, new ImRect(block.X, block.Y + line * 0.1f, block.W, line * 1.3f));
	}

	/// <summary>The button that starts the hunt, there once the window is read and until the hunt goes.</summary>
	private void DrawStartNow(ImGui gui, ImRect row)
	{
		if (!_statusFade.Shown || _start.Task.IsCompleted)
		{
			return;
		}

		FocusIfPending();

		if (!UiWidgets.IconButton(gui, row, UiIcon.Play, _resume == null ? _startNow : _resumeNow,
			    Color.Style.Action.Resume))
		{
			return;
		}

		Start("Start was pressed");
	}

	/// <summary>
	///     A setting to choose before the first level. The ATH Menu changes the same setting. With the controller, A
	///     flips it.
	/// </summary>
	private void DrawToggle(ImGui gui, ImRect row, ConfigEntry<bool> setting, string label)
	{
		if (!_statusFade.Shown)
		{
			return;
		}

		bool value = setting.Value;
		uint id = gui.GetNextControlId();

		UiFocus.Register(id, row);

		if (!gui.Checkbox(ref value, label.AsSpan(), row) && !UiFocus.Accepted(id))
		{
			return;
		}

		setting.Value = !setting.Value;
	}

	private void Start(string reason)
	{
		if (_start.Task.IsCompleted)
		{
			return;
		}

		Logger.LogInfo($"LoadingOverlay: {reason}, going to the first level.");
		_start.TrySetResult(true);
	}

	/// <summary>The first level's name and author, under a label that says which level it is.</summary>
	private void DrawLevel(ImGui gui, ImRect block)
	{
		float text = gui.Style.Layout.TextSize;
		UiColumn side = new(block, block.H / _bottomLines);

		UiText.Draw(gui, _firstLevel, UiText.Muted(gui), side.Row(0.6f), text * 0.75f, 0f);

		if (_nextLevel == null)
		{
			UiText.Left(gui, _pickingLevel + Dots(), UiText.Muted(gui), side.Row(1f));

			return;
		}

		UiText.Draw(gui, _nextLevel.Name, Color.Style.Text.LevelName, side.Row(1.1f), text * _levelNameSize, 0f);
		UiText.Draw(gui, "by " + _nextLevel.Author, Color.Style.Text.AuthorName, side.Row(0.8f), text * 0.9f, 0f);
	}

	/// <summary>The two times to beat, each with its medal.</summary>
	private void DrawTimes(ImGui gui, ImRect block)
	{
		if (_nextLevel == null)
		{
			return;
		}

		UiColumn column = new(block, block.H / _bottomLines);

		column.Space(0.3f);
		Target(gui, column.Row(1f), _medals.Of(_nextLevel.Goal), _nextLevel.TargetTime, Color.Zeepkist.Medal.AuthorText);
		Target(gui, column.Row(1f), _medals.Of(_nextLevel.SkipMedal), _nextLevel.SkipTime, Color.Zeepkist.Medal.Gold);
	}

	/// <summary>A medal and the time it stands for, beside it.</summary>
	private static void Target(ImGui gui, ImRect row, Texture2D medal, string value, Color32 colour)
	{
		float icon = row.H * 1.3f;

		UiWidgets.Medal(gui, new ImRect(row.X, row.Y, row.H, row.H), medal, colour);
		UiText.Left(gui, value, colour, new ImRect(row.X + icon, row.Y, row.W - icon, row.H));
	}

	/// <summary>The wait for Start, and what the mod is doing otherwise.</summary>
	private string Status()
	{
		if (WaitsForPlayer())
		{
			return _whenReady;
		}

		return _status + Dots();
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

	private static string Dots()
	{
		return _dotSteps[(int)(Time.unscaledTime * _dotsPerSecond) % _dotSteps.Length];
	}
}
