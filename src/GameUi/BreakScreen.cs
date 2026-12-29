using System;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     The Break Screen: what a paused run shows instead of the race. The level's picture over the whole screen, the
///     level and the run so far on it, and Resume, which counts down before the clock runs again. Behind it the game
///     sits in photo mode, held there by <see cref="PhotoModeLock" />, so nothing is driven while it is up.
/// </summary>
public class BreakScreen : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Break";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	/// <summary>How long Resume counts down before the clock runs again. The clock stays paused through it.</summary>
	private const float _countdownSeconds = 3f;

	private const float _titleSize = 2f;

	private const float _nameSize = 1.6f;

	/// <summary>How tall the countdown's digit is, in rows.</summary>
	private const float _countRows = 2.5f;

	/// <summary>How much of the column the level's picture is wide.</summary>
	private const float _pictureWidth = 0.5f;

	private static readonly string _title = UiScreen.Spaced("BREAK");

	private bool _mouseOverWindow;

	/// <summary>When the countdown after Resume ends, or 0 while Resume has not been pressed.</summary>
	private float _resumeAt;

	private AthController _run;

	public bool Visible => _run != null;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		AthController run = _run;

		if (run == null || GameStateObserver.IsGamePaused)
		{
			return;
		}

		try
		{
			Draw(gui, run);
		}
		catch (Exception e)
		{
			Logger.LogError($"BreakScreen: Draw failed, resuming the run: {e.Message}\n{e.StackTrace}");
			run.ResumeRun();
		}
	}

	public void Show(AthController run)
	{
		_run = run;
		_resumeAt = 0f;
		UiFocus.Reset();
	}

	public void Hide()
	{
		_run = null;
		_resumeAt = 0f;
	}

	/// <summary>Counts down, then the run goes on. The clock stays paused through the countdown.</summary>
	public void Resume()
	{
		if (_resumeAt > 0f)
		{
			return;
		}

		_resumeAt = Time.unscaledTime + _countdownSeconds;
		Logger.LogInfo("BreakScreen: Resume pressed, counting down.");
	}

	private void Draw(ImGui gui, AthController run)
	{
		if (_resumeAt > 0f && Time.unscaledTime >= _resumeAt)
		{
			run.ResumeRun();
			return;
		}

		RunHudView view = RunHudView.ForFrame(run);

		if (view == null)
		{
			return;
		}

		ImRect screen = UiScreen.Full(gui);
		ImStyleWindow previous = gui.Style.Window;

		Fullscreen(gui, screen);

		try
		{
			DrawWindow(gui, screen, run, view);
			ModSettingsWindow.KeepInFront(gui);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	/// <summary>
	///     The window as the whole screen, with side padding that leaves a centered column, as on the menu, and room
	///     at the bottom for the button hints.
	/// </summary>
	private static void Fullscreen(ImGui gui, ImRect screen)
	{
		float side = (screen.W - UiScreen.Width(screen)) * 0.5f;
		float top = UiMetrics.Margin(gui) * 2f;

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.Box.BorderRadius = 0f;
		gui.Style.Window.ContentPadding.Left = side;
		gui.Style.Window.ContentPadding.Right = side;
		gui.Style.Window.ContentPadding.Top = top;
		gui.Style.Window.ContentPadding.Bottom = top + ButtonHints.Height(gui);
	}

	private void DrawWindow(ImGui gui, ImRect screen, AthController run, RunHudView view)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, screen, _windowFlags))
		{
			return;
		}

		try
		{
			DrawFocused(gui, screen, run, view);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>A presses Resume - unless the ATH Menu is open over the break, which then has the controller.</summary>
	private void DrawFocused(ImGui gui, ImRect screen, AthController run, RunHudView view)
	{
		if (Plugin.Instance.Services.Menu.Visible)
		{
			DrawContent(gui, screen, run, view);
			return;
		}

		UiFocus.Begin(gui);

		try
		{
			DrawContent(gui, screen, run, view);
			ButtonHints.Draw(gui, screen, null, null);
			UiScroll.Stick(gui);
		}
		finally
		{
			UiFocus.End(gui);
		}
	}

	/// <summary>
	///     The level's picture, its name, the times and the run so far, then Resume - above the splits, which can
	///     run past the bottom on a level with many checkpoints.
	/// </summary>
	private void DrawContent(ImGui gui, ImRect screen, AthController run, RunHudView view)
	{
		float text = gui.Style.Layout.TextSize;
		Texture2D picture = LevelThumbnails.Get(run.Ctx.CurrentLevel?.LevelUid);

		DrawBackground(gui, screen, picture);

		UiText.Centre(gui, _title, Color.Zeepkist.Medal.AuthorText, UiMetrics.Row(gui, _titleSize), text * _titleSize);
		UiScreen.Rule(gui, UiMetrics.Row(gui, 0.6f), Color.Zeepkist.Medal.Author);
		DrawPicture(gui, picture);
		UiText.Centre(gui, view.LevelName, Color.Style.Text.LevelName, UiMetrics.Row(gui, _nameSize),
			text * _nameSize);
		UiText.Centre(gui, "by " + view.Author, Color.Style.Text.AuthorName, UiMetrics.Row(gui, 1f), text);

		DrawLines(gui, view);
		DrawResume(gui);
		SplitsPanel.Draw(gui, run.Ctx);
	}

	/// <summary>Solid first, so not a pixel of the race comes through, then the level's picture under a veil.</summary>
	private static void DrawBackground(ImGui gui, ImRect screen, Texture2D picture)
	{
		Color32 backdrop = Color.Style.Surface.Backdrop;

		gui.Canvas.Rect(screen, new Color32(backdrop.r, backdrop.g, backdrop.b, 255));
		UiScreen.Picture(gui, screen, picture);
	}

	/// <summary>The level's picture, centered and in its own shape. Nothing while it has not loaded.</summary>
	private static void DrawPicture(ImGui gui, Texture2D picture)
	{
		if (picture == null)
		{
			return;
		}

		float width = gui.GetLayoutWidth() * _pictureWidth;
		float height = width * picture.height / picture.width;
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), height);

		gui.Image(picture, new ImRect(row.X + (row.W - width) * 0.5f, row.Y, width, height));
	}

	private static void DrawLines(ImGui gui, RunHudView view)
	{
		UiWidgets.BeginLines(gui);
		UiWidgets.Line(gui, view.TargetName, view.TargetTime, Color.Zeepkist.Medal.AuthorText);
		DrawSkipTime(gui, view);
		UiWidgets.Line(gui, "Attempts", view.Attempts, Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Time Here", view.LevelDuration, Color.Style.Text.Strong);
		UiWidgets.Line(gui, view.Timed ? "Time Left" : "Time Played", view.TimeLeft, Color.Style.Status.Positive);
		UiWidgets.Line(gui, "Medals", MedalsText(view), Color.Style.Text.Default);
		gui.EndTable();
	}

	private static void DrawSkipTime(ImGui gui, RunHudView view)
	{
		if (!view.HasSkipMedal)
		{
			return;
		}

		UiWidgets.Line(gui, view.SkipName, view.SkipTime, Color.Zeepkist.Medal.Gold);
	}

	private static string MedalsText(RunHudView view)
	{
		string target = $"{view.AuthorMedals} {view.TargetName}";

		return view.HasSkipMedal ? $"{target} / {view.GoldMedals} {view.SkipName}" : target;
	}

	/// <summary>Resume, or once it is pressed the seconds left before the clock runs again.</summary>
	private void DrawResume(ImGui gui)
	{
		gui.AddSpacing();

		if (_resumeAt > 0f)
		{
			DrawCountdown(gui);
			return;
		}

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Play, "Resume", Color.Style.Action.Resume))
		{
			return;
		}

		Resume();
	}

	private void DrawCountdown(ImGui gui)
	{
		int seconds = Mathf.CeilToInt(_resumeAt - Time.unscaledTime);
		float size = gui.Style.Layout.TextSize * _countRows;

		UiText.Centre(gui, UiNumbers.Text(seconds), Color.Style.Action.Resume, UiMetrics.Row(gui, _countRows), size);
	}
}
