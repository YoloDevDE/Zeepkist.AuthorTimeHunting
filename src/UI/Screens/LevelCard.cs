using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Level Card: the level being hunted, pinned top right where the game writes the level name. Its name,
///     who made it, the author and gold times to beat, and how many attempts and how long it has taken so far.
/// </summary>
public class LevelCard : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Level Card";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.2f;
	private const float _minWidth = 300f;
	private const float _maxWidth = 460f;

	/// <summary>How big the level's name is, as a multiple of the theme's text.</summary>
	private const float _nameSize = 1.15f;

	private const string _by = "by ";

	private const string _owned = "taken";

	private const string _attemptsLabel = "Attempts ";

	/// <summary>Comes in after the Run Bar.</summary>
	private readonly UiFadeIn _fade = new(0.3f);

	private readonly MedalArt _medals;

	private bool _mouseOverWindow;

	public LevelCard(MedalArt medals)
	{
		_medals = medals;
	}

	public AthController ActiveRun { get; set; }

	public bool Visible { get; set; } = true;

	public void OnZeepGUI(ImGui gui)
	{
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
			DrawWindow(gui, view);
		}
		finally
		{
			_fade.End(gui);
		}
	}

	private void DrawWindow(ImGui gui, RunHudView view)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float margin = UiMetrics.Margin(gui) * 0.5f;
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = ContentHeight(gui) + UiMetrics.ContentPadding(gui) + 1f;
		ImRect rect = new(screen.Right - width - margin, screen.Top - height - margin, width, height);

		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawCard(gui, view);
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
		DrawEffort(gui, view, gui.AddLayoutRect(gui.GetLayoutWidth(), row));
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
		Line(gui, UiNumbers.Text(view.Attempts), Color.Style.Surface.White,
			new ImRect(row.X + label, row.Y, half - label, row.H), size);

		UiIcons.Draw(gui, new ImRect(row.X + half, row.Y + (row.H - icon) * 0.5f, icon, icon), UiIcon.Stopwatch,
			UiText.Muted(gui));
		Line(gui, view.LevelDuration, Color.Style.Surface.White,
			new ImRect(row.X + half + icon + gap, row.Y, half - icon - gap, row.H), size);
	}

	/// <summary>"by" and the author, each in the color every other ATH screen gives them.</summary>
	private static void DrawAuthor(ImGui gui, RunHudView view, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;
		float by = UiText.Width(gui, _by, size);

		Line(gui, _by, Color.Style.Text.Joiner, new ImRect(row.X, row.Y, by, row.H), size);
		Line(gui, view.Author, Color.Style.Text.AuthorName, new ImRect(row.X + by, row.Y, row.W - by, row.H), size);
	}

	private void DrawTimes(ImGui gui, RunHudView view, ImRect row)
	{
		float half = row.W * 0.5f;

		DrawTarget(gui, new ImRect(row.X, row.Y, half, row.H), _medals.Author, view.AuthorTime,
			Color.Zeepkist.Medal.AuthorText);
		DrawTarget(gui, new ImRect(row.X + half, row.Y, half, row.H), _medals.Gold,
			view.GoldOwned ? _owned : view.GoldTime,
			view.GoldOwned ? Color.Style.Status.Positive : Color.Zeepkist.Medal.Gold);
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

	private static float ContentHeight(ImGui gui)
	{
		float row = gui.GetRowHeight();

		return row * (_nameSize + 3f) + gui.Style.Layout.Spacing * 2f;
	}
}
