using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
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
///     hunt's first level with its picture and times, the rules of the run, what the mod is doing and the countdown.
///     The hunt only goes to its first level once that countdown has run out or the player pressed Start now. The
///     window goes when the game's own loading screen takes over.
/// </summary>
public class LoadingOverlay : IZeepGUIDrawer, IDisposable
{
	private const string _windowTitle = "ATH Start";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const string _welcome = "WELCOME TO";

	private const string _title = "AUTHOR TIME HUNTING";

	private const string _goodLuck = "Good luck, have fun!";

	private const string _pickingLevel = "Picking the level";

	private const string _loadingLevel = "Loading the level";

	private const string _startNow = "Start now";

	/// <summary>The scene the hunt's lobby plays in. Its first load ends the picture shown over the menu.</summary>
	private const string _gameScene = "GameScene";

	private const float _widthFraction = 0.42f;
	private const float _minWidth = 620f;
	private const float _maxWidth = 900f;

	private const float _lineHeight = 1.9f;

	private const float _welcomeLines = 0.8f;
	private const float _titleLines = 1.4f;
	private const float _dividerLines = 0.6f;
	private const float _gapLines = 0.3f;
	private const float _ruleLines = 0.8f;
	private const float _statusGapLines = 0.4f;
	private const float _countdownLines = 1.6f;
	private const float _buttonLines = 1f;

	/// <summary>How much of the window's width the Start now button takes.</summary>
	private const float _buttonWidth = 0.3f;

	/// <summary>The two rules every mode shares, drawn with their medal: author time and gold.</summary>
	private const int _medalRules = 2;

	/// <summary>How much of the window the level's picture takes.</summary>
	private const float _thumbnailWidth = 0.46f;

	private const float _thumbnailAspect = 9f / 16f;

	private const float _columnGap = 0.04f;

	private const float _levelNameSize = 1.5f;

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

	private static readonly string _spacedTitle = UiScreen.Spaced(_title);

	/// <summary>The four dot counts the animation cycles through, so no draw builds a string.</summary>
	private static readonly string[] _dotSteps = ["", ".", "..", "..."];

	private readonly AthImage _background;

	/// <summary>Comes in last, after the Run Bar, the Level Card and the splits, one part after the other.</summary>
	private readonly UiFadeIn _fade = new(4f);

	private readonly UiFadeIn _levelFade = new(4.6f);

	private readonly MedalArt _medals;

	private readonly UiFadeIn _rulesFade = new(5.2f);

	private readonly UiFadeIn _statusFade = new(5.8f);

	private readonly AthImage _thumbnail;

	/// <summary>
	///     Set from the start of a hunt until its first level loads. While set, the podium brings the window up even
	///     when the lobby never had a round start to open it.
	/// </summary>
	private bool _armed;

	private float _countdownEnd;

	private string _gamemode = "";

	private float _hideAt;

	private bool _mouseOverWindow;

	/// <summary>The hunt's first level, once there is one to name.</summary>
	private NextLevelView _next;

	/// <summary>Set when the podium starts. From here the countdown runs.</summary>
	private bool _podium;

	/// <summary>The rules of the run about to start.</summary>
	private SetupLine[] _rules = [];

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
	///     Says what the mod is doing now. A step never puts the window back up, so Escape stays dismissed.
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

	/// <summary>The rules of the run about to start.</summary>
	public void ShowWelcome(IGamemode gamemode)
	{
		_gamemode = gamemode.DisplayName;
		_rules = Describe(gamemode);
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
		_rules = [];
		_gamemode = "";
		_status = "";
		_next = null;
	}

	/// <summary>
	///     Three ways this window ends early: the hunt got its level, the player pressed Escape, or nothing has
	///     happened for long enough that nothing is going to.
	/// </summary>
	private bool Done()
	{
		if (ActiveRun?.Ctx.CurrentLevel != null)
		{
			return true;
		}

		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Logger.LogInfo("LoadingOverlay: Dismissed with Escape.");

			return true;
		}

		return TimedOut();
	}

	private bool TimedOut()
	{
		if (Time.unscaledTime <= _hideAt)
		{
			return false;
		}

		Logger.LogWarning($"LoadingOverlay: '{_status}' has been up for {_maxSeconds:0} seconds. Standing down.");

		return true;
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

	private static SetupLine[] Describe(IGamemode gamemode)
	{
		RunSettings settings = gamemode.CreateSettings();

		return
		[
			new SetupLine("You have", TimeFormatter.FormatDuration(settings.DurationMs), Color.Style.Status.Positive),
			new SetupLine("Penalty per skip", "-" + TimeFormatter.FormatDuration(settings.PenaltyTimeMs),
				Color.Style.Status.Penalty),
			new SetupLine("Free skips", settings.FreeSkips.ToString(), Color.Style.Status.FreeSkip),
			new SetupLine("Levels", settings.RandomPlaylist ? "drawn from the workshop" : "the lobby playlist",
				Color.Style.Text.Default)
		];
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
		float picture = (width - gui.Style.Window.ContentPadding.Horizontal) * _thumbnailWidth * _thumbnailAspect;
		float height = Lines() * line + picture + UiMetrics.ContentPadding(gui) + UiMetrics.Slack(gui);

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
			DrawContent(gui, new UiColumn(gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetLayoutHeight()), line),
				picture / line);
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

	/// <summary>Every row of the window apart from the level's picture, in lines.</summary>
	private float Lines()
	{
		float head = _welcomeLines + _titleLines + 1f;
		float dividers = (_dividerLines + _gapLines) * 2f;
		float rules = _ruleLines * (_rules.Length + _medalRules);
		float foot = _statusGapLines + _countdownLines + _buttonLines + 1f;

		return head + dividers + rules + foot;
	}

	/// <summary>Who is welcoming, the level, the rules, and what is happening at the bottom, each after the one before.</summary>
	private void DrawContent(ImGui gui, UiColumn body, float pictureLines)
	{
		float text = gui.Style.Layout.TextSize;

		_fade.Begin(gui);
		UiText.Centre(gui, _welcome, UiText.Muted(gui), body.Row(_welcomeLines), text * _welcomeLines);
		UiText.Centre(gui, _spacedTitle, Color.Zeepkist.Medal.AuthorText, body.Row(_titleLines), text * _titleLines);
		UiText.Centre(gui, _gamemode, UiText.Default(gui), body.Row(1f), text);
		UiScreen.Rule(gui, body.Row(_dividerLines), Color.Zeepkist.Medal.Author);
		_fade.End(gui);

		body.Space(_gapLines);

		_levelFade.Begin(gui);
		DrawLevel(gui, body.Row(pictureLines), text);
		_levelFade.End(gui);

		body.Space(_gapLines);

		_rulesFade.Begin(gui);
		UiScreen.Rule(gui, body.Row(_dividerLines), Color.Zeepkist.Medal.Author);
		DrawRules(gui, body);
		_rulesFade.End(gui);

		body.Space(_statusGapLines);

		_statusFade.Begin(gui);
		UiText.Centre(gui, Status(), UiText.Default(gui), body.Row(_countdownLines), text * _countdownLines);
		DrawStartNow(gui, body.Row(_buttonLines));
		UiText.Centre(gui, _goodLuck, Color.Style.Status.Positive, body.Row(1f), text);
		_statusFade.End(gui);

		CountDownToStart();
	}

	/// <summary>The button that cuts the countdown short. Only there while the countdown runs.</summary>
	private void DrawStartNow(ImGui gui, ImRect row)
	{
		if (_startAt <= 0f || _start.Task.IsCompleted)
		{
			return;
		}

		float width = row.W * _buttonWidth;

		if (UiWidgets.Button(gui, new ImRect(row.X + (row.W - width) * 0.5f, row.Y, width, row.H), _startNow))
		{
			Start("Start now was pressed");
		}
	}

	/// <summary>The countdown starts once the last part has faded in, and lets the hunt go when it runs out.</summary>
	private void CountDownToStart()
	{
		if (_startAt <= 0f && _statusFade.Shown)
		{
			_startAt = Time.unscaledTime + _startSeconds;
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
		_start.TrySetResult(true);
	}

	/// <summary>The level's picture on the left, its name, author and the two times to beat beside it.</summary>
	private void DrawLevel(ImGui gui, ImRect block, float text)
	{
		float width = block.W * _thumbnailWidth;
		float gap = block.W * _columnGap;

		DrawPicture(gui, new ImRect(block.X, block.Y, width, block.H));

		UiColumn side = new(new ImRect(block.X + width + gap, block.Y, block.W - width - gap, block.H),
			text * _lineHeight);

		if (_next == null)
		{
			UiText.Left(gui, _pickingLevel + Dots(), UiText.Muted(gui), side.Row(1f));

			return;
		}

		UiText.Draw(gui, _next.Name, Color.Style.Text.LevelName, side.Row(_levelNameSize), text * _levelNameSize, 0f);
		UiText.Draw(gui, "by " + _next.Author, Color.Style.Text.AuthorName, side.Row(0.9f), text * 0.9f, 0f);
		side.Space(_gapLines);
		Target(gui, side.Row(1f), _medals.Author, "Author Time", _next.AuthorTime, Color.Zeepkist.Medal.AuthorText);
		Target(gui, side.Row(1f), _medals.Gold, "Gold Time", _next.GoldTime, Color.Zeepkist.Medal.Gold);
	}

	/// <summary>What a medal is worth first, each with its medal, then the rules of the mode lined up under them.</summary>
	private void DrawRules(ImGui gui, UiColumn body)
	{
		Target(gui, body.Row(_ruleLines), _medals.Author, "Beat the author time", "next level",
			Color.Zeepkist.Medal.AuthorText);
		Target(gui, body.Row(_ruleLines), _medals.Gold, "Beat only gold", "free skip", Color.Zeepkist.Medal.Gold);

		foreach (SetupLine rule in _rules)
		{
			Stat(gui, BesideIcon(body.Row(_ruleLines)), rule.Label, rule.Value, rule.Colour);
		}
	}

	/// <summary>A medal, then a label and the value it stands for.</summary>
	private static void Target(ImGui gui, ImRect row, Texture2D medal, string label, string value, Color32 colour)
	{
		UiWidgets.Medal(gui, new ImRect(row.X, row.Y, row.H, row.H), medal, colour);
		Stat(gui, BesideIcon(row), label, value, colour);
	}

	/// <summary>The row after the square a medal takes, so rows with and without one line up.</summary>
	private static ImRect BesideIcon(ImRect row)
	{
		float icon = row.H * 1.3f;

		return new ImRect(row.X + icon, row.Y, row.W - icon, row.H);
	}

	private static void Stat(ImGui gui, ImRect row, string label, string value, Color32 colour)
	{
		UiText.Left(gui, label, UiText.Muted(gui), row);
		UiText.Right(gui, value, colour, row, gui.Style.Layout.TextSize);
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
