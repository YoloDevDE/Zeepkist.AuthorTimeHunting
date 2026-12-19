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

	private const string _loadingLevel = "Loading the level";

	private const string _whenReady = "Start when you are ready";

	private const string _startNow = "Start";

	private const string _resumeNow = "Resume";

	/// <summary>The scene the hunt's lobby plays in. Its first load ends the picture shown over the menu.</summary>
	private const string _gameScene = "GameScene";

	private const float _widthFraction = 0.62f;
	private const float _minWidth = 900f;
	private const float _maxWidth = 1320f;

	private const float _lineHeight = 1.9f;

	/// <summary>
	///     Heights in lines: the header's label, the mode's name, the gaps, the hairline, the bottom row and the
	///     Quick Reset box under it.
	/// </summary>
	private const float _labelLines = 0.75f;

	private const float _nameLines = 1.6f;
	private const float _gapLines = 0.45f;
	private const float _dividerLines = 0.6f;
	private const float _bottomLines = 2.6f;
	private const float _quickResetLines = 0.7f;

	private const string _quickResetLabel = "Quick Reset - after an author time, respawn for the next level";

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

	/// <summary>How long the podium runs for - the one wait with a fixed length, so it is counted down.</summary>
	private const float _podiumSeconds = 8f;

	/// <summary>How long the window waits, once all of it has faded in, before the hunt goes to its first level.</summary>
	private const float _startSeconds = 7f;

	/// <summary>The same wait for the first hunt of a session, long enough to read the guide. Start skips it.</summary>
	private const float _firstStartSeconds = 15f;

	private static readonly string _spacedTitle = UiScreen.Spaced(_title);

	/// <summary>The four dot counts the animation cycles through, so no draw builds a string.</summary>
	private static readonly string[] _dotSteps = ["", ".", "..", "..."];

	private readonly AthImage _background;

	/// <summary>Comes in last, after the Run Bar, the Level Card and the splits, one part after the other.</summary>
	private readonly UiFadeIn _fade = new(4f);

	private readonly UiFadeIn _levelFade = new(5.2f);

	private readonly MedalArt _medals;

	private readonly UiFadeIn _rulesFade = new(4.6f);

	private readonly UiFadeIn _statusFade = new(5.8f);

	private readonly AthImage _thumbnail;

	/// <summary>
	///     Set from the start of a hunt until its first level loads. While set, the podium brings the window up even
	///     when the lobby never had a round start to open it.
	/// </summary>
	private bool _armed;

	private float _countdownEnd;

	private string _description = "";

	private string _duration = "";

	/// <summary>
	///     Set once a hunt was started from this window. The first one of a session counts down longer, so the guide
	///     can be read; from then on the window counts down the short wait.
	/// </summary>
	private bool _explained;

	private string _gamemode = "";

	/// <summary>The guide to the run about to start.</summary>
	private StartGuide _guide;

	private float _hideAt;

	private bool _mouseOverWindow;

	/// <summary>The hunt's first level, once there is one to name.</summary>
	private NextLevelView _next;

	/// <summary>Set when the podium starts. From here the countdown runs.</summary>
	private bool _podium;

	/// <summary>The run picked back up, in place of the guide. Null for a new run.</summary>
	private ResumeBrief _resume;

	/// <summary>
	///     Finished once the hunt may go to its first level. See <see cref="WaitForStartAsync" />. The waiting state
	///     goes on next frame rather than in the middle of this window's draw.
	/// </summary>
	private TaskCompletionSource<bool> _start = new(TaskCreationOptions.RunContinuationsAsynchronously);

	/// <summary>When the countdown to the first level runs out. Zero until everything has faded in.</summary>
	private float _startAt;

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
		_next = null;
		_status = message;
		_countdownEnd = 0f;
		_startAt = 0f;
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
		_countdownEnd = 0f;
		_hideAt = Time.unscaledTime + _maxSeconds;

		Logger.LogInfo($"LoadingOverlay: {label}");
	}

	/// <summary>
	///     The gamemode and the guide to it. A run to <paramref name="resume" /> shows where it was left and the
	///     time it has left instead.
	/// </summary>
	public void ShowWelcome(IGamemode gamemode, RunSnapshot resume)
	{
		_gamemode = gamemode.DisplayName;

		if (resume == null)
		{
			RunSettings settings = gamemode.CreateSettings();

			_description = gamemode.Description;
			_duration = settings.Timed ? TimeFormatter.FormatDuration(settings.DurationMs) : "No clock";
			_guide = new StartGuide(settings, _medals);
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
		Logger.LogInfo("LoadingOverlay: Opening the start window.");
	}

	/// <summary>
	///     Finishes when the player is ready for the first level: the countdown ran out, Start now was pressed, or
	///     the window went.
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
		_next = null;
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

	/// <summary>The first hunt of a session and every resume wait to be read.</summary>
	private bool WaitsForPlayer()
	{
		return (!_explained || _resume != null) && !_podium && !_start.Task.IsCompleted;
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
	///     The round ending in the hunt's lobby is the podium starting: the window comes up if it is not already,
	///     and counts down.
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
		CountdownTo(_podiumSeconds);
	}

	/// <summary>The status counts down instead of waiting, once the mod knows how long is left.</summary>
	private void CountdownTo(float seconds)
	{
		_countdownEnd = Time.unscaledTime + seconds;
	}

	/// <summary>
	///     Asked every frame until a level is known, then kept. Before the podium the lobby still queues its own
	///     levels, so the hunt's pool names the first one.
	/// </summary>
	private void Preview()
	{
		if (_next != null)
		{
			return;
		}

		_next = _podium ? NextLevelView.From(ActiveRun) : NextLevelView.FirstOf(ActiveRun);
	}

	private void Draw(ImGui gui)
	{
		Preview();

		float text = gui.Style.Layout.TextSize;
		float line = text * _lineHeight;
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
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
			DrawContent(gui, new UiColumn(gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetLayoutHeight()), line));
		}
		finally
		{
			gui.EndWindow();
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

	/// <summary>Every row of the window, in lines.</summary>
	private float Lines()
	{
		float head = _labelLines + _nameLines + 1f;

		return head + _gapLines * 2f + MiddleLines() + _dividerLines + _bottomLines + _quickResetLines;
	}

	/// <summary>The guide, or for a resume its brief, in lines.</summary>
	private float MiddleLines()
	{
		if (_resume != null)
		{
			return _resume.Lines;
		}

		return _guide == null ? 0f : _guide.Lines;
	}

	/// <summary>
	///     The gamemode, its guide or the resume's brief, then the first level and the start at the bottom, each
	///     after the one before. A resume has shown its level already, so the start takes the whole bottom row.
	/// </summary>
	private void DrawContent(ImGui gui, UiColumn body)
	{
		_fade.Begin(gui);
		DrawHeader(gui, body);
		_fade.End(gui);

		body.Space(_gapLines);

		_rulesFade.Begin(gui);
		_guide?.Draw(gui, body);
		_resume?.Draw(gui, body);
		_rulesFade.End(gui);

		body.Space(_gapLines);

		UiScreen.Rule(gui, body.Row(_dividerLines), Color.Zeepkist.Medal.Author);
		ImRect bottom = body.Row(_bottomLines);
		ImRect start = _resume == null ? DrawFirstLevel(gui, bottom) : bottom;

		_statusFade.Begin(gui);
		DrawStart(gui, start);
		DrawQuickReset(gui, body.Row(_quickResetLines));
		_statusFade.End(gui);

		CountDownToStart();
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

	/// <summary>The mode's name big, the clock it gives at its right, and what the mode is about under both.</summary>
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

		if (UiWidgets.Button(gui, row, _resume == null ? _startNow : _resumeNow))
		{
			Start("Start was pressed");
		}
	}

	/// <summary>Quick Reset, to choose before the first level. The pause menu and the ATH Menu change the same setting.</summary>
	private void DrawQuickReset(ImGui gui, ImRect row)
	{
		if (!_statusFade.Shown)
		{
			return;
		}

		ConfigEntry<bool> quickReset = Plugin.Instance.MyConfig.QuickReset;
		bool value = quickReset.Value;

		if (!gui.Checkbox(ref value, _quickResetLabel.AsSpan(), row))
		{
			return;
		}

		quickReset.Value = value;
	}

	/// <summary>The countdown starts once the last part has faded in, and lets the hunt go when it runs out.</summary>
	private void CountDownToStart()
	{
		if (_startAt <= 0f && _statusFade.Shown)
		{
			_startAt = Time.unscaledTime + (WaitsForPlayer() ? _firstStartSeconds : _startSeconds);
		}

		if (_startAt > 0f && Time.unscaledTime >= _startAt)
		{
			Start("The countdown ran out");
		}
	}

	private void Start(string reason)
	{
		if (_start.Task.IsCompleted)
		{
			return;
		}

		Logger.LogInfo($"LoadingOverlay: {reason}, going to the first level.");
		_explained = true;
		_start.TrySetResult(true);
	}

	/// <summary>The first level's name and author, under a label that says which level it is.</summary>
	private void DrawLevel(ImGui gui, ImRect block)
	{
		float text = gui.Style.Layout.TextSize;
		UiColumn side = new(block, block.H / _bottomLines);

		UiText.Draw(gui, _firstLevel, UiText.Muted(gui), side.Row(0.6f), text * 0.75f, 0f);

		if (_next == null)
		{
			UiText.Left(gui, _pickingLevel + Dots(), UiText.Muted(gui), side.Row(1f));

			return;
		}

		UiText.Draw(gui, _next.Name, Color.Style.Text.LevelName, side.Row(1.1f), text * _levelNameSize, 0f);
		UiText.Draw(gui, "by " + _next.Author, Color.Style.Text.AuthorName, side.Row(0.8f), text * 0.9f, 0f);
	}

	/// <summary>The two times to beat, each with its medal.</summary>
	private void DrawTimes(ImGui gui, ImRect block)
	{
		if (_next == null)
		{
			return;
		}

		UiColumn column = new(block, block.H / _bottomLines);

		column.Space(0.3f);
		Target(gui, column.Row(1f), _medals.Of(_next.Goal), _next.TargetTime, Color.Zeepkist.Medal.AuthorText);
		Target(gui, column.Row(1f), _medals.Of(_next.SkipMedal), _next.SkipTime, Color.Zeepkist.Medal.Gold);
	}

	/// <summary>A medal and the time it stands for, beside it.</summary>
	private static void Target(ImGui gui, ImRect row, Texture2D medal, string value, Color32 colour)
	{
		float icon = row.H * 1.3f;

		UiWidgets.Medal(gui, new ImRect(row.X, row.Y, row.H, row.H), medal, colour);
		UiText.Left(gui, value, colour, new ImRect(row.X + icon, row.Y, row.W - icon, row.H));
	}

	/// <summary>
	///     The seconds left while the podium runs, the seconds left to the start before that, and what the mod is
	///     doing otherwise.
	/// </summary>
	private string Status()
	{
		int podium = Mathf.CeilToInt(_countdownEnd - Time.unscaledTime);

		if (_countdownEnd > 0f && podium > 0)
		{
			return $"Loading the level in {podium}";
		}

		int start = Mathf.CeilToInt(_startAt - Time.unscaledTime);

		if (_startAt > 0f && start > 0 && !_start.Task.IsCompleted)
		{
			return $"Starting in {start}";
		}

		if (WaitsForPlayer())
		{
			return _whenReady;
		}

		return _status + Dots();
	}

	/// <summary>The level's own picture once the game has one, the mod's logo until then.</summary>
	private void DrawPicture(ImGui gui, ImRect rect)
	{
		Texture2D level = _next == null ? null : LevelThumbnails.Get(_next.LevelUid);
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
