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
///     the band, so the band bulges out around it, away from the edge. The Run Controls slide out under the bulge as
///     a tab, one under the other.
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

	private readonly MedalArt _medals;

	private bool _mouseOver;

	public RunBarColumn(MedalArt medals)
	{
		_medals = medals;
	}

	public bool MouseOver => _mouseOver;

	/// <summary>
	///     The band against the side and at the height the settings pick. <paramref name="reveal" /> is how far the
	///     controls are out; <paramref name="author" /> is the author count's color, green after a new one.
	/// </summary>
	/// <summary>How much room the band takes with its bulge or the tab all the way out, whichever is wider.</summary>
	public static Vector2 Footprint(ImGui gui)
	{
		return new Vector2(BodyWidth(gui) + Mathf.Max(Bulge(gui), TabSize(gui).x), BodyHeight(gui));
	}

	public void Draw(ImGui gui, IHuntRun run, RunHudView view, HudVertical vertical, HudHorizontal horizontal,
		float reveal, Color32 author)
	{
		float height = BodyHeight(gui);
		float tab = TabSize(gui).x * UiMotion.Ease(reveal);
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
		ImRect clock = Clock(gui, content, left);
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
	private static ImRect Clock(ImGui gui, ImRect content, bool left)
	{
		float row = gui.GetRowHeight();
		float width = row * RunBarBand.ClockWidthRows;
		float height = row * RunBarBand.ClockHeightRows;
		float y = content.Top - row * _medalRows * 3f - row * RunBarBand.SectionGapRows * 2f - height;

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
			new ImRect(x, content.Top - medal * 2f, width, medal), new ImRect(x, content.Top - medal * 3f, width, medal),
			view, author, _medals);
		RunOverlay.DrawClock(gui, view, clock);
		Divider(gui, broken.Top + gap, content);
		RunBarBand.DrawSkips(gui, skip, broken, view, _medals);
	}

	private static void Divider(ImGui gui, float y, ImRect content)
	{
		RunBarBand.Divider(gui, new ImRect(content.X + content.W * 0.15f, y, content.W * 0.7f, 1f));
	}

	/// <summary>
	///     The tab under the bulge, on the side away from the edge, sliding out from under the band. Not drawn at all
	///     while fully in, so a button cannot be clicked through the band's edge.
	/// </summary>
	private static void DrawTab(ImGui gui, ImRect body, ImRect bulge, IHuntRun run, RunHudView view, bool left,
		float reveal, Color32 back)
	{
		if (reveal <= 0f)
		{
			return;
		}

		Vector2 size = TabSize(gui);
		float y = bulge.Y - size.y;
		float shown = size.x * UiMotion.Ease(reveal);
		ImRect tab = new(left ? body.Right : body.X - size.x, y, size.x, size.y);

		gui.Canvas.PushClipRect(new ImRect(left ? body.Right : body.X - shown, y, shown, size.y));

		try
		{
			RunBarBand.DrawTab(gui, tab, OuterRadius(gui, left), back, run, view, true);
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

	/// <summary>The stacked tab: the Horizontal layout's turned on its side.</summary>
	private static Vector2 TabSize(ImGui gui)
	{
		Vector2 size = RunBarBand.TabSize(gui);

		return new Vector2(size.y, size.x);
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
	private static float BodyHeight(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + _medalRows * 3f + RunBarBand.ClockHeightRows +
		                             _skipRows + RunBarBand.ButtonRows + RunBarBand.SectionGapRows * 8f);
	}
}
