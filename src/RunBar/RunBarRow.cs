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
///     The Hunt Bar's Horizontal layout: one band along the screen's top or bottom edge, the timeline along its edge, and
///     on it the medals, the clock, Skip and Broken side by side, the clock in the middle. Under the clock, away from
///     the edge, a tab holds the rule code, and the Hunt Controls slide out in it; a message slides out over it, and the votes
///     to skip under Skip. Compact, only the clock, the timeline and the rule code are left.
/// </summary>
public class RunBarRow
{
	private const string _windowTitle = "ATH Run Bar Row";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How wide Skip's section is, in rows.</summary>
	private const float _skipRows = 5.2f;

	/// <summary>The room more the medals need once the free skips stand behind their hairline, in rows.</summary>
	private const float _dividedRows = 1.6f;

	/// <summary>How wide the rule code gets before it breaks into another line, in rows.</summary>
	private const float _codeRows = 12f;

	private readonly MedalArt _medals;

	private bool _mouseOver;

	public RunBarRow(MedalArt medals)
	{
		_medals = medals;
	}

	public bool MouseOver => _mouseOver;

	/// <summary>Where the band and what is out under it stood last frame.</summary>
	public ImRect Place { get; private set; }

	/// <summary>How much room the band takes with the tab all the way out, so nothing has to move when it comes.</summary>
	public static Vector2 Footprint(ImGui gui, RunHudView view)
	{
		return new Vector2(BodyWidth(gui, view, 1f), BodyHeight(gui) + TabSize(gui, view, 1f).y);
	}

	/// <summary>
	///     The band against the edge and on the side the settings pick. <paramref name="reveal" /> is how far the
	///     controls are out, and <paramref name="open" /> how far what Compact tucks away is;
	///     <paramref name="author" /> is the author count's color, green after a new one.
	/// </summary>
	public void Draw(
		ImGui gui,
		IHuntRun run,
		RunHudView view,
		HudVertical vertical,
		HudHorizontal horizontal,
		float reveal,
		float open,
		Color32 author
	)
	{
		float height = BodyHeight(gui);
		float message = MessageDrawer.Height(gui, RunMessage.Out);
		float tab = Mathf.Max(TabSize(gui, view, UiMotion.Ease(reveal)).y + message, MessageDrawer.Height(gui, VoteMessage.Out));
		ImRect rect = RunBarPlacement.Place(gui, vertical, horizontal, BodyWidth(gui, view, open), height + tab, height);
		Color32 back = RunBarBand.Back(gui);
		ImStyleWindow previous = gui.Style.Window;

		Place = rect;

		RunBarBand.Bare(gui);

		try
		{
			DrawWindow(gui, rect, run, view, vertical == HudVertical.Bottom, reveal, open, author, back);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	private static float BodyHeight(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + RunBarBand.StripRows + RunBarBand.StripGapRows +
		                             RunBarBand.ClockHeightRows);
	}

	/// <summary>
	///     The clock, its two sides and the room around them: a hairline with its gaps on each side, a gap at each end. Compact,
	///     only the clock and its room, but never narrower than the rule code under it.
	/// </summary>
	private static float BodyWidth(ImGui gui, RunHudView view, float open)
	{
		float row = gui.GetRowHeight();
		float sides = SideWidth(gui, view) * 2f + row * RunBarBand.SectionGapRows * 4f;

		float middle = row * (RunBarBand.ClockWidthRows + RunBarBand.SectionGapRows * 2f + RunBarBand.PadRows * 2f);
		float compact = Mathf.Max(middle, CodeSize(gui, view, 0f).x + RunBarBand.Radius(gui) * 2f);

		return Mathf.Lerp(compact, middle + sides, open);
	}

	private static List<string> CodeLines(ImGui gui, RunHudView view)
	{
		return RunBarCode.Lines(gui, view, gui.GetRowHeight() * _codeRows);
	}

	/// <summary>The rule code and the room around it, or nothing without one.</summary>
	private static Vector2 CodeSize(ImGui gui, RunHudView view, float ease)
	{
		Vector2 code = RunBarCode.BesideSize(gui, CodeLines(gui, view), ease);
		float pad = gui.GetRowHeight() * RunBarBand.TabPadRows;

		return code.y <= 0f ? Vector2.zero : new Vector2(code.x + pad * 4f, code.y + pad);
	}

	/// <summary>The hairline before the free skips, which are the last of the counts.</summary>
	private static void DivideFreeSkips(ImGui gui, float medal, ImRect content, RunHudView view)
	{
		if (view.FreeSkips == null)
		{
			return;
		}

		Divider(gui, content.X + medal * (RunBarBand.MedalCounts(view) - 1), content);
	}

	private static void Divider(ImGui gui, float x, ImRect content)
	{
		RunBarBand.Divider(gui, new ImRect(x, content.Y + content.H * 0.15f, 1f, content.H * 0.7f));
	}

	/// <summary>
	///     The controls, only as much of them as <paramref name="shown" /> has room for. Not drawn at all while fully
	///     in, so a button cannot be clicked through the band's edge.
	/// </summary>
	private static void DrawControls(ImGui gui, ImRect shown, IHuntRun run, RunHudView view, bool bottom)
	{
		if (shown.H <= 0f)
		{
			return;
		}

		Vector2 size = RunBarBand.ControlsSize(gui);

		gui.Canvas.PushClipRect(shown);

		try
		{
			RunBarBand.DrawControls(
				gui,
				new ImRect(shown.Center.x - size.x * 0.5f, bottom ? shown.Y : shown.Top - size.y, size.x, size.y),
				run,
				view,
				false
			);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>
	///     A message sliding out of the band under the clock, over the tab: never narrower than it, and round where it
	///     is wider.
	/// </summary>
	private static void DrawMessage(ImGui gui, ImRect body, ImRect clock, float tab, bool bottom, Color32 back)
	{
		float height = MessageDrawer.Height(gui, RunMessage.Out);
		float radius = RunBarBand.Radius(gui);
		float width = Mathf.Max(MessageWidth(gui, body), tab);
		float outer = width > tab ? radius : 0f;
		ImRect drawer = new(clock.Center.x - width * 0.5f, bottom ? body.Top : body.Y - height, width, height);
		ImRectRadius corners = bottom ? new ImRectRadius(outer, outer) : new ImRectRadius(0f, 0f, outer, outer);

		if (height <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(drawer, back, corners);
		MessageDrawer.DrawRunMessage(gui, drawer, bottom);
	}

	/// <summary>
	///     The tab under the clock - over it at the bottom of the screen: the rule code along its outer edge, and the
	///     controls between it and the band as far as they are out.
	/// </summary>
	private static void DrawTab(
		ImGui gui,
		ImRect body,
		ImRect clock,
		IHuntRun run,
		RunHudView view,
		bool bottom,
		float reveal,
		Color32 back
	)
	{
		float ease = UiMotion.Ease(reveal);
		float radius = RunBarBand.Radius(gui);
		float code = CodeSize(gui, view, ease).y;
		float message = MessageDrawer.Height(gui, RunMessage.Out);
		Vector2 size = TabSize(gui, view, ease);
		ImRect tab = new(clock.Center.x - size.x * 0.5f, bottom ? body.Top + message : body.Y - message - size.y, size.x, size.y);
		ImRectRadius corners = bottom ? new ImRectRadius(radius, radius) : new ImRectRadius(0f, 0f, radius, radius);

		if (size.y <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(tab, back, corners);
		gui.Canvas.PushClipRect(tab);

		try
		{
			RunBarCode.DrawBeside(
				gui,
				new ImRect(tab.X, bottom ? tab.Top - code : tab.Y, tab.W, code),
				view,
				CodeLines(gui, view),
				ease
			);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}

		DrawControls(gui, new ImRect(tab.X, bottom ? tab.Y : tab.Y + code, tab.W, tab.H - code), run, view, bottom);
	}

	/// <summary>
	///     The votes to skip, sliding out of the band under Skip, beside what is out under the clock,
	///     <paramref name="taken" /> wide: it moves aside for that, and gets narrower at the band's end.
	/// </summary>
	private static void DrawVotes(ImGui gui, ImRect body, ImRect clock, float taken, bool bottom, Color32 back)
	{
		float row = gui.GetRowHeight();
		float height = MessageDrawer.Height(gui, VoteMessage.Out);
		float radius = RunBarBand.Radius(gui);
		float left = clock.Center.x + taken * 0.5f + row * RunBarBand.SectionGapRows;
		float right = body.Right - radius;
		float width = MessageDrawer.Width(gui, VoteMessage.Line, right - left);
		float skip = clock.Right + row * (RunBarBand.SectionGapRows * 2f + _skipRows * 0.5f);
		ImRect drawer = new(
			Mathf.Clamp(skip - width * 0.5f, left, right - width),
			bottom ? body.Top : body.Y - height,
			width,
			height
		);
		ImRectRadius corners = bottom ? new ImRectRadius(radius, radius) : new ImRectRadius(0f, 0f, radius, radius);

		if (height <= 0f || width <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(drawer, back, corners);
		MessageDrawer.Draw(gui, drawer, VoteMessage.Line, VoteMessage.LineColour, bottom);
	}

	private static float MedalsWidth(ImGui gui, RunHudView view)
	{
		int counts = RunBarBand.MedalCounts(view);

		float divided = view.FreeSkips == null ? 0f : gui.GetRowHeight() * _dividedRows;

		return RunBarBand.MedalWidth(gui) * counts + gui.Style.Layout.Spacing * (counts - 1) + divided;
	}

	/// <summary>How wide the message is, or 0 while it is in.</summary>
	private static float MessageWidth(ImGui gui, ImRect body)
	{
		if (RunMessage.Out <= 0f)
		{
			return 0f;
		}

		return MessageDrawer.Width(gui, RunMessage.Line, body.W - RunBarBand.Radius(gui) * 2f);
	}

	/// <summary>How wide each side of the clock is: the medals or the buttons, whichever need more room.</summary>
	private static float SideWidth(ImGui gui, RunHudView view)
	{
		float buttons = gui.GetRowHeight() * (_skipRows + RunBarBand.SectionGapRows + RunBarBand.ButtonRows);

		return Mathf.Max(MedalsWidth(gui, view), buttons);
	}

	/// <summary>The tab as far as it is out. With the controls in, it is only as big as the rule code.</summary>
	private static Vector2 TabSize(ImGui gui, RunHudView view, float ease)
	{
		Vector2 controls = RunBarBand.ControlsSize(gui) * ease;
		Vector2 code = CodeSize(gui, view, ease);

		return new Vector2(Mathf.Max(controls.x, code.x), controls.y + code.y);
	}

	/// <summary>
	///     The band against the edge, the timeline along that edge, the sections beside it, the tab past them. The band
	///     closes on the clock in its middle: the sections keep their place beside it and are cut off at its ends.
	/// </summary>
	private void DrawContent(
		ImGui gui,
		ImRect rect,
		IHuntRun run,
		RunHudView view,
		bool bottom,
		float reveal,
		float open,
		Color32 author,
		Color32 back
	)
	{
		float row = gui.GetRowHeight();
		float pad = row * RunBarBand.PadRows;
		float strip = row * RunBarBand.StripRows;
		float sections = row * RunBarBand.ClockHeightRows;
		float end = pad + row * RunBarBand.SectionGapRows;
		float height = BodyHeight(gui);
		float width = BodyWidth(gui, view, 1f) - end * 2f;

		ImRect body = new(rect.X, bottom ? rect.Y : rect.Top - height, rect.W, height);
		ImRect content = new(body.Center.x - width * 0.5f, bottom ? body.Top - pad - sections : body.Y + pad, width, sections);

		gui.Canvas.Rect(body, back, RunBarBand.Radius(gui));
		UiWarningFrame.Draw(gui, body, RunBarBand.Radius(gui), view);
		QuickEditFrame.Draw(gui, body, RunBarBand.Radius(gui), HudTarget.RunBar);

		UiWidgets.Timeline(
			gui,
			new ImRect(body.X + pad, bottom ? body.Y + pad : body.Top - pad - strip, body.W - pad * 2f, strip),
			view.Timeline,
			view.Minute
		);

		ImRect clock = DrawSections(gui, body, content, view, open, author);
		float tab = TabSize(gui, view, UiMotion.Ease(reveal)).x;

		DrawMessage(gui, body, clock, tab, bottom, back);
		DrawTab(gui, body, clock, run, view, bottom, reveal, back);
		DrawVotes(gui, body, clock, Mathf.Max(MessageWidth(gui, body), tab), bottom, back);
	}

	/// <summary>
	///     The clock in the middle between two hairlines, the medals spread over the left side, Skip and Broken over the
	///     right one, which is as wide. Both sides are cut off where <paramref name="body" /> ends, and with everything
	///     tucked away they are not drawn at all, so no hidden button can be clicked. Returns the clock's place.
	/// </summary>
	private ImRect DrawSections(ImGui gui, ImRect body, ImRect content, RunHudView view, float open, Color32 author)
	{
		float row = gui.GetRowHeight();
		float gap = row * RunBarBand.SectionGapRows;
		float side = SideWidth(gui, view);
		float medal = side / RunBarBand.MedalCounts(view);
		float y = content.Y;
		float height = content.H;

		ImRect clock = new(content.X + side + gap * 2f, y, row * RunBarBand.ClockWidthRows, height);
		ImRect skip = new(clock.Right + gap * 2f, y, row * _skipRows, height);
		ImRect broken = new(content.Right - row * RunBarBand.ButtonRows, y, row * RunBarBand.ButtonRows, height);

		RunOverlay.DrawClock(gui, view, clock);

		if (open <= 0f)
		{
			return clock;
		}

		gui.Canvas.PushClipRect(body);

		try
		{
			RunBarBand.DrawMedals(gui, index => new ImRect(content.X + medal * index, y, medal, height), view, author, _medals);
			DivideFreeSkips(gui, medal, content, view);
			Divider(gui, clock.X - gap, content);
			Divider(gui, skip.X - gap, content);
			RunBarBand.DrawSkips(
				gui,
				skip,
				broken,
				view,
				(inner, colour) => RunBarBand.SkipInLine(gui, inner, view, colour, _medals)
			);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}

		return clock;
	}

	private void DrawWindow(
		ImGui gui,
		ImRect rect,
		IHuntRun run,
		RunHudView view,
		bool bottom,
		float reveal,
		float open,
		Color32 author,
		Color32 back
	)
	{
		bool shown = true;

		if (!gui.BeginWindow(_windowTitle, ref shown, ref _mouseOver, rect, _windowFlags))
		{
			return;
		}

		try
		{
			DrawContent(gui, rect, run, view, bottom, reveal, open, author, back);
		}
		finally
		{
			gui.EndWindow();
		}
	}
}
