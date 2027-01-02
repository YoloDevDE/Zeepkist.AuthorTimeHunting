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
///     the band, so the band bulges out around it, away from the edge. Lines slide out under the clock and push what is
///     below down: a message, the votes to skip, and with the mouse in use the rule code. The bulge then also grows down
///     beside Skip, for the Hunt Controls. Compact, only the clock, its lines and the timeline are left.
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

	private readonly MedalArt _medals;

	private bool _mouseOver;

	public RunBarColumn(MedalArt medals)
	{
		_medals = medals;
	}

	public bool MouseOver => _mouseOver;

	/// <summary>
	///     How much room the band takes with everything out. The lines under the clock have room for the rule code or a short
	///     message, so what stands below only moves for more than that.
	/// </summary>
	public static Vector2 Footprint(ImGui gui, RunHudView view, float reveal)
	{
		return new Vector2(BodyWidth(gui) + Bulge(gui), BodyHeight(gui, view, 1f) + LinesRoom(gui, view, reveal));
	}

	/// <summary>
	///     The band against the side and at the height the settings pick. <paramref name="reveal" /> is how far the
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
		float band = BodyHeight(gui, view, open);
		ImRect rect = RunBarPlacement.Place(
			gui,
			vertical,
			horizontal,
			BodyWidth(gui) + Bulge(gui),
			band + LinesHeight(gui, view, reveal),
			band + LinesRoom(gui, view, reveal)
		);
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

	/// <summary>The sections and the room around them: a hairline with its gaps between each two, a gap at each end.</summary>
	private static float BodyHeight(ImGui gui, RunHudView view, float open)
	{
		float sections = _medalRows * RunBarBand.MedalCounts(view) + _skipRows + RunBarBand.ButtonRows +
		                 RunBarBand.SectionGapRows * 8f;

		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + RunBarBand.ClockHeightRows + sections * open);
	}

	private static float BodyWidth(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + RunBarBand.StripRows + RunBarBand.StripGapRows + _sectionRows);
	}

	/// <summary>
	///     The band's bulge around the clock, from the band's side to just past the clock, and as far <paramref name="under" />
	///     it as there is something to show.
	/// </summary>
	private static ImRect Bulge(ImGui gui, ImRect body, ImRect clock, bool left, float under)
	{
		float pad = gui.GetRowHeight() * RunBarBand.PadRows;
		float bottom = Mathf.Max(body.Y, clock.Y - pad - under);

		return new ImRect(left ? body.Right : clock.X - pad, bottom, Bulge(gui), clock.Top + pad - bottom);
	}

	/// <summary>How far the bulge reaches past the band.</summary>
	private static float Bulge(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.ClockWidthRows - _sectionRows);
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

	/// <summary>How tall the rule code is under the clock with the room around it, or 0 without one.</summary>
	private static float CodeHeight(ImGui gui, RunHudView view)
	{
		float code = RunBarCode.BesideSize(gui, CodeLines(gui, view), 1f).y;

		return code <= 0f ? 0f : code + gui.GetRowHeight() * RunBarBand.TabPadRows * 2f;
	}

	/// <summary>The rule code in lines as wide as the clock, the copy button beside them.</summary>
	private static List<string> CodeLines(ImGui gui, RunHudView view)
	{
		return RunBarCode.Lines(gui, view, gui.GetRowHeight() * RunBarBand.ClockWidthRows - RunBarCode.CopyRoom(gui));
	}

	/// <summary>The controls stacked: the Horizontal layout's turned on their side.</summary>
	private static Vector2 ControlsSize(ImGui gui)
	{
		Vector2 size = RunBarBand.ControlsSize(gui);

		return new Vector2(size.y, size.x);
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

	/// <summary>The rule code sliding down, only as much of it as <paramref name="shown" /> has room for.</summary>
	private static void DrawCode(ImGui gui, ImRect shown, RunHudView view)
	{
		if (shown.H <= 0f)
		{
			return;
		}

		gui.Canvas.PushClipRect(shown);

		try
		{
			RunBarCode.DrawBeside(
				gui,
				new ImRect(shown.X, shown.Y, shown.W, CodeHeight(gui, view)),
				view,
				CodeLines(gui, view),
				1f
			);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>
	///     The controls one under the other, only as much of them as <paramref name="shown" /> has room for. Not drawn at all
	///     while fully in, so a button cannot be clicked where none is.
	/// </summary>
	private static void DrawControls(ImGui gui, ImRect shown, IHuntRun run, RunHudView view)
	{
		if (shown.H <= 0f)
		{
			return;
		}

		Vector2 size = ControlsSize(gui);

		gui.Canvas.PushClipRect(shown);

		try
		{
			RunBarBand.DrawControls(gui, new ImRect(shown.Center.x - size.x * 0.5f, shown.Y, size.x, size.y), run, view, true);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>The Warning Frame and the HUD Editor's frame around the band and its bulge as one shape.</summary>
	private static void DrawFrames(ImGui gui, ImRect body, ImRect bulge, bool left, RunHudView view)
	{
		BulgedBand band = new(body, bulge, left, RunBarBand.Radius(gui));

		UiWarningFrame.Draw(gui, view, (inset, thickness, colour) => band.Outline(gui, inset, thickness, colour));
		QuickEditFrame.Draw(band.Bounds, HudTarget.RunBar, (thickness, colour) => band.Outline(gui, 0f, thickness, colour));
	}

	/// <summary>Under the clock and as wide as it: the message, the votes to skip, then the rule code.</summary>
	private static void DrawLines(ImGui gui, ImRect clock, RunHudView view, float reveal)
	{
		float message = MessageDrawer.NarrowHeight(gui, RunMessage.Line, clock.W, RunMessage.Out);
		float votes = MessageDrawer.NarrowHeight(gui, VoteMessage.Line, clock.W, VoteMessage.Out);
		float code = CodeHeight(gui, view) * UiMotion.Ease(reveal);
		float y = clock.Y - message;

		MessageDrawer.DrawNarrow(
			gui,
			new ImRect(clock.X, y, clock.W, message),
			RunMessage.Line,
			RunMessage.LineColour,
			RunMessage.LineName,
			RunMessage.LineNameColour
		);
		y -= votes;
		MessageDrawer.DrawNarrow(
			gui,
			new ImRect(clock.X, y, clock.W, votes),
			VoteMessage.Line,
			VoteMessage.LineColour,
			"",
			VoteMessage.LineColour
		);
		y -= code;
		DrawCode(gui, new ImRect(clock.X, y, clock.W, code), view);
	}

	/// <summary>How far the lines under the clock push down what is below them.</summary>
	private static float LinesHeight(ImGui gui, RunHudView view, float reveal)
	{
		float width = gui.GetRowHeight() * RunBarBand.ClockWidthRows;

		return MessageDrawer.NarrowHeight(gui, RunMessage.Line, width, RunMessage.Out) +
		       MessageDrawer.NarrowHeight(gui, VoteMessage.Line, width, VoteMessage.Out) +
		       CodeHeight(gui, view) * UiMotion.Ease(reveal);
	}

	/// <summary>The room kept free for those lines, so that what stands below the bar does not move for a short one.</summary>
	private static float LinesRoom(ImGui gui, RunHudView view, float reveal)
	{
		return Mathf.Max(MessageDrawer.Height(gui, 1f), CodeHeight(gui, view), LinesHeight(gui, view, reveal));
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

	/// <summary>How far under the band's top the clock starts with everything out: past the medals and the gaps around them.</summary>
	private static float OverClock(ImGui gui, RunHudView view)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows + _medalRows * RunBarBand.MedalCounts(view) +
		                             RunBarBand.SectionGapRows * 3f);
	}

	/// <summary>
	///     The band against the edge with the bulge around the clock and its lines, the timeline down that edge, the sections
	///     beside it, the controls under the bulge. The band closes on the clock: the sections keep their place around it and
	///     are cut off at its ends.
	/// </summary>
	private void DrawContent(
		ImGui gui,
		ImRect rect,
		IHuntRun run,
		RunHudView view,
		bool left,
		float reveal,
		float open,
		Color32 author,
		Color32 back
	)
	{
		float row = gui.GetRowHeight();
		float pad = row * RunBarBand.PadRows;
		float strip = row * RunBarBand.StripRows;
		float sections = row * _sectionRows;
		float end = pad + row * RunBarBand.SectionGapRows;
		float width = BodyWidth(gui);
		float lines = LinesHeight(gui, view, reveal);
		float controls = ControlsSize(gui).y * UiMotion.Ease(reveal) * open;
		float tucked = (OverClock(gui, view) - pad) * (1f - open);

		ImRect body = new(left ? rect.X : rect.Right - width, rect.Y, width, rect.H);
		ImRect content = new(
			left ? body.Right - pad - sections : body.X + pad,
			body.Y + end,
			sections,
			body.H + tucked - end * 2f
		);
		ImRect clock = Clock(gui, content, view, left);
		ImRect bulge = Bulge(gui, body, clock, left, lines + controls);

		DrawBack(gui, body, bulge, left, view, back);

		UiWidgets.TimelineDown(
			gui,
			new ImRect(left ? body.X + pad : body.Right - pad - strip, body.Y + pad, strip, body.H - pad * 2f),
			view.Timeline,
			view.Minute
		);

		if (open > 0f)
		{
			DrawSections(gui, body, content, clock, view, author, lines, reveal);
		}

		RunOverlay.DrawClock(gui, view, clock);
		DrawLines(gui, clock, view, reveal);
		DrawControls(gui, new ImRect(bulge.X, bulge.Y, bulge.W, controls), run, view);
	}

	/// <summary>
	///     Medals over the clock, Skip and Broken under its <paramref name="lines" />, a hairline between each two, cut off
	///     where <paramref name="body" /> ends. Skip only says what it costs while the controls are out.
	/// </summary>
	private void DrawSections(
		ImGui gui,
		ImRect body,
		ImRect content,
		ImRect clock,
		RunHudView view,
		Color32 author,
		float lines,
		float reveal
	)
	{
		float row = gui.GetRowHeight();
		float gap = row * RunBarBand.SectionGapRows;
		float medal = row * _medalRows;
		float x = content.X;
		float width = content.W;

		ImRect skip = new(x, clock.Y - lines - gap * 2f - row * _skipRows, width, row * _skipRows);
		ImRect broken = new(x, skip.Y - gap * 2f - row * RunBarBand.ButtonRows, width, row * RunBarBand.ButtonRows);

		gui.Canvas.PushClipRect(body);

		try
		{
			RunBarBand.DrawMedals(
				gui,
				index => new ImRect(x, content.Top - medal * (index + 1), width, medal),
				view,
				author,
				_medals
			);
			DivideFreeSkips(gui, medal, content, view);
			Divider(gui, broken.Top + gap, content);
			RunBarBand.DrawSkips(
				gui,
				skip,
				broken,
				view,
				(inner, colour) => RunBarBand.SkipStacked(gui, inner, view, colour, _medals, UiMotion.Ease(reveal))
			);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	private void DrawWindow(
		ImGui gui,
		ImRect rect,
		IHuntRun run,
		RunHudView view,
		bool left,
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
			DrawContent(gui, rect, run, view, left, reveal, open, author, back);
		}
		finally
		{
			gui.EndWindow();
		}
	}
}
