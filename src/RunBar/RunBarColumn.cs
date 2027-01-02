using System.Collections.Generic;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The Hunt Bar's Vertical layout: one narrow band standing against the screen's left or right edge, the timeline
///     down its edge, and on it the medals, the clock, Skip and Broken one under the other. The clock is wider than
///     the band, so the band bulges out around it, away from the edge. Lines slide out under the clock and push what is
///     below down: a message, the votes to skip, and with the mouse in use the rule code. The bulge then also grows down
///     beside Skip, for the Hunt Controls. Flipped, the medals are at the bottom, Broken and Skip over the clock, and the
///     controls come out up there beside Skip. Compact, only the clock, its lines and the timeline are left.
/// </summary>
public class RunBarColumn : IRunBarShape
{
	/// <summary>How tall a medal's row and Skip's section are, in rows.</summary>
	private const float _medalRows = 1.2f;

	private const float _skipRows = 2.7f;

	/// <summary>How wide the medals, Skip and Broken are, in rows: a medal with two digits, a skip with its cost.</summary>
	private const float _sectionRows = 3.4f;

	private readonly MedalArt _medals;

	public RunBarColumn(MedalArt medals)
	{
		_medals = medals;
	}

	/// <summary>
	///     The band against the edge with the bulge around the clock and its lines, the timeline down that edge, the sections
	///     beside it, the controls at the end of the bulge. The band closes on the clock: the sections keep their place around it
	///     and are cut off at its ends.
	/// </summary>
	public void Draw(ImGui gui, ImRect rect, RunBarFrame frame)
	{
		RunHudView view = frame.View;
		bool left = frame.AtLeft;
		float row = gui.GetRowHeight();
		float pad = row * RunBarBand.PadRows;
		float strip = row * RunBarBand.StripRows;
		float sections = row * _sectionRows;
		float end = pad + row * RunBarBand.SectionGapRows;
		float width = BodyWidth(gui);
		float controls = ControlsSize(gui).y * frame.Reveal * frame.Open;
		float tucked = (OverClock(gui, frame) - pad) * (1f - frame.Open);

		ImRect body = new(left ? rect.X : rect.Right - width, rect.Y, width, rect.H);
		ImRect content = new(
			left ? body.Right - pad - sections : body.X + pad,
			body.Y + end,
			sections,
			body.H + tucked - end * 2f
		);
		ImRect clock = Clock(gui, content, frame);
		ImRect bulge = Bulge(gui, body, clock, frame, controls);

		DrawBack(gui, body, bulge, left, view, RunBarBand.Back(gui));

		UiWidgets.TimelineDown(
			gui,
			new ImRect(left ? body.X + pad : body.Right - pad - strip, body.Y + pad, strip, body.H - pad * 2f),
			view.Timeline,
			view.Minute
		);

		if (frame.Open > 0f)
		{
			DrawSections(gui, body, content, clock, frame);
		}

		RunBarClock.Draw(gui, view, clock);
		DrawLines(gui, clock, frame);
		DrawControls(gui, new ImRect(bulge.X, frame.Flipped ? bulge.Top - controls : bulge.Y, bulge.W, controls), frame);
	}

	/// <summary>
	///     The lines under the clock have room for the rule code or a short message, so what stands below only moves for more
	///     than that.
	/// </summary>
	public Vector2 Footprint(ImGui gui, RunBarFrame frame)
	{
		return new Vector2(BodyWidth(gui) + Bulge(gui), BodyHeight(gui, frame.View, 1f) + LinesRoom(gui, frame));
	}

	public ImRect Place(ImGui gui, RunBarFrame frame)
	{
		float band = BodyHeight(gui, frame.View, frame.Open);

		return RunBarPlacement.Place(
			gui,
			frame.Vertical,
			frame.Horizontal,
			BodyWidth(gui) + Bulge(gui),
			band + LinesHeight(gui, frame),
			band + LinesRoom(gui, frame)
		);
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
	///     The band's bulge around the clock and its lines, from the band's side to just past the clock, and with the
	///     <paramref name="controls" /> beside Skip, as tall as they are out.
	/// </summary>
	private static ImRect Bulge(ImGui gui, ImRect body, ImRect clock, RunBarFrame frame, float controls)
	{
		float pad = gui.GetRowHeight() * RunBarBand.PadRows;
		float over = frame.Flipped ? controls : 0f;
		float under = LinesHeight(gui, frame) + controls - over;
		float bottom = Mathf.Max(body.Y, clock.Y - pad - under);
		float top = Mathf.Min(body.Top, clock.Top + pad + over);

		return new ImRect(frame.AtLeft ? body.Right : clock.X - pad, bottom, Bulge(gui), top - bottom);
	}

	/// <summary>How far the bulge reaches past the band.</summary>
	private static float Bulge(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.ClockWidthRows - _sectionRows);
	}

	/// <summary>The clock under what is over it: as wide as on every other layout, from the sections' edge outward.</summary>
	private static ImRect Clock(ImGui gui, ImRect content, RunBarFrame frame)
	{
		float row = gui.GetRowHeight();
		float width = row * RunBarBand.ClockWidthRows;
		float height = row * RunBarBand.ClockHeightRows;
		float y = content.Top - row * (RowsOver(frame) + RunBarBand.SectionGapRows * 2f) - height;

		return new ImRect(frame.AtLeft ? content.X : content.Right - width, y, width, height);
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

	/// <summary>The hairline between the free skips, which are the last of the counts, and the others.</summary>
	private static void DivideFreeSkips(ImGui gui, ImRect freeSkips, ImRect content, RunBarFrame frame)
	{
		if (frame.View.FreeSkips == null)
		{
			return;
		}

		Divider(gui, frame.Flipped ? freeSkips.Y : freeSkips.Top, content);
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
	private static void DrawControls(ImGui gui, ImRect shown, RunBarFrame frame)
	{
		if (shown.H <= 0f)
		{
			return;
		}

		Vector2 size = ControlsSize(gui);
		float y = frame.Flipped ? shown.Top - size.y : shown.Y;

		gui.Canvas.PushClipRect(shown);

		try
		{
			RunBarBand.DrawControls(
				gui,
				new ImRect(shown.Center.x - size.x * 0.5f, y, size.x, size.y),
				frame.Run,
				frame.View,
				true
			);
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
	private static void DrawLines(ImGui gui, ImRect clock, RunBarFrame frame)
	{
		float message = MessageDrawer.NarrowHeight(gui, RunMessage.Line, clock.W, RunMessage.Out);
		float votes = MessageDrawer.NarrowHeight(gui, VoteMessage.Line, clock.W, VoteMessage.Out);
		float code = CodeHeight(gui, frame.View) * frame.Reveal;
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
		DrawCode(gui, new ImRect(clock.X, y, clock.W, code), frame.View);
	}

	/// <summary>How far the lines under the clock push down what is below them.</summary>
	private static float LinesHeight(ImGui gui, RunBarFrame frame)
	{
		float width = gui.GetRowHeight() * RunBarBand.ClockWidthRows;

		return MessageDrawer.NarrowHeight(gui, RunMessage.Line, width, RunMessage.Out) +
		       MessageDrawer.NarrowHeight(gui, VoteMessage.Line, width, VoteMessage.Out) +
		       CodeHeight(gui, frame.View) * frame.Reveal;
	}

	/// <summary>The room kept free for those lines, so that what stands below the bar does not move for a short one.</summary>
	private static float LinesRoom(ImGui gui, RunBarFrame frame)
	{
		return Mathf.Max(MessageDrawer.Height(gui, 1f), CodeHeight(gui, frame.View), LinesHeight(gui, frame));
	}

	/// <summary>A count's place, the first one at the outer end of the band.</summary>
	private static ImRect MedalAt(ImRect medals, float height, int index, RunBarFrame frame)
	{
		float y = frame.Flipped ? medals.Y + height * index : medals.Top - height * (index + 1);

		return new ImRect(medals.X, y, medals.W, height);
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

	/// <summary>How far under the band's top the clock starts with everything out: past what is over it and the gaps around that.</summary>
	private static float OverClock(ImGui gui, RunBarFrame frame)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows + RowsOver(frame) + RunBarBand.SectionGapRows * 3f);
	}

	/// <summary>How tall what is over the clock is, in rows: the medals, or flipped Broken over Skip with the gaps between them.</summary>
	private static float RowsOver(RunBarFrame frame)
	{
		if (frame.Flipped)
		{
			return RunBarBand.ButtonRows + RunBarBand.SectionGapRows * 2f + _skipRows;
		}

		return _medalRows * RunBarBand.MedalCounts(frame.View);
	}

	/// <summary>
	///     Medals over the clock, Skip and Broken under its lines, or flipped the other way around, a hairline between each two,
	///     cut off where <paramref name="body" /> ends. Skip only says what it costs while the controls are out.
	/// </summary>
	private void DrawSections(ImGui gui, ImRect body, ImRect content, ImRect clock, RunBarFrame frame)
	{
		float row = gui.GetRowHeight();
		float gap = row * RunBarBand.SectionGapRows;
		float medal = row * _medalRows;
		float x = content.X;
		float width = content.W;
		float skipHeight = row * _skipRows;
		float button = row * RunBarBand.ButtonRows;
		float under = clock.Y - LinesHeight(gui, frame) - gap * 2f;
		float over = clock.Top + gap * 2f;
		int counts = RunBarBand.MedalCounts(frame.View);

		ImRect medals = new(x, frame.Flipped ? under - medal * counts : over, width, medal * counts);
		ImRect skip = new(x, frame.Flipped ? over : under - skipHeight, width, skipHeight);
		ImRect broken = new(x, frame.Flipped ? skip.Top + gap * 2f : skip.Y - gap * 2f - button, width, button);

		gui.Canvas.PushClipRect(body);

		try
		{
			RunBarBand.DrawMedals(gui, index => MedalAt(medals, medal, index, frame), frame.View, frame.AuthorColour, _medals);
			DivideFreeSkips(gui, MedalAt(medals, medal, counts - 1, frame), content, frame);
			Divider(gui, frame.Flipped ? broken.Y - gap : broken.Top + gap, content);
			RunBarBand.DrawSkips(
				gui,
				skip,
				broken,
				frame.View,
				(inner, colour) => RunBarBand.SkipStacked(gui, inner, frame.View, colour, _medals, frame.Reveal)
			);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}
}
