using AuthorTimeHunting.Commands;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     What the Run Bar's Horizontal and Vertical layouts are built from: one band with the timeline along its edge,
///     the sections on it, and the tab the Run Controls slide out in. The layouts only differ in where each piece goes.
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

	/// <summary>How tall a count's digits are, in rows. Every count on the Run Bar uses it, whatever the layout.</summary>
	public const float DigitRows = 0.6f;

	public const float ButtonRows = 1.5f;

	private const float _iconRows = 0.9f;

	/// <summary>How big the skip's cost is, as a multiple of the theme's text.</summary>
	private const float _costSize = 0.85f;

	/// <summary>The room inside the skip button on either side of what is on it, in rows.</summary>
	private const float _skipPadRows = 0.3f;

	/// <summary>The room inside the tab around the controls, in rows.</summary>
	public const float TabPadRows = 0.25f;

	private const int _controls = 3;

	/// <summary>The widest count a medal needs room for.</summary>
	private const string _widestCount = "00";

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

	/// <summary>
	///     The band's color: the window's, as see-through as the Run Bar's opacity setting says. Read before
	///     <see cref="Bare" />, which clears the window's.
	/// </summary>
	public static Color32 Back(ImGui gui)
	{
		return UiWindow.Back(gui, Plugin.Instance.MyConfig.RunBarOpacity.Value / 100f);
	}

	public static float Radius(ImGui gui)
	{
		return gui.GetRowHeight() * 0.45f;
	}

	/// <summary>The hairline between two sections, across the band.</summary>
	public static void Divider(ImGui gui, ImRect line)
	{
		gui.Canvas.Rect(line, Color.Style.Surface.Track);
	}

	/// <summary>How many counts the medals' section has: the target medals, the skip medals if there are any, the penalties.</summary>
	public static int MedalCounts(RunHudView view)
	{
		return view.HasSkipMedal ? 3 : 2;
	}

	/// <summary>
	///     The medal counts, each its icon with its digits beside it. Without a skip medal nothing is drawn in
	///     <paramref name="gold" />.
	/// </summary>
	public static void DrawMedals(ImGui gui, ImRect author, ImRect gold, ImRect penalties, RunHudView view,
		Color32 authorColour, MedalArt medals)
	{
		Color32 penaltyColour = Tint(gui, view.Penalties, Color.Style.Status.Penalty);

		UiWidgets.Medal(gui, Icon(gui, author), medals.Of(view.Goal), Color.Zeepkist.Medal.Author);
		Count(gui, author, view.AuthorMedals, authorColour);

		UiIcons.Draw(gui, Icon(gui, penalties), UiIcon.Skull, penaltyColour);
		Count(gui, penalties, view.Penalties, penaltyColour);

		if (!view.HasSkipMedal)
		{
			return;
		}

		UiWidgets.Medal(gui, Icon(gui, gold), medals.Of(view.SkipMedal), Color.Zeepkist.Medal.Gold);
		Count(gui, gold, view.GoldMedals, Tint(gui, view.GoldMedals, Color.Zeepkist.Medal.Gold));
	}

	/// <summary>How wide one medal count is: its icon and two digits.</summary>
	public static float MedalWidth(ImGui gui)
	{
		float row = gui.GetRowHeight();

		return row * _iconRows + gui.Style.Layout.InnerSpacing + UiSegments.Width(_widestCount, row * DigitRows);
	}

	/// <summary>Skip and Broken as buttons. Both only work while a level is being raced.</summary>
	public static void DrawSkips(ImGui gui, ImRect skip, ImRect broken, RunHudView view, MedalArt medals)
	{
		float size = Mathf.Min(gui.GetRowHeight() * ButtonRows, Mathf.Min(broken.W, broken.H));

		if (SkipButton(gui, skip, view, ControlPanel.CanSkip(view), medals))
		{
			ControlPanel.Skip(view);
		}

		if (UiWidgets.GlyphButton(gui, Centered(broken, size, size), UiIcon.Warning, Color.Style.Action.Broken,
			    ControlPanel.Counting(view)))
		{
			AthRequests.SkipBroken();
		}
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

		if (UiHold.Button(gui, restart, "Hold Restart to restart the hunt",
			    () => UiWidgets.GlyphButton(gui, restart, UiIcon.Restart, Color.Style.Action.Restart, view.Controls))
		    && view.Controls)
		{
			AthRequests.Restart();
		}

		if (UiHold.Button(gui, stop, "Hold Stop to stop the hunt",
			    () => UiWidgets.GlyphButton(gui, stop, UiIcon.Stop, Color.Style.Action.Stop, view.Controls))
		    && view.Controls)
		{
			AthRequests.Stop();
		}
	}

	public static ImRect Centered(ImRect rect, float width, float height)
	{
		return new ImRect(rect.Center.x - width * 0.5f, rect.Center.y - height * 0.5f, width, height);
	}

	/// <summary>Pause, or once the run is over, the recap.</summary>
	private static void DrawFirstGlyph(ImGui gui, ImRect rect, IHuntRun run, RunHudView view)
	{
		if (view.Over)
		{
			DrawRecapGlyph(gui, rect, run);
			return;
		}

		if (UiWidgets.GlyphButton(gui, rect, view.Paused ? UiIcon.Play : UiIcon.Pause,
			    view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause,
			    ControlPanel.CanPause(view)))
		{
			run.TogglePause();
		}
	}

	private static void DrawRecapGlyph(ImGui gui, ImRect rect, IHuntRun run)
	{
		if (!UiWidgets.GlyphButton(gui, rect, UiIcon.Info, Color.Style.Action.Resume, true))
		{
			return;
		}

		run.ShowReport();
	}

	/// <summary>The square a medal's icon sits in: at the left of its count, the digits right after it.</summary>
	private static ImRect Icon(ImGui gui, ImRect cell)
	{
		float size = gui.GetRowHeight() * _iconRows;
		float x = cell.Center.x - MedalWidth(gui) * 0.5f;

		return new ImRect(x, cell.Center.y - size * 0.5f, size, size);
	}

	private static void Count(ImGui gui, ImRect cell, int count, Color32 colour)
	{
		float row = gui.GetRowHeight();
		float height = row * DigitRows;
		string text = UiNumbers.Text(count);
		ImRect icon = Icon(gui, cell);
		float x = icon.Right + gui.Style.Layout.InnerSpacing;
		float width = Mathf.Min(UiSegments.Width(text, height), cell.Right - x);

		UiSegments.Draw(gui, new ImRect(x, cell.Center.y - height * 0.5f, width, height), text, colour,
			Color.Style.Surface.Segment);
	}

	private static Color32 Tint(ImGui gui, int count, Color32 colour)
	{
		return count == 0 ? UiText.Muted(gui) : colour;
	}

	/// <summary>
	///     The skip as a plain button, as wide as what is on it: what it costs, and beside it the badge that says
	///     why.
	/// </summary>
	private static bool SkipButton(ImGui gui, ImRect section, RunHudView view, bool racing, MedalArt medals)
	{
		float row = gui.GetRowHeight();
		float width = CostWidth(gui, view) + gui.Style.Layout.InnerSpacing + row * (_iconRows + _skipPadRows * 2f);
		ImRect rect = Centered(section, Mathf.Min(width, section.W), Mathf.Min(row * ButtonRows, section.H));

		if (!racing)
		{
			UiWidgets.DisabledFace(gui, rect);
			SkipContent(gui, rect, view, UiText.Muted(gui), medals);

			return false;
		}

		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool clicked = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		ImRect drawn = UiWidgets.ButtonFace(gui, rect, id, focused);

		SkipContent(gui, drawn, view, view.SkipCostColour, medals);

		return clicked;
	}

	private static void SkipContent(ImGui gui, ImRect rect, RunHudView view, Color32 colour, MedalArt medals)
	{
		float row = gui.GetRowHeight();
		float badge = row * _iconRows;
		float gap = gui.Style.Layout.InnerSpacing;
		float cost = Mathf.Min(CostWidth(gui, view), rect.W - row * _skipPadRows * 2f - badge - gap);
		float x = rect.Center.x - (cost + gap + badge) * 0.5f;

		Cost(gui, new ImRect(x, rect.Y, cost, rect.H), view, colour);
		ControlPanel.SkipBadge(gui, new ImRect(x + cost + gap, rect.Center.y - badge * 0.5f, badge, badge),
			view.NextSkipKind, medals, view.Goal, view.SkipMedal);
	}

	/// <summary>A penalty is a time, so it reads like the clock. Every other cost is a word.</summary>
	private static void Cost(ImGui gui, ImRect cell, RunHudView view, Color32 colour)
	{
		if (view.NextSkipKind == SkipKind.Penalty)
		{
			float height = gui.GetRowHeight() * DigitRows;

			UiSegments.Draw(gui, new ImRect(cell.X, cell.Center.y - height * 0.5f, cell.W, height), view.NextSkip,
				colour, Color.Style.Surface.Segment);

			return;
		}

		float size = gui.Style.Layout.TextSize * _costSize;
		float line = UiText.LineHeight(gui, size);

		UiText.Draw(gui, view.NextSkip, colour, new ImRect(cell.X, cell.Center.y - line * 0.5f, cell.W, line), size,
			0f);
	}

	private static float CostWidth(ImGui gui, RunHudView view)
	{
		if (view.NextSkipKind == SkipKind.Penalty)
		{
			return UiSegments.Width(view.NextSkip, gui.GetRowHeight() * DigitRows);
		}

		return UiText.Width(gui, view.NextSkip, gui.Style.Layout.TextSize * _costSize);
	}
}
