using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     What the Hunt Bar's Horizontal and Vertical layouts are built from: one band with the timeline along its edge,
///     the sections on it, and the tab the Hunt Controls slide out in. The layouts only differ in where each piece goes.
/// </summary>
public static class RunBarBand
{
	/// <summary>Sizes in rows: the room inside the band, the timeline, and the gap between it and the sections.</summary>
	public const float PadRows = 0.35f;

	public const float StripRows = 0.3f;

	public const float StripGapRows = 0.3f;

	/// <summary>The room on each side of the hairline between two sections, in rows.</summary>
	public const float SectionGapRows = 0.5f;

	/// <summary>How big the clock is, in rows. Every other section is as tall as it in the Horizontal layout.</summary>
	public const float ClockWidthRows = 5.5f;

	public const float ClockHeightRows = 1.6f;

	/// <summary>How tall a count's digits are, in rows. Every count on the Hunt Bar uses it, whatever the layout.</summary>
	public const float DigitRows = 0.6f;

	public const float ButtonRows = 1.5f;

	private const float _iconRows = 0.9f;

	/// <summary>The room inside the skip button around what is on it, in rows.</summary>
	private const float _skipPadRows = 0.5f;

	/// <summary>How big the skip button's arrow is, in rows.</summary>
	private const float _arrowRows = 0.55f;

	/// <summary>How strong the skip's color is on its button's face and edge, and how thick that edge is.</summary>
	private const byte _skipFaceAlpha = 36;

	private const byte _skipEdgeAlpha = 170;

	private const float _skipEdge = 1.5f;

	/// <summary>The room inside the tab around the controls, in rows.</summary>
	public const float TabPadRows = 0.25f;

	private const int _controls = 3;

	/// <summary>The widest count a medal needs room for.</summary>
	private const string _widestCount = "00";

	/// <summary>
	///     The band's color: the window's, as see-through as the Hunt Bar's opacity setting says. Not to be read between
	///     <see cref="Bare" />, which clears the window's, and putting that back.
	/// </summary>
	public static Color32 Back(ImGui gui)
	{
		return UiWindow.Back(gui, Plugin.Instance.MyConfig.RunBarOpacity.Value / 100f);
	}

	/// <summary>A window with nothing of its own - no back, no border, no padding. The band is its look.</summary>
	public static void Bare(ImGui gui)
	{
		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.ContentPadding.Left = 0f;
		gui.Style.Window.ContentPadding.Right = 0f;
		gui.Style.Window.ContentPadding.Top = 0f;
		gui.Style.Window.ContentPadding.Bottom = 0f;
	}

	/// <summary>How tall a band lying along an edge is: the clock with the timeline beside it.</summary>
	public static float BodyHeight(ImGui gui)
	{
		return gui.GetRowHeight() * (PadRows * 2f + StripRows + StripGapRows + ClockHeightRows);
	}

	public static ImRect Centered(ImRect rect, float width, float height)
	{
		return new ImRect(rect.Center.x - width * 0.5f, rect.Center.y - height * 0.5f, width, height);
	}

	/// <summary>
	///     The room the controls take on the tab: in a row, with the room around them. Stacked, as in the Vertical
	///     layout, it is the same turned on its side.
	/// </summary>
	public static Vector2 ControlsSize(ImGui gui)
	{
		float row = gui.GetRowHeight();
		float button = row * ButtonRows;
		float pad = row * TabPadRows * 2f;

		return new Vector2(button * _controls + gui.Style.Layout.InnerSpacing * (_controls - 1) + pad, button + pad);
	}

	/// <summary>The hairline between two sections, across the band.</summary>
	public static void Divider(ImGui gui, ImRect line)
	{
		gui.Canvas.Rect(line, Color.Style.Surface.Track);
	}

	/// <summary>
	///     The controls side by side, sliding out of the band, only as much of them as <paramref name="shown" /> has room for. Not
	///     drawn at all while fully in, so a button cannot be clicked through the band's edge.
	/// </summary>
	public static void DrawControls(ImGui gui, ImRect shown, RunBarFrame frame)
	{
		if (shown.H <= 0f)
		{
			return;
		}

		Vector2 size = ControlsSize(gui);
		float y = frame.AtBottom ? shown.Y : shown.Top - size.y;

		gui.Canvas.PushClipRect(shown);

		try
		{
			DrawControls(gui, new ImRect(shown.Center.x - size.x * 0.5f, y, size.x, size.y), frame.Run, frame.View, false);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>
	///     The controls on the tab, at their place once all the way out: side by side, or
	///     <paramref name="stacked" /> one under the other. Only as much of them shows as is out.
	/// </summary>
	public static void DrawControls(ImGui gui, ImRect tab, IHuntRun run, RunHudView view, bool stacked)
	{
		float row = gui.GetRowHeight();
		float size = row * ButtonRows;
		float gap = size + gui.Style.Layout.InnerSpacing;
		float pad = row * TabPadRows;
		Vector2 step = stacked ? new Vector2(0f, -gap) : new Vector2(gap, 0f);
		Vector2 first = stacked ? new Vector2(tab.X + pad, tab.Top - pad - size) : new Vector2(tab.X + pad, tab.Y + pad);

		DrawFirstGlyph(gui, new ImRect(first.x, first.y, size, size), run, view);

		ImRect restart = new(first.x + step.x, first.y + step.y, size, size);
		ImRect stop = new(first.x + step.x * 2f, first.y + step.y * 2f, size, size);

		if (UiHold.Button(
			    gui,
			    restart,
			    "Hold Restart to restart the hunt",
			    () => UiWidgets.GlyphButton(gui, restart, UiIcon.Restart, Color.Style.Action.Restart, view.CanRestart)
		    ) && view.CanRestart)
		{
			AthRequests.Restart();
		}

		if (UiHold.Button(
			    gui,
			    stop,
			    $"Hold {view.StopLabel} to stop the hunt",
			    () => UiWidgets.GlyphButton(gui, stop, UiIcon.Stop, Color.Style.Action.Stop, view.Controls)
		    ) && view.Controls)
		{
			AthRequests.Stop();
		}
	}

	/// <summary>The back of a band, round at every corner, with the Warning Frame and the HUD Editor's frame around it.</summary>
	public static void DrawIsland(ImGui gui, ImRect rect, RunHudView view)
	{
		float radius = Radius(gui);

		gui.Canvas.Rect(rect, Back(gui), radius);
		UiWarningFrame.Draw(gui, rect, radius, view);
		QuickEditFrame.Draw(gui, rect, radius, HudTarget.RunBar);
	}

	/// <summary>
	///     The medal counts, each its icon with its digits beside it. <paramref name="cell" /> is where each of them goes.
	/// </summary>
	public static void DrawMedals(ImGui gui, Func<int, ImRect> cell, RunHudView view, Color32 authorColour, MedalArt medals)
	{
		ImRect author = cell(0);
		ImRect penalties = cell(view.HasSkipMedal ? 2 : 1);
		ImRect last = cell(MedalCounts(view) - 1);
		Color32 penaltyColour = Tint(gui, view.LossCount, Color.Style.Skip.Penalty);

		UiWidgets.Medal(gui, Icon(gui, author), medals.Of(view.Goal), MedalColours.Of(view.Goal));
		Count(gui, author, view.AuthorMedals, authorColour);

		UiIcons.Draw(gui, Icon(gui, penalties), view.LossIcon, penaltyColour);
		Count(gui, penalties, view.LossCount, penaltyColour);
		UiSpotlight.Draw(gui, author, HudSpot.Target);
		UiSpotlight.Draw(gui, Around(author, last), HudSpot.Score);

		if (view.FreeSkips != null)
		{
			DrawFreeSkips(gui, last, view, medals);
		}

		if (!view.HasSkipMedal)
		{
			return;
		}

		ImRect gold = cell(1);

		UiWidgets.Medal(gui, Icon(gui, gold), medals.Of(view.SkipMedal), MedalColours.Of(view.SkipMedal));
		Count(gui, gold, view.GoldMedals, Tint(gui, view.GoldMedals, MedalColours.Of(view.SkipMedal)));
	}

	/// <summary>
	///     Skip and Broken as buttons. Both only work while a level is being raced. <paramref name="content" /> draws what is
	///     on Skip in the color it is given.
	/// </summary>
	public static void DrawSkips(ImGui gui, ImRect skip, ImRect broken, RunHudView view, Action<ImRect, Color32> content)
	{
		float size = Mathf.Min(gui.GetRowHeight() * ButtonRows, Mathf.Min(broken.W, broken.H));

		if (SkipButton(gui, skip, view, ControlPanel.CanSkip(view), content))
		{
			ControlPanel.Skip(view);
		}

		if (UiWidgets.GlyphButton(
			    gui,
			    Centered(broken, size, size),
			    UiIcon.Warning,
			    Color.Style.Action.Broken,
			    ControlPanel.Counting(view)
		    ))
		{
			AthRequests.SkipBroken();
		}

		UiSpotlight.Draw(gui, skip, HudSpot.Skip);
		UiSpotlight.Draw(gui, Centered(broken, size, size), HudSpot.Broken);
	}

	/// <summary>
	///     How many counts the medals' section has: the target medals, the skip medals if there are any, the penalties or
	///     lives, and behind a hairline the free skips of a hunt that has some.
	/// </summary>
	public static int MedalCounts(RunHudView view)
	{
		return 2 + (view.HasSkipMedal ? 1 : 0) + (view.FreeSkips != null ? 1 : 0);
	}

	/// <summary>How wide one medal count is: its icon and two digits.</summary>
	public static float MedalWidth(ImGui gui)
	{
		float row = gui.GetRowHeight();

		return row * _iconRows + gui.Style.Layout.InnerSpacing + UiSegments.Width(_widestCount, row * DigitRows);
	}

	public static float Radius(ImGui gui)
	{
		return gui.GetRowHeight() * 0.45f;
	}

	/// <summary>Why the skip costs what it does on the left, the cost in the middle, the arrow onward on the right.</summary>
	public static void SkipInLine(ImGui gui, ImRect inner, RunHudView view, Color32 colour, MedalArt medals)
	{
		float row = gui.GetRowHeight();
		float gap = gui.Style.Layout.InnerSpacing;
		float badge = row * _iconRows;
		float arrow = row * _arrowRows;
		float middle = inner.Center.y;

		SkipBadge(gui, new ImRect(inner.X, middle - badge * 0.5f, badge, badge), view, medals);
		UiIcons.Draw(gui, new ImRect(inner.Right - arrow, middle - arrow * 0.5f, arrow, arrow), UiIcon.Skip, colour);
		Cost(gui, new ImRect(inner.X + badge + gap, inner.Y, inner.W - badge - arrow - gap * 2f, inner.H), view, colour, 1f);
	}

	/// <summary>
	///     The badge and the arrow side by side in the middle. As far as <paramref name="cost" /> says, they move up and the
	///     cost comes in under them.
	/// </summary>
	public static void SkipStacked(ImGui gui, ImRect inner, RunHudView view, Color32 colour, MedalArt medals, float cost)
	{
		float row = gui.GetRowHeight();
		float gap = gui.Style.Layout.InnerSpacing;
		float badge = row * _iconRows;
		float arrow = row * _arrowRows;
		float x = inner.Center.x - (badge + gap + arrow) * 0.5f;
		float middle = Mathf.Lerp(inner.Center.y, inner.Top - gui.GetRowHeight() * _skipPadRows - badge * 0.5f, cost);
		float under = middle - badge * 0.5f;
		float floor = inner.Y + gui.GetRowHeight() * _skipPadRows;

		SkipBadge(gui, new ImRect(x, middle - badge * 0.5f, badge, badge), view, medals);
		UiIcons.Draw(gui, new ImRect(x + badge + gap, middle - arrow * 0.5f, arrow, arrow), UiIcon.Skip, colour);

		if (cost <= 0f)
		{
			return;
		}

		Cost(gui, new ImRect(inner.X, floor, inner.W, under - floor), view, Faded(colour, cost), cost);
	}

	/// <summary>The room two places take together, whichever comes first.</summary>
	private static ImRect Around(ImRect one, ImRect other)
	{
		float left = Mathf.Min(one.X, other.X);
		float bottom = Mathf.Min(one.Y, other.Y);

		return new ImRect(left, bottom, Mathf.Max(one.Right, other.Right) - left, Mathf.Max(one.Top, other.Top) - bottom);
	}

	/// <summary>A penalty and a time gain are times, so they read like the clock. Every other cost is a word.</summary>
	private static void Cost(ImGui gui, ImRect cell, RunHudView view, Color32 colour, float shown)
	{
		if (!view.SkipMovesClock)
		{
			UiText.Centre(gui, view.NextSkip, colour, cell, gui.Style.Layout.TextSize);
			return;
		}

		float height = gui.GetRowHeight() * DigitRows;

		UiSegments.Draw(
			gui,
			new ImRect(cell.X, cell.Center.y - height * 0.5f, cell.W, height),
			view.NextSkip,
			colour,
			Faded(Color.Style.Surface.Segment, shown)
		);
	}

	private static void Count(ImGui gui, ImRect cell, int count, Color32 colour)
	{
		float row = gui.GetRowHeight();
		float height = row * DigitRows;
		string text = UiNumbers.Text(count);
		ImRect icon = Icon(gui, cell);
		float x = icon.Right + gui.Style.Layout.InnerSpacing;
		float width = Mathf.Min(UiSegments.Width(text, height), cell.Right - x);

		UiSegments.Draw(
			gui,
			new ImRect(x, cell.Center.y - height * 0.5f, width, height),
			text,
			colour,
			Color.Style.Surface.Segment
		);
	}

	/// <summary>Pause, or once the run is over, the recap.</summary>
	private static void DrawFirstGlyph(ImGui gui, ImRect rect, IHuntRun run, RunHudView view)
	{
		if (view.Over)
		{
			DrawRecapGlyph(gui, rect, run);
			return;
		}

		if (UiWidgets.GlyphButton(
			    gui,
			    rect,
			    view.Paused ? UiIcon.Play : UiIcon.Pause,
			    view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause,
			    ControlPanel.CanPause(view)
		    ))
		{
			run.TogglePause();
		}
	}

	/// <summary>What the player has in stock rather than what they did: the coin and "1/3" in the middle of its cell.</summary>
	private static void DrawFreeSkips(ImGui gui, ImRect cell, RunHudView view, MedalArt medals)
	{
		float row = gui.GetRowHeight();
		float icon = row * _iconRows;
		float height = row * DigitRows;
		float gap = gui.Style.Layout.InnerSpacing;
		int left = view.FreeSkips.Value;
		float width = Mathf.Min(UiSegments.Width(view.FreeSkipsText, height), cell.W - icon - gap);
		float x = cell.Center.x - (icon + gap + width) * 0.5f;
		Color32 colour = Tint(gui, left, Color.Style.Skip.Free);

		UiWidgets.Medal(gui, new ImRect(x, cell.Center.y - icon * 0.5f, icon, icon), medals.FreeSkips(left), colour);
		UiSegments.Draw(
			gui,
			new ImRect(x + icon + gap, cell.Center.y - height * 0.5f, width, height),
			view.FreeSkipsText,
			colour,
			Color.Style.Surface.Segment
		);
	}

	private static void DrawRecapGlyph(ImGui gui, ImRect rect, IHuntRun run)
	{
		if (!UiWidgets.GlyphButton(gui, rect, UiIcon.Info, Color.Style.Action.Resume, true))
		{
			return;
		}

		run.ReopenRecap();
	}

	private static Color32 Faded(Color32 colour, float share)
	{
		return new Color32(colour.r, colour.g, colour.b, (byte)(colour.a * share));
	}

	/// <summary>The square a medal's icon sits in: at the left of its count, the digits right after it.</summary>
	private static ImRect Icon(ImGui gui, ImRect cell)
	{
		float size = gui.GetRowHeight() * _iconRows;
		float x = cell.Center.x - MedalWidth(gui) * 0.5f;

		return new ImRect(x, cell.Center.y - size * 0.5f, size, size);
	}

	/// <summary>The skip button without the room at its sides.</summary>
	private static ImRect Inner(ImGui gui, ImRect rect)
	{
		float pad = gui.GetRowHeight() * _skipPadRows;

		return new ImRect(rect.X + pad, rect.Y, rect.W - pad * 2f, rect.H);
	}

	private static void SkipBadge(ImGui gui, ImRect rect, RunHudView view, MedalArt medals)
	{
		ControlPanel.SkipBadge(gui, rect, view.NextSkipKind, medals, view.Goal, view.SkipMedal);
	}

	/// <summary>
	///     The skip over its whole section, its face and edge in the color of what it does: green for a time gain, red
	///     for a penalty, a medal's own when it is free.
	/// </summary>
	private static bool SkipButton(ImGui gui, ImRect rect, RunHudView view, bool racing, Action<ImRect, Color32> content)
	{
		if (!racing)
		{
			UiWidgets.DisabledFace(gui, rect);
			content(Inner(gui, rect), UiText.Muted(gui));

			return false;
		}

		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		ImRect drawn = UiWidgets.ButtonFace(gui, rect, id, focused);
		Color32 colour = view.SkipCostColour;
		float radius = drawn.H * 0.2f;

		gui.Canvas.Rect(drawn, new Color32(colour.r, colour.g, colour.b, _skipFaceAlpha), radius);
		gui.Canvas.RectOutline(drawn, new Color32(colour.r, colour.g, colour.b, _skipEdgeAlpha), _skipEdge, radius);
		content(Inner(gui, drawn), colour);

		return clicked;
	}

	private static Color32 Tint(ImGui gui, int count, Color32 colour)
	{
		return count == 0 ? UiText.Muted(gui) : colour;
	}
}
