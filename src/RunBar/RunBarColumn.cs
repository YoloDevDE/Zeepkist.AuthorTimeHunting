using System.Collections.Generic;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The Run Bar's Vertical layout: one narrow band standing against the screen's left or right edge, the timeline
///     down its edge, and on it the medals, the clock, Skip and Broken one under the other. The clock is wider than
///     the band, so the band bulges out around it, away from the edge. Under the bulge a tab holds the rule code,
///     and the Run Controls slide out in it, one under the other.
/// </summary>
public class RunBarColumn
{
	private const string _windowTitle = "ATH Run Bar Column";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How wide the strip of the band is, in rows, where its frames give way to the bulge's.</summary>
	private const float _seamRows = 0.3f;

	/// <summary>How tall a medal's row and Skip's section are, in rows.</summary>
	private const float _medalRows = 1.2f;

	private const float _skipRows = 1.4f;

	/// <summary>How wide the medals, Skip and Broken are, in rows: a medal with two digits, a skip with its cost.</summary>
	private const float _sectionRows = 3f;

	/// <summary>How wide the rule code gets before it breaks into another line, in rows, unless it gets too tall.</summary>
	private const float _codeRows = 3f;

	private readonly MedalArt _medals;

	private bool _mouseOver;

	public RunBarColumn(MedalArt medals)
	{
		_medals = medals;
	}

	public bool MouseOver => _mouseOver;

	/// <summary>How much room the band takes with its bulge or the tab all the way out, whichever is wider.</summary>
	public static Vector2 Footprint(ImGui gui, RunHudView view)
	{
		return new Vector2(BodyWidth(gui) + Mathf.Max(Bulge(gui), TabSize(gui, view, 1f).x), BodyHeight(gui, view));
	}

	/// <summary>
	///     The band against the side and at the height the settings pick. <paramref name="reveal" /> is how far the
	///     controls are out; <paramref name="author" /> is the author count's color, green after a new one.
	/// </summary>
	public void Draw(ImGui gui, IHuntRun run, RunHudView view, HudVertical vertical, HudHorizontal horizontal,
		float reveal, Color32 author)
	{
		float height = BodyHeight(gui, view);
		float tab = TabSize(gui, view, UiMotion.Ease(reveal)).x;
		ImRect rect = RunBarPlacement.Place(gui, vertical, horizontal, BodyWidth(gui) + Mathf.Max(Bulge(gui), tab),
			height, height);
		Color32 back = RunBarBand.Back(gui);
		ImStyleWindow previous = gui.Style.Window;

		RunBarBand.Bare(gui);

		try
		{
			DrawWindow(gui, rect, run, view, horizontal == HudHorizontal.Left, reveal, author, back);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	private void DrawWindow(ImGui gui, ImRect rect, IHuntRun run, RunHudView view, bool left, float reveal,
		Color32 author, Color32 back)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOver, rect, _windowFlags))
		{
			return;
		}

		try
		{
			DrawContent(gui, rect, run, view, left, reveal, author, back);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>
	///     The band against the edge with the bulge around the clock, the timeline down that edge, the sections beside
	///     it, the tab under the bulge.
	/// </summary>
	private void DrawContent(ImGui gui, ImRect rect, IHuntRun run, RunHudView view, bool left, float reveal,
		Color32 author, Color32 back)
	{
		float row = gui.GetRowHeight();
		float pad = row * RunBarBand.PadRows;
		float strip = row * RunBarBand.StripRows;
		float sections = row * _sectionRows;
		float end = pad + row * RunBarBand.SectionGapRows;
		float width = BodyWidth(gui);

		ImRect body = new(left ? rect.X : rect.Right - width, rect.Y, width, rect.H);
		ImRect content = new(left ? body.Right - pad - sections : body.X + pad, body.Y + end, sections,
			body.H - end * 2f);
		ImRect clock = Clock(gui, content, view, left);
		ImRect bulge = Bulge(gui, body, clock, left);

		gui.Canvas.Rect(body, back, RunBarBand.Radius(gui));
		gui.Canvas.Rect(bulge, back, OuterRadius(gui, left));
		DrawFrames(gui, body, bulge, left, view);
		UiWidgets.TimelineDown(gui, new ImRect(left ? body.X + pad : body.Right - pad - strip, body.Y + pad, strip,
			body.H - pad * 2f), view.Timeline, view.Minute);

		DrawSections(gui, content, clock, view, author);
		DrawTab(gui, body, bulge, run, view, left, reveal, back);
	}

	/// <summary>
	///     The Warning Frame and Quick Edit's frame around the band and its bulge as one shape: each drawn around
	///     both, but cut away where the bulge meets the band, so no line runs between them.
	/// </summary>
	private static void DrawFrames(ImGui gui, ImRect body, ImRect bulge, bool left, RunHudView view)
	{
		float margin = gui.GetRowHeight();
		float seam = gui.GetRowHeight() * _seamRows;
		float awayX = left ? body.X - margin : body.X + seam;
		float edgeX = left ? body.Right : bulge.X - margin;

		DrawFramesIn(gui, new ImRect(body.X - margin, bulge.Top, body.W + margin * 2f, body.Top + margin - bulge.Top),
			body, RunBarBand.Radius(gui), view);
		DrawFramesIn(gui, new ImRect(body.X - margin, body.Y - margin, body.W + margin * 2f,
			bulge.Y - body.Y + margin), body, RunBarBand.Radius(gui), view);
		DrawFramesIn(gui, new ImRect(awayX, bulge.Y, body.W + margin - seam, bulge.H), body, RunBarBand.Radius(gui),
			view);
		DrawFramesIn(gui, new ImRect(edgeX, bulge.Y - margin, bulge.W + margin, bulge.H + margin * 2f), bulge,
			OuterRadius(gui, left), view);
	}

	/// <summary>Both frames around <paramref name="rect" />, only as far as <paramref name="clip" /> reaches.</summary>
	private static void DrawFramesIn(ImGui gui, ImRect clip, ImRect rect, ImRectRadius radius, RunHudView view)
	{
		gui.Canvas.PushClipRect(clip);

		try
		{
			UiWarningFrame.Draw(gui, rect, radius, view);
			QuickEditFrame.Draw(gui, rect, radius, HudTarget.RunBar);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>The clock under the medals: as wide as on every other layout, from the sections' edge outward.</summary>
	private static ImRect Clock(ImGui gui, ImRect content, RunHudView view, bool left)
	{
		float row = gui.GetRowHeight();
		float width = row * RunBarBand.ClockWidthRows;
		float height = row * RunBarBand.ClockHeightRows;
		float medals = row * _medalRows * RunBarBand.MedalCounts(view);
		float y = content.Top - medals - row * RunBarBand.SectionGapRows * 2f - height;

		return new ImRect(left ? content.X : content.Right - width, y, width, height);
	}

	/// <summary>The band's bulge around the clock, from the band's side to just past the clock.</summary>
	private static ImRect Bulge(ImGui gui, ImRect body, ImRect clock, bool left)
	{
		float pad = gui.GetRowHeight() * RunBarBand.PadRows;
		float height = clock.H + pad * 2f;

		if (left)
		{
			return new ImRect(body.Right, clock.Y - pad, clock.Right + pad - body.Right, height);
		}

		return new ImRect(clock.X - pad, clock.Y - pad, body.X - clock.X + pad, height);
	}

	/// <summary>Medals, clock, Skip and Broken from top to bottom, a hairline between each.</summary>
	private void DrawSections(ImGui gui, ImRect content, ImRect clock, RunHudView view, Color32 author)
	{
		float row = gui.GetRowHeight();
		float gap = row * RunBarBand.SectionGapRows;
		float medal = row * _medalRows;
		float x = content.X;
		float width = content.W;

		ImRect skip = new(x, clock.Y - gap * 2f - row * _skipRows, width, row * _skipRows);
		ImRect broken = new(x, skip.Y - gap * 2f - row * RunBarBand.ButtonRows, width, row * RunBarBand.ButtonRows);

		RunBarBand.DrawMedals(gui, new ImRect(x, content.Top - medal, width, medal),
			new ImRect(x, content.Top - medal * 2f, width, medal),
			new ImRect(x, content.Top - medal * RunBarBand.MedalCounts(view), width, medal), view, author, _medals);
		RunOverlay.DrawClock(gui, view, clock);
		Divider(gui, broken.Top + gap, content);
		RunBarBand.DrawSkips(gui, skip, broken, view, _medals);
	}

	private static void Divider(ImGui gui, float y, ImRect content)
	{
		RunBarBand.Divider(gui, new ImRect(content.X + content.W * 0.15f, y, content.W * 0.7f, 1f));
	}

	/// <summary>
	///     The tab under the bulge, on the side away from the edge: the rule code at its outer end, and the controls
	///     between it and the band as far as they are out.
	/// </summary>
	private static void DrawTab(ImGui gui, ImRect body, ImRect bulge, IHuntRun run, RunHudView view, bool left,
		float reveal, Color32 back)
	{
		float ease = UiMotion.Ease(reveal);
		float code = CodeSize(gui, view, ease).x;
		Vector2 size = TabSize(gui, view, ease);
		ImRect tab = new(left ? body.Right : body.X - size.x, bulge.Y - size.y, size.x, size.y);

		if (size.x <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(tab, back, OuterRadius(gui, left));
		RunBarCode.DrawStacked(gui, new ImRect(left ? tab.Right - code : tab.X, tab.Y, code, tab.H), view,
			CodeLines(gui, view), ease);
		DrawControls(gui, new ImRect(left ? tab.X : tab.X + code, tab.Y, tab.W - code, tab.H), run, view, left);
	}

	/// <summary>
	///     The controls, only as much of them as <paramref name="shown" /> has room for. Not drawn at all while fully
	///     in, so a button cannot be clicked through the band's edge.
	/// </summary>
	private static void DrawControls(ImGui gui, ImRect shown, IHuntRun run, RunHudView view, bool left)
	{
		if (shown.W <= 0f)
		{
			return;
		}

		Vector2 size = ControlsSize(gui);

		gui.Canvas.PushClipRect(shown);

		try
		{
			RunBarBand.DrawControls(gui, new ImRect(left ? shown.X : shown.Right - size.x, shown.Top - size.y, size.x,
				size.y), run, view, true);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>Round on the side away from the edge, square where it grows out of the band.</summary>
	private static ImRectRadius OuterRadius(ImGui gui, bool left)
	{
		float radius = RunBarBand.Radius(gui);

		if (left)
		{
			return new ImRectRadius(0f, radius, radius);
		}

		return new ImRectRadius(radius, 0f, 0f, radius);
	}

	/// <summary>The tab as far as it is out. All the way in, it is only as big as the rule code.</summary>
	private static Vector2 TabSize(ImGui gui, RunHudView view, float ease)
	{
		Vector2 controls = ControlsSize(gui) * ease;
		Vector2 code = CodeSize(gui, view, ease);

		return new Vector2(controls.x + code.x, Mathf.Max(controls.y, code.y));
	}

	/// <summary>The controls stacked: the Horizontal layout's turned on their side.</summary>
	private static Vector2 ControlsSize(ImGui gui)
	{
		Vector2 size = RunBarBand.ControlsSize(gui);

		return new Vector2(size.y, size.x);
	}

	/// <summary>The rule code and the room around it, or nothing without one.</summary>
	private static Vector2 CodeSize(ImGui gui, RunHudView view, float ease)
	{
		Vector2 code = RunBarCode.StackedSize(gui, CodeLines(gui, view), ease);
		float pad = gui.GetRowHeight() * RunBarBand.TabPadRows * 2f;

		return code.x <= 0f ? Vector2.zero : new Vector2(code.x + pad, code.y + pad);
	}

	/// <summary>The rule code in lines as narrow as they can be without getting taller than the controls.</summary>
	private static List<string> CodeLines(ImGui gui, RunHudView view)
	{
		float row = gui.GetRowHeight();
		float width = row * _codeRows;
		float tallest = ControlsSize(gui).y - row * RunBarBand.TabPadRows * 2f;
		List<string> lines = RunBarCode.Lines(gui, view, width);

		while (lines.Count > 1 && RunBarCode.StackedSize(gui, lines, 1f).y > tallest)
		{
			width += row;
			lines = RunBarCode.Lines(gui, view, width);
		}

		return lines;
	}

	/// <summary>How far the bulge reaches past the band.</summary>
	private static float Bulge(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.ClockWidthRows - _sectionRows);
	}

	private static float BodyWidth(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + RunBarBand.StripRows + RunBarBand.StripGapRows +
		                             _sectionRows);
	}

	/// <summary>The sections and the room around them: a hairline with its gaps between each two, a gap at each end.</summary>
	private static float BodyHeight(ImGui gui, RunHudView view)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + _medalRows * RunBarBand.MedalCounts(view) +
		                             RunBarBand.ClockHeightRows +
		                             _skipRows + RunBarBand.ButtonRows + RunBarBand.SectionGapRows * 8f);
	}
}
