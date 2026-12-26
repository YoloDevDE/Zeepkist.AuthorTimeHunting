using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The Run Bar's Horizontal layout: one band along the screen's top or bottom edge, the timeline along its edge,
///     and on it the medals, the clock, Skip and Broken side by side. The Run Controls slide out of it under the
///     clock as a tab, away from the edge.
/// </summary>
public class RunBarRow
{
	private const string _windowTitle = "ATH Run Bar Row";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How wide Skip's section is, in rows.</summary>
	private const float _skipRows = 4f;

	private readonly MedalArt _medals;

	private bool _mouseOver;

	public RunBarRow(MedalArt medals)
	{
		_medals = medals;
	}

	public bool MouseOver => _mouseOver;

	/// <summary>How much room the band takes with the tab all the way out, so nothing has to move when it comes.</summary>
	public static Vector2 Footprint(ImGui gui)
	{
		return new Vector2(BodyWidth(gui), BodyHeight(gui) + RunBarBand.TabSize(gui).y);
	}

	/// <summary>
	///     The band against the edge and on the side the settings pick. <paramref name="reveal" /> is how far the
	///     controls are out; <paramref name="author" /> is the author count's color, green after a new one.
	/// </summary>
	public void Draw(ImGui gui, IHuntRun run, RunHudView view, HudVertical vertical, HudHorizontal horizontal,
		float reveal, Color32 author)
	{
		float height = BodyHeight(gui);
		float tab = RunBarBand.TabSize(gui).y * UiMotion.Ease(reveal);
		ImRect rect = RunBarPlacement.Place(gui, vertical, horizontal, BodyWidth(gui), height + tab, height);
		Color32 back = RunBarBand.Back(gui);
		ImStyleWindow previous = gui.Style.Window;

		RunBarBand.Bare(gui);

		try
		{
			DrawWindow(gui, rect, run, view, vertical == HudVertical.Bottom, reveal, author, back);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	private void DrawWindow(ImGui gui, ImRect rect, IHuntRun run, RunHudView view, bool bottom, float reveal,
		Color32 author, Color32 back)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOver, rect, _windowFlags))
		{
			return;
		}

		try
		{
			DrawContent(gui, rect, run, view, bottom, reveal, author, back);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The band against the edge, the timeline along that edge, the sections beside it, the tab past them.</summary>
	private void DrawContent(ImGui gui, ImRect rect, IHuntRun run, RunHudView view, bool bottom, float reveal,
		Color32 author, Color32 back)
	{
		float row = gui.GetRowHeight();
		float pad = row * RunBarBand.PadRows;
		float strip = row * RunBarBand.StripRows;
		float sections = row * RunBarBand.ClockHeightRows;
		float end = pad + row * RunBarBand.SectionGapRows;
		float height = BodyHeight(gui);

		ImRect body = new(rect.X, bottom ? rect.Y : rect.Top - height, rect.W, height);
		ImRect content = new(body.X + end, bottom ? body.Top - pad - sections : body.Y + pad, body.W - end * 2f,
			sections);

		gui.Canvas.Rect(body, back, RunBarBand.Radius(gui));
		UiWarningFrame.Draw(gui, body, RunBarBand.Radius(gui), view);
		QuickEditFrame.Draw(gui, body, RunBarBand.Radius(gui), HudTarget.RunBar);
		UiWidgets.Timeline(gui, new ImRect(body.X + pad, bottom ? body.Y + pad : body.Top - pad - strip,
			body.W - pad * 2f, strip), view.Timeline, view.Minute);

		ImRect clock = DrawSections(gui, content, view, author);

		DrawTab(gui, body, clock, run, view, bottom, reveal, back);
	}

	/// <summary>Medals, clock, Skip and Broken from left to right, a hairline between each. Returns the clock's place.</summary>
	private ImRect DrawSections(ImGui gui, ImRect content, RunHudView view, Color32 author)
	{
		float row = gui.GetRowHeight();
		float gap = row * RunBarBand.SectionGapRows;
		float medal = RunBarBand.MedalWidth(gui);
		float step = medal + gui.Style.Layout.Spacing;
		float y = content.Y;
		float height = content.H;

		ImRect clock = new(content.X + MedalsWidth(gui) + gap * 2f, y, row * RunBarBand.ClockWidthRows, height);
		ImRect skip = new(clock.Right + gap * 2f, y, row * _skipRows, height);
		ImRect broken = new(skip.Right + gap * 2f, y, row * RunBarBand.ButtonRows, height);

		RunBarBand.DrawMedals(gui, new ImRect(content.X, y, medal, height), new ImRect(content.X + step, y, medal, height),
			new ImRect(content.X + step * 2f, y, medal, height), view, author, _medals);
		Divider(gui, clock.X - gap, content);
		RunOverlay.DrawClock(gui, view, clock);
		Divider(gui, skip.X - gap, content);
		Divider(gui, broken.X - gap, content);
		RunBarBand.DrawSkips(gui, skip, broken, view, _medals);

		return clock;
	}

	private static void Divider(ImGui gui, float x, ImRect content)
	{
		RunBarBand.Divider(gui, new ImRect(x, content.Y + content.H * 0.15f, 1f, content.H * 0.7f));
	}

	/// <summary>
	///     The tab under the clock - over it at the bottom of the screen. Not drawn at all while fully in, so a button
	///     cannot be clicked through the band's edge.
	/// </summary>
	private static void DrawTab(ImGui gui, ImRect body, ImRect clock, IHuntRun run, RunHudView view, bool bottom,
		float reveal, Color32 back)
	{
		if (reveal <= 0f)
		{
			return;
		}

		Vector2 size = RunBarBand.TabSize(gui);
		float radius = RunBarBand.Radius(gui);
		float x = clock.Center.x - size.x * 0.5f;

		if (bottom)
		{
			RunBarBand.DrawTab(gui, new ImRect(x, body.Top, size.x, size.y), new ImRectRadius(radius, radius),
				back, run, view, false);

			return;
		}

		RunBarBand.DrawTab(gui, new ImRect(x, body.Y - size.y, size.x, size.y), new ImRectRadius(0f, 0f, radius, radius),
			back, run, view, false);
	}

	private static float MedalsWidth(ImGui gui)
	{
		return RunBarBand.MedalWidth(gui) * 3f + gui.Style.Layout.Spacing * 2f;
	}

	/// <summary>The sections and the room around them: a hairline with its gaps between each two, a gap at each end.</summary>
	private static float BodyWidth(ImGui gui)
	{
		float row = gui.GetRowHeight();
		float sections = row * (RunBarBand.ClockWidthRows + _skipRows + RunBarBand.ButtonRows);

		return MedalsWidth(gui) + sections + row * (RunBarBand.SectionGapRows * 8f + RunBarBand.PadRows * 2f);
	}

	private static float BodyHeight(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + RunBarBand.StripRows + RunBarBand.StripGapRows +
		                             RunBarBand.ClockHeightRows);
	}
}
