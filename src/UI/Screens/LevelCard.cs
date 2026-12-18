using System;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Level Card: the level being hunted, top right where the game writes the level name until the player
///     drags it elsewhere. Its name, who made it, the author and gold times to beat, how many attempts and how long
///     it has taken so far, and the <see cref="SplitsPanel" /> folded out under it.
/// </summary>
public class LevelCard : IZeepGUIDrawer
{
	private const string _windowTitle = "Level Card";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	private const float _widthFraction = 0.2f;
	private const float _minWidth = 300f;
	private const float _maxWidth = 460f;

	/// <summary>How big the level's name is, as a multiple of the theme's text.</summary>
	private const float _nameSize = 1.15f;

	private const string _by = "by ";

	private const string _owned = "taken";

	private const string _attemptsLabel = "Attempts ";

	private const string _splitsLabel = "Splits";

	private const string _show = "Show";

	private const string _hide = "Hide";

	/// <summary>How big the word on the Show/Hide button is, as a multiple of the theme's text.</summary>
	private const float _toggleSize = 0.85f;

	/// <summary>
	///     How much of the screen the card may take before it scrolls. A level with thirty checkpoints is rare and
	///     would otherwise draw a column taller than the game.
	/// </summary>
	private const float _heightCap = 0.7f;

	/// <summary>What the card is taken to need before it has been drawn once: the card itself and the Splits row.</summary>
	private const float _fallbackRows = 6f;

	/// <summary>Comes in after the Run Bar.</summary>
	private readonly UiFadeIn _fade = new(1.5f);

	private readonly MedalArt _medals;

	private float _contentHeight;

	private bool _mouseOverWindow;

	public LevelCard(MedalArt medals)
	{
		_medals = medals;
	}

	public AthController ActiveRun { get; set; }

	public bool Visible { get; set; } = true;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"LevelCard: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	private void Draw(ImGui gui)
	{
		RunHudView view = RunHudView.ForFrame(ActiveRun);

		if (view == null)
		{
			return;
		}

		_fade.Begin(gui);

		try
		{
			DrawWindow(gui, view, ActiveRun.Ctx);
		}
		finally
		{
			_fade.End(gui);
		}
	}

	private void DrawWindow(ImGui gui, RunHudView view, AthCtx ctx)
	{
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), Width(gui, ctx), Height(gui),
			ImWindowAnchor.TopRight);

		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui, Plugin.Instance.MyConfig.LevelCardOpacity.Value / 100f);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			UiWarningFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius.TopLeft, view);
			DrawCard(gui, view);
			DrawSplits(gui, ctx);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The name on top, the author under it, then the two times, then the attempts and the time spent.</summary>
	private void DrawCard(ImGui gui, RunHudView view)
	{
		float row = gui.GetRowHeight();
		float size = gui.Style.Layout.TextSize;

		Line(gui, view.LevelName, Color.Style.Text.LevelName, gui.AddLayoutRect(gui.GetLayoutWidth(), row * _nameSize),
			size * _nameSize);
		DrawAuthor(gui, view, gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), row));
		DrawTimes(gui, view, gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), row));
		DrawEffort(gui, view, gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), row));
	}

	/// <summary>A row that folds the splits out or away, and the splits under it while they are out.</summary>
	private static void DrawSplits(ImGui gui, AthCtx ctx)
	{
		ConfigEntry<bool> shown = Plugin.Instance.MyConfig.Splits;

		UiWidgets.Rule(gui);

		ImRect row = UiMetrics.Row(gui, 1f);

		UiWidgets.Heading(gui, row, _splitsLabel);

		if (Toggle(gui, row, shown.Value ? _hide : _show))
		{
			shown.Value = !shown.Value;
		}

		if (!shown.Value)
		{
			return;
		}

		SplitsPanel.Draw(gui, ctx);
	}

	/// <summary>A small button at the right end of the Splits row that folds them out or away.</summary>
	private static bool Toggle(ImGui gui, ImRect row, string label)
	{
		float size = gui.Style.Layout.TextSize * _toggleSize;
		float width = UiText.Width(gui, label, size) + row.H;
		ImRect button = new(row.Right - width, row.Y, width, row.H);

		uint id = gui.GetNextControlId();
		bool clicked = gui.InvisibleButton(id, button);
		Color32 back = gui.IsControlHovered(id) ? Color.Style.Surface.ButtonHovered : Color.Style.Surface.Button;

		gui.Canvas.Rect(button, back, button.H * 0.3f);
		UiText.Centre(gui, label, Color.Style.Text.Default, button, size);

		return clicked;
	}

	/// <summary>The attempts on the left, the stopwatch and the time spent on the right.</summary>
	private static void DrawEffort(ImGui gui, RunHudView view, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;
		float half = row.W * 0.5f;
		float label = UiText.Width(gui, _attemptsLabel, size);
		float icon = row.H * 0.8f;
		float gap = gui.Style.Layout.InnerSpacing;

		Line(gui, _attemptsLabel, UiText.Muted(gui), new ImRect(row.X, row.Y, label, row.H), size);
		Line(gui, UiNumbers.Text(view.Attempts), Color.Style.Text.Strong,
			new ImRect(row.X + label, row.Y, half - label, row.H), size);

		UiIcons.Draw(gui, new ImRect(row.X + half, row.Y + (row.H - icon) * 0.5f, icon, icon), UiIcon.Stopwatch,
			UiText.Muted(gui));
		Line(gui, view.LevelDuration, Color.Style.Text.Strong,
			new ImRect(row.X + half + icon + gap, row.Y, half - icon - gap, row.H), size);
	}

	/// <summary>
	///     "by" and the author, each in the color every other ATH screen gives them, and the day the level went up
	///     at the right end.
	/// </summary>
	private static void DrawAuthor(ImGui gui, RunHudView view, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;
		float by = UiText.Width(gui, _by, size);
		float released = DrawReleased(gui, view.Released, row, size);

		Line(gui, _by, Color.Style.Text.Joiner, new ImRect(row.X, row.Y, by, row.H), size);
		Line(gui, view.Author, Color.Style.Text.AuthorName,
			new ImRect(row.X + by, row.Y, row.W - by - released, row.H), size);
	}

	/// <summary>The release date, right-aligned. Returns how much of the row it took.</summary>
	private static float DrawReleased(ImGui gui, string released, ImRect row, float size)
	{
		if (string.IsNullOrEmpty(released))
		{
			return 0f;
		}

		float width = UiText.Width(gui, released, size) + gui.Style.Layout.InnerSpacing;

		UiText.Draw(gui, released, Color.Style.Text.Joiner, row, size, 1f);

		return width;
	}

	/// <summary>The target and the medal under it, each saying "taken" once it is in the bag.</summary>
	private void DrawTimes(ImGui gui, RunHudView view, ImRect row)
	{
		float half = row.W * 0.5f;

		DrawTarget(gui, new ImRect(row.X, row.Y, half, row.H), _medals.Of(view.Goal),
			view.TargetOwned ? _owned : view.TargetTime,
			view.TargetOwned ? Color.Style.Status.Positive : Color.Zeepkist.Medal.AuthorText);
		DrawTarget(gui, new ImRect(row.X + half, row.Y, half, row.H), _medals.Of(view.SkipMedal),
			view.SkipOwned ? _owned : view.SkipTime,
			view.SkipOwned ? Color.Style.Status.Positive : Color.Zeepkist.Medal.Gold);
	}

	/// <summary>A medal and the time it takes.</summary>
	private static void DrawTarget(ImGui gui, ImRect rect, Texture2D medal, string time, Color32 colour)
	{
		float icon = rect.H * 0.8f;

		UiWidgets.Medal(gui, new ImRect(rect.X, rect.Y, icon, rect.H), medal, colour);
		UiText.Left(gui, time, colour, new ImRect(rect.X + icon + gui.Style.Layout.InnerSpacing, rect.Y,
			rect.W - icon - gui.Style.Layout.InnerSpacing, rect.H));
	}

	/// <summary>One line of text that gives way with an ellipsis rather than running out of the card.</summary>
	private static void Line(ImGui gui, string text, Color32 colour, ImRect rect, float size)
	{
		ImTextSettings settings = new(size, 0f, 0.5f, false, ImTextOverflow.Ellipsis);

		gui.Text(text.AsSpan(), in settings, colour, rect);
	}

	/// <summary>As wide as the card wants to be, or as the splits need, whichever is more.</summary>
	private static float Width(ImGui gui, AthCtx ctx)
	{
		float card = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float splits = SplitsPanel.Width(gui, ctx) + gui.Style.Window.ContentPadding.Horizontal
		                                           + UiMetrics.Slack(gui) * 2f;

		return Mathf.Max(card, splits);
	}

	private float Height(ImGui gui)
	{
		float cap = gui.Canvas.SafeScreenRect.H * _heightCap;

		return Mathf.Min(UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows), cap);
	}
}
