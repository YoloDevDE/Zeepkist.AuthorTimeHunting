using AuthorTimeHunting.Commands;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     What the Run Bar's Vertical and Horizontal layouts are built from: the pills against the timeline strip and
///     what sits on them. The two layouts only differ in where each piece goes.
/// </summary>
public static class RunBarPills
{
	/// <summary>Sizes in rows: the timeline strip, a slim pill, the clock's pill and a control button.</summary>
	public const float StripRows = 0.35f;

	public const float SlimRows = 1.3f;

	public const float ClockWidthRows = 5f;

	public const float ClockHeightRows = 1.6f;

	public const float ButtonRows = 1.2f;

	/// <summary>One medal, in rows: its icon and its digits under it.</summary>
	public const float MedalRows = 1.45f;

	/// <summary>How tall a count's digits are, in rows. Every count on the Run Bar uses it, whatever the layout.</summary>
	public const float DigitRows = 0.5f;

	/// <summary>The room inside a pill around what it holds, in rows.</summary>
	public const float PadRows = 0.2f;

	private const float _iconRows = 0.8f;

	/// <summary>How big the skip's cost is, as a multiple of the theme's text.</summary>
	private const float _costSize = 0.6f;

	private const int _controls = 3;

	/// <summary>A window with nothing of its own - no back, no border, no padding. The pills are its look.</summary>
	public static void Bare(ImGui gui)
	{
		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.ContentPadding.Left = 0f;
		gui.Style.Window.ContentPadding.Right = 0f;
		gui.Style.Window.ContentPadding.Top = 0f;
		gui.Style.Window.ContentPadding.Bottom = 0f;
	}

	/// <summary>The pills' color: the window's, as see-through as the Run Bar's opacity setting says.</summary>
	public static Color32 Back(ImGui gui)
	{
		return UiWindow.Back(gui, Plugin.Instance.MyConfig.RunBarOpacity.Value / 100f);
	}

	public static void DrawPill(ImGui gui, ImRect pill, Color32 back)
	{
		gui.Canvas.Rect(pill, back, Mathf.Min(pill.W, pill.H) * 0.4f);
	}

	/// <summary>Author medals, gold medals and penalties, each in its own cell: its icon over its count in digits.</summary>
	public static void DrawMedals(ImGui gui, ImRect author, ImRect gold, ImRect penalties, RunHudView view,
		Color32 authorColour, MedalArt medals)
	{
		Color32 goldColour = Tint(gui, view.GoldMedals, Color.Zeepkist.Medal.Gold);
		Color32 penaltyColour = Tint(gui, view.Penalties, Color.Style.Status.Penalty);

		UiWidgets.Medal(gui, Icon(gui, author), medals.Author, Color.Zeepkist.Medal.Author);
		Count(gui, author, view.AuthorMedals, authorColour);

		UiWidgets.Medal(gui, Icon(gui, gold), medals.Gold, Color.Zeepkist.Medal.Gold);
		Count(gui, gold, view.GoldMedals, goldColour);

		UiIcons.Draw(gui, Icon(gui, penalties), UiIcon.Skull, penaltyColour);
		Count(gui, penalties, view.Penalties, penaltyColour);
	}

	public static void DrawClock(ImGui gui, ImRect pill, RunHudView view, Color32 back)
	{
		float pad = gui.GetRowHeight() * PadRows;

		DrawPill(gui, pill, back);
		RunOverlay.DrawClock(gui, view, new ImRect(pill.X + pad, pill.Y, pill.W - pad * 2f, pill.H));
	}

	/// <summary>Skip and Broken as buttons. Both only work while a level is being raced.</summary>
	public static void DrawSkips(ImGui gui, ImRect skip, ImRect broken, RunHudView view, MedalArt medals)
	{
		bool racing = ControlPanel.Racing(view);

		if (SkipButton(gui, skip, view, racing, medals))
		{
			ControlPanel.Skip();
		}

		if (UiWidgets.GlyphButton(gui, broken, UiIcon.Warning, Color.Style.Action.Broken, racing))
		{
			AthRequests.SkipBroken();
		}
	}

	/// <summary>Pause or Resume, Restart and Stop in a row, starting at <paramref name="x" /> on <paramref name="y" />.</summary>
	public static void DrawControls(ImGui gui, float x, float y, AthController run, RunHudView view)
	{
		float size = gui.GetRowHeight() * ButtonRows;
		float step = size + gui.Style.Layout.InnerSpacing;

		if (UiWidgets.GlyphButton(gui, new ImRect(x, y, size, size), view.Paused ? UiIcon.Play : UiIcon.Pause,
			    view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause,
			    ControlPanel.Racing(view) || view.Paused))
		{
			ControlPanel.TogglePause(run, view);
		}

		if (UiWidgets.GlyphButton(gui, new ImRect(x + step, y, size, size), UiIcon.Restart,
			    Color.Style.Action.Restart, true))
		{
			AthRequests.Restart();
		}

		if (UiWidgets.GlyphButton(gui, new ImRect(x + step * 2f, y, size, size), UiIcon.Stop,
			    Color.Style.Action.Stop, true))
		{
			AthRequests.Stop();
		}
	}

	/// <summary>How wide the three controls are side by side.</summary>
	public static float ControlsWidth(ImGui gui)
	{
		float size = gui.GetRowHeight() * ButtonRows;

		return size * _controls + gui.Style.Layout.InnerSpacing * (_controls - 1);
	}

	/// <summary>The gap between the strip and the pills, and between the pills and the controls.</summary>
	public static float Gap(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 0.5f;
	}

	/// <summary>The square a medal's icon sits in, at the top of its cell.</summary>
	private static ImRect Icon(ImGui gui, ImRect cell)
	{
		float size = gui.GetRowHeight() * _iconRows;

		return new ImRect(cell.Center.x - size * 0.5f, cell.Top - size, size, size);
	}

	/// <summary>A medal's count in digits, under its icon.</summary>
	private static void Count(ImGui gui, ImRect cell, int count, Color32 colour)
	{
		float row = gui.GetRowHeight();
		float height = row * DigitRows;
		string text = UiNumbers.Text(count);
		float width = Mathf.Min(UiSegments.Width(text, height), cell.W - row * PadRows * 2f);
		float y = cell.Top - row * _iconRows - gui.Style.Layout.InnerSpacing - height;

		UiSegments.Draw(gui, new ImRect(cell.Center.x - width * 0.5f, y, width, height), text, colour,
			Color.Style.Surface.Track);
	}

	private static Color32 Tint(ImGui gui, int count, Color32 colour)
	{
		return count == 0 ? UiText.Muted(gui) : colour;
	}

	/// <summary>The skip as a button: its cost small on top, the badge that says why under it.</summary>
	private static bool SkipButton(ImGui gui, ImRect rect, RunHudView view, bool racing, MedalArt medals)
	{
		uint id = gui.GetNextControlId();
		bool clicked = gui.InvisibleButton(id, rect);
		float cost = gui.Style.Layout.TextSize * _costSize;
		float line = UiText.LineHeight(gui, cost);
		float badge = Mathf.Min(rect.W, rect.H - line) * 0.8f;

		if (racing && gui.IsControlHovered(id))
		{
			gui.Canvas.Rect(rect, Color.Style.Surface.TileHovered, Mathf.Min(rect.W, rect.H) * 0.3f);
		}

		UiText.Centre(gui, view.NextSkip, racing ? view.SkipCostColour : UiText.Muted(gui),
			new ImRect(rect.X, rect.Top - line, rect.W, line), cost);
		ControlPanel.SkipBadge(gui, new ImRect(rect.Center.x - badge * 0.5f, rect.Y, badge, badge), view.NextSkipKind,
			medals, view.Goal, view.SkipMedal);

		return clicked && racing;
	}
}
