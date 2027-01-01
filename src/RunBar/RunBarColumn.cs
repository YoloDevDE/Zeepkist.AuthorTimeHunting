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
///     The Hunt Bar's Vertical layout: one narrow band standing against the screen's left or right edge, the timeline
///     down its edge, and on it the medals, the clock, Skip and Broken one under the other. The clock is wider than
///     the band, so the band bulges out around it, away from the edge. Under the bulge a tab holds the rule code,
///     and the Hunt Controls slide out in it, one under the other; a message slides out over it, and the votes
///     to skip beside Skip. Compact, only the clock, the timeline and the rule code are left.
/// </summary>
public class RunBarColumn
{
	private const string _windowTitle = "ATH Run Bar Column";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How tall a medal's row and Skip's section are, in rows.</summary>
	private const float _medalRows = 1.2f;

	private const float _skipRows = 2.7f;

	/// <summary>How wide the medals, Skip and Broken are, in rows: a medal with two digits, a skip with its cost.</summary>
	private const float _sectionRows = 3.4f;

	/// <summary>How wide the rule code gets before it breaks into another line, in rows, unless it gets too tall.</summary>
	private const float _codeRows = 3f;

	/// <summary>How wide a message gets before it is written smaller, in rows.</summary>
	private const float _messageRows = 9f;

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
		return new Vector2(BodyWidth(gui) + Mathf.Max(Bulge(gui), TabSize(gui, view, 1f).x), BodyHeight(gui, view, 1f));
	}

	/// <summary>
	///     The band against the side and at the height the settings pick. <paramref name="reveal" /> is how far the
	///     controls are out, and <paramref name="open" /> how far what Compact tucks away is;
	///     <paramref name="author" /> is the author count's color, green after a new one.
	/// </summary>
	public void Draw(ImGui gui, IHuntRun run, RunHudView view, HudVertical vertical, HudHorizontal horizontal,
		float reveal, float open, Color32 author)
	{
		float height = BodyHeight(gui, view, open) + Overhang(gui, view, reveal, open);
		float drawers = Mathf.Max(MessageWidth(gui), VotesWidth(gui));
		float tab = Mathf.Max(TabSize(gui, view, UiMotion.Ease(reveal)).x, drawers);
		ImRect rect = RunBarPlacement.Place(gui, vertical, horizontal, BodyWidth(gui) + Mathf.Max(Bulge(gui), tab),
			height, height);
		Color32 back = RunBarBand.Back(gui);
		ImStyleWindow previous = gui.Style.Window;

		RunBarBand.Bare(gui);

		try
		{
			DrawWindow(gui, rect, run, view, horizontal == HudHorizontal.Left, reveal, open, author, back);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	private void DrawWindow(ImGui gui, ImRect rect, IHuntRun run, RunHudView view, bool left, float reveal, float open,
		Color32 author, Color32 back)
	{
		bool shown = true;

		if (!gui.BeginWindow(_windowTitle, ref shown, ref _mouseOver, rect, _windowFlags))
		{
			return;
		}

		try
		{
			DrawContent(gui, rect, run, view, left, reveal, open, author, back);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>
	///     The band against the edge with the bulge around the clock, the timeline down that edge, the sections beside
	///     it, the tab under the bulge. The band closes on the clock: the sections keep their place around it and are cut
	///     off at its ends.
	/// </summary>
	private void DrawContent(ImGui gui, ImRect rect, IHuntRun run, RunHudView view, bool left, float reveal, float open,
		Color32 author, Color32 back)
	{
		float row = gui.GetRowHeight();
		float pad = row * RunBarBand.PadRows;
		float strip = row * RunBarBand.StripRows;
		float sections = row * _sectionRows;
		float end = pad + row * RunBarBand.SectionGapRows;
		float width = BodyWidth(gui);
		float height = BodyHeight(gui, view, open);
		float full = BodyHeight(gui, view, 1f);
		float tucked = (OverClock(gui, view) - pad) * (1f - open);

		ImRect body = new(left ? rect.X : rect.Right - width, rect.Top - height, width, height);
		ImRect content = new(left ? body.Right - pad - sections : body.X + pad, body.Top + tucked - full + end, sections,
			full - end * 2f);
		ImRect clock = Clock(gui, content, view, left);
		ImRect bulge = Bulge(gui, body, clock, left);

		DrawBack(gui, body, bulge, left, view, back);

		UiWidgets.TimelineDown(gui, new ImRect(left ? body.X + pad : body.Right - pad - strip, body.Y + pad, strip,
			body.H - pad * 2f), view.Timeline, view.Minute);

		if (open > 0f)
		{
			DrawSections(gui, body, content, clock, view, author);
		}

		RunOverlay.DrawClock(gui, view, clock);
		DrawMessage(gui, body, bulge, left, back);
		DrawTab(gui, body, bulge, run, view, left, reveal, back);
		DrawVotes(gui, body, clock,
			bulge.Y - MessageDrawer.Height(gui, RunMessage.Out) - TabHeight(gui, view, reveal), left, back);
	}

	/// <summary>The band and its bulge with their frames. Compact, the band is no taller than the bulge, and both are one tile.</summary>
	private static void DrawBack(ImGui gui, ImRect body, ImRect bulge, bool left, RunHudView view, Color32 back)
	{
		float radius = RunBarBand.Radius(gui);

		if (body.H < bulge.H + radius * 4f)
		{
			ImRect tile = new(Mathf.Min(body.X, bulge.X), body.Y, body.W + bulge.W, body.H);

			gui.Canvas.Rect(tile, back, radius);
			UiWarningFrame.Draw(gui, tile, radius, view);
			QuickEditFrame.Draw(gui, tile, radius, HudTarget.RunBar);
			return;
		}

		gui.Canvas.Rect(body, back, radius);
		gui.Canvas.Rect(bulge, back, OuterRadius(gui, left));
		DrawFrames(gui, body, bulge, left, view);
	}

	/// <summary>The Warning Frame and the HUD Editor's frame around the band and its bulge as one shape.</summary>
	private static void DrawFrames(ImGui gui, ImRect body, ImRect bulge, bool left, RunHudView view)
	{
		BulgedBand band = new(body, bulge, left, RunBarBand.Radius(gui));

		UiWarningFrame.Draw(gui, view, (inset, thickness, colour) => band.Outline(gui, inset, thickness, colour));
		QuickEditFrame.Draw(band.Bounds, HudTarget.RunBar, (thickness, colour) => band.Outline(gui, 0f, thickness, colour));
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

	/// <summary>
	///     Medals over the clock, Skip and Broken under it, a hairline between each two, cut off where
	///     <paramref name="body" /> ends.
	/// </summary>
	private void DrawSections(ImGui gui, ImRect body, ImRect content, ImRect clock, RunHudView view, Color32 author)
	{
		float row = gui.GetRowHeight();
		float gap = row * RunBarBand.SectionGapRows;
		float medal = row * _medalRows;
		float x = content.X;
		float width = content.W;

		ImRect skip = new(x, clock.Y - gap * 2f - row * _skipRows, width, row * _skipRows);
		ImRect broken = new(x, skip.Y - gap * 2f - row * RunBarBand.ButtonRows, width, row * RunBarBand.ButtonRows);

		gui.Canvas.PushClipRect(body);

		try
		{
			RunBarBand.DrawMedals(gui, index => new ImRect(x, content.Top - medal * (index + 1), width, medal), view, author,
				_medals);
			DivideFreeSkips(gui, medal, content, view);
			Divider(gui, broken.Top + gap, content);
			RunBarBand.DrawSkips(gui, skip, broken, view, _medals, true);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>The hairline above the free skips, which are the last of the counts.</summary>
	private static void DivideFreeSkips(ImGui gui, float medal, ImRect content, RunHudView view)
	{
		if (view.FreeSkips == null)
		{
			return;
		}

		Divider(gui, content.Top - medal * (RunBarBand.MedalCounts(view) - 1), content);
	}

	private static void Divider(ImGui gui, float y, ImRect content)
	{
		RunBarBand.Divider(gui, new ImRect(content.X + content.W * 0.15f, y, content.W * 0.7f, 1f));
	}

	/// <summary>A message sliding down from the clock's bulge, over the tab.</summary>
	private static void DrawMessage(ImGui gui, ImRect body, ImRect bulge, bool left, Color32 back)
	{
		float height = MessageDrawer.Height(gui, RunMessage.Out);
		float width = MessageWidth(gui);
		ImRect drawer = new(left ? body.Right : body.X - width, bulge.Y - height, width, height);

		if (height <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(drawer, back, OuterRadius(gui, left));
		MessageDrawer.Draw(gui, drawer, RunMessage.Line, RunMessage.LineColour, false);
	}

	/// <summary>Never narrower than the bulge it slides out of, and nothing while it is in.</summary>
	private static float MessageWidth(ImGui gui)
	{
		if (RunMessage.Out <= 0f)
		{
			return 0f;
		}

		return Mathf.Max(MessageDrawer.Width(gui, RunMessage.Line, gui.GetRowHeight() * _messageRows), Bulge(gui));
	}

	/// <summary>
	///     The votes to skip, sliding out sideways beside Skip, or lower where the tab hangs down to
	///     <paramref name="free" />.
	/// </summary>
	private static void DrawVotes(ImGui gui, ImRect body, ImRect clock, float free, bool left, Color32 back)
	{
		float row = gui.GetRowHeight();
		float width = VotesWidth(gui);
		float height = MessageDrawer.Height(gui, 1f);
		float skip = clock.Y - row * (RunBarBand.SectionGapRows * 2f + _skipRows * 0.5f);
		float y = Mathf.Max(body.Y, Mathf.Min(skip - height * 0.5f, free - row * RunBarBand.SectionGapRows - height));
		ImRect drawer = new(left ? body.Right : body.X - width, y, width, height);

		if (width <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(drawer, back, OuterRadius(gui, left));
		MessageDrawer.Draw(gui, drawer, VoteMessage.Line, VoteMessage.LineColour, false);
	}

	/// <summary>How far the votes are out to the side.</summary>
	private static float VotesWidth(ImGui gui)
	{
		return MessageDrawer.Width(gui, VoteMessage.Line, gui.GetRowHeight() * _messageRows) * VoteMessage.Out;
	}

	/// <summary>How far the tab hangs down under the bulge, or 0 while nothing is in it.</summary>
	private static float TabHeight(ImGui gui, RunHudView view, float reveal)
	{
		Vector2 size = TabSize(gui, view, UiMotion.Ease(reveal));

		return size.x <= 0f ? 0f : size.y;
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
		ImRect tab = new(left ? body.Right : body.X - size.x, bulge.Y - MessageDrawer.Height(gui, RunMessage.Out) - size.y,
			size.x, size.y);

		if (size.x <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(tab, back, OuterRadius(gui, left));
		gui.Canvas.PushClipRect(tab);

		try
		{
			RunBarCode.DrawStacked(gui, new ImRect(left ? tab.Right - code : tab.X, tab.Y, code, tab.H), view,
				CodeLines(gui, view), ease);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}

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

	/// <summary>The tab as far as it is out. With the controls in, it is only as big as the rule code.</summary>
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
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + RunBarBand.StripRows + RunBarBand.StripGapRows + _sectionRows);
	}

	/// <summary>
	///     How far the message and the tab under the bulge reach past the band's lower end: not at all with everything out,
	///     where Skip and Broken stand beside them.
	/// </summary>
	private static float Overhang(ImGui gui, RunHudView view, float reveal, float open)
	{
		float beside = gui.GetRowHeight() * (_skipRows + RunBarBand.ButtonRows + RunBarBand.SectionGapRows * 5f) * open;

		return Mathf.Max(0f, MessageDrawer.Height(gui, RunMessage.Out) + TabHeight(gui, view, reveal) - beside);
	}

	/// <summary>The sections and the room around them: a hairline with its gaps between each two, a gap at each end.</summary>
	private static float BodyHeight(ImGui gui, RunHudView view, float open)
	{
		float sections = _medalRows * RunBarBand.MedalCounts(view) + _skipRows + RunBarBand.ButtonRows +
		                 RunBarBand.SectionGapRows * 8f;

		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + RunBarBand.ClockHeightRows + sections * open);
	}

	/// <summary>How far under the band's top the clock starts with everything out: past the medals and the gaps around them.</summary>
	private static float OverClock(ImGui gui, RunHudView view)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows + _medalRows * RunBarBand.MedalCounts(view) +
		                             RunBarBand.SectionGapRows * 3f);
	}
}
