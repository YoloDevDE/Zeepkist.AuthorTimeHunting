using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The Hunt Bar's Corner layout: an L of two bands. The one along the edge has the clock at the corner's end, the medals
///     beside it and the timeline along the edge. The side one stands under the clock, away from the edge: a message, Skip and
///     Broken, the votes to skip, the Hunt Controls and the rule code, each as far as it is out. Compact, only the clock, the
///     timeline, a message and the rule code are left.
/// </summary>
public class RunBarCorner : IRunBarShape
{
	/// <summary>How wide Skip's section is, in rows.</summary>
	private const float _skipRows = 5.2f;

	private readonly MedalArt _medals;

	public RunBarCorner(MedalArt medals)
	{
		_medals = medals;
	}

	public void Draw(ImGui gui, ImRect rect, RunBarFrame frame)
	{
		float height = RunBarBand.BodyHeight(gui);
		float width = EdgeWidth(gui, frame, frame.Open);
		float side = SideWidth(gui);
		float[] parts = Parts(gui, frame);
		float tall = SideHeight(gui, parts);

		ImRect edge = new(frame.AtLeft ? rect.X : rect.Right - width, frame.AtBottom ? rect.Y : rect.Top - height, width, height);

		DrawEdge(gui, edge, frame);

		if (tall <= 0f)
		{
			return;
		}

		ImRect arm = new(frame.AtLeft ? rect.X : rect.Right - side, frame.AtBottom ? rect.Top - tall : rect.Y, side, tall);

		DrawSide(gui, arm, parts, frame);
	}

	public Vector2 Footprint(ImGui gui, RunBarFrame frame)
	{
		float skips = gui.GetRowHeight() * RunBarBand.ClockHeightRows;
		float side = SideHeight(gui, [skips, RunBarBand.ControlsSize(gui).y, CodeHeight(gui, frame.View, 1f)]);

		return new Vector2(EdgeWidth(gui, frame, 1f), RunBarBand.BodyHeight(gui) + gui.Style.Layout.Spacing + side);
	}

	public ImRect Place(ImGui gui, RunBarFrame frame)
	{
		float tall = SideHeight(gui, Parts(gui, frame));
		float side = tall > 0f ? tall + gui.Style.Layout.Spacing : 0f;
		float height = RunBarBand.BodyHeight(gui) + side;

		return RunBarPlacement.Place(gui, frame.Vertical, frame.Horizontal, EdgeWidth(gui, frame, frame.Open), height, height);
	}

	/// <summary>How tall the rule code is with the room around it, or 0 without one.</summary>
	private static float CodeHeight(ImGui gui, RunHudView view, float reveal)
	{
		float code = RunBarCode.BesideSize(gui, CodeLines(gui, view), reveal).y;

		return code <= 0f ? 0f : code + gui.GetRowHeight() * RunBarBand.TabPadRows * 2f;
	}

	/// <summary>The rule code in lines that leave room for the copy button, so nothing breaks anew when it comes.</summary>
	private static List<string> CodeLines(ImGui gui, RunHudView view)
	{
		return RunBarCode.Lines(gui, view, SideWidth(gui) - Pad(gui) * 2f - RunBarCode.CopyRoom(gui));
	}

	/// <summary>The hairline between two sections beside each other.</summary>
	private static void Divider(ImGui gui, float x, ImRect content)
	{
		RunBarBand.Divider(gui, new ImRect(x, content.Y + content.H * 0.15f, 1f, content.H * 0.7f));
	}

	/// <summary>The edge's band: the clock as wide as the side band, and the medals as far as they are out.</summary>
	private static float EdgeWidth(ImGui gui, RunBarFrame frame, float open)
	{
		float medals = MedalsWidth(gui, frame.View) + gui.GetRowHeight() * RunBarBand.SectionGapRows * 2f;

		return SideWidth(gui) + medals * open;
	}

	private static float MedalsWidth(ImGui gui, RunHudView view)
	{
		int counts = RunBarBand.MedalCounts(view);

		return (RunBarBand.MedalWidth(gui) + gui.GetRowHeight() * RunBarBand.SectionGapRows) * counts;
	}

	private static float Pad(ImGui gui)
	{
		return gui.GetRowHeight() * RunBarBand.PadRows;
	}

	/// <summary>A part's place in the side band, the first one next to the edge's band.</summary>
	private static ImRect Part(ImRect content, float[] parts, int index, RunBarFrame frame)
	{
		float before = parts.Take(index).Sum();
		float y = frame.AtBottom ? content.Y + before : content.Top - before - parts[index];

		return new ImRect(content.X, y, content.W, parts[index]);
	}

	/// <summary>How tall the message, Skip with Broken, the votes, the controls and the rule code are, as far as each is out.</summary>
	private static float[] Parts(ImGui gui, RunBarFrame frame)
	{
		return
		[
			MessageDrawer.Height(gui, RunMessage.Out), gui.GetRowHeight() * RunBarBand.ClockHeightRows * frame.Open,
			MessageDrawer.Height(gui, VoteMessage.Out), RunBarBand.ControlsSize(gui).y * frame.Reveal * frame.Open,
			CodeHeight(gui, frame.View, frame.Reveal),
		];
	}

	/// <summary>The side band with the room around its parts, or 0 with nothing on it.</summary>
	private static float SideHeight(ImGui gui, float[] parts)
	{
		float held = parts.Sum();

		return held <= 0f ? 0f : held + Pad(gui) * 2f;
	}

	private static float SideWidth(ImGui gui)
	{
		return gui.GetRowHeight() * (_skipRows + RunBarBand.SectionGapRows + RunBarBand.ButtonRows) + Pad(gui) * 2f;
	}

	/// <summary>It closes on the clock, with the medals cut off where the band ends.</summary>
	private void DrawEdge(ImGui gui, ImRect edge, RunBarFrame frame)
	{
		RunHudView view = frame.View;
		float row = gui.GetRowHeight();
		float pad = Pad(gui);
		float gap = row * RunBarBand.SectionGapRows;
		float strip = row * RunBarBand.StripRows;
		float height = row * RunBarBand.ClockHeightRows;
		float width = SideWidth(gui) - pad * 2f;
		float y = frame.AtBottom ? edge.Top - pad - height : edge.Y + pad;
		ImRect clock = new(frame.AtLeft ? edge.X + pad : edge.Right - pad - width, y, width, height);

		RunBarBand.DrawIsland(gui, edge, view);
		UiWidgets.Timeline(
			gui,
			new ImRect(edge.X + pad, frame.AtBottom ? edge.Y + pad : edge.Top - pad - strip, edge.W - pad * 2f, strip),
			view.Timeline,
			view.Minute
		);
		RunBarClock.Draw(gui, view, clock);

		if (frame.Open <= 0f)
		{
			return;
		}

		float medals = MedalsWidth(gui, view);
		float medal = medals / RunBarBand.MedalCounts(view);
		float x = frame.AtLeft ? clock.Right + gap * 2f : clock.X - gap * 2f - medals;

		gui.Canvas.PushClipRect(edge);

		try
		{
			RunBarBand.DrawMedals(
				gui,
				index => new ImRect(x + medal * index, y, medal, height),
				view,
				frame.AuthorColour,
				_medals
			);
			Divider(gui, frame.AtLeft ? clock.Right + gap : clock.X - gap, clock);

			if (view.FreeSkips != null)
			{
				Divider(gui, x + medals - medal, clock);
			}
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}

	private void DrawSide(ImGui gui, ImRect side, float[] parts, RunBarFrame frame)
	{
		ImRect content = side.WithPadding(Pad(gui));

		RunBarBand.DrawIsland(gui, side, frame.View);
		MessageDrawer.DrawRunMessage(gui, Part(content, parts, 0, frame), frame.AtBottom);
		DrawSkips(gui, Part(content, parts, 1, frame), frame);
		MessageDrawer.Draw(gui, Part(content, parts, 2, frame), VoteMessage.Line, VoteMessage.LineColour, frame.AtBottom);
		RunBarBand.DrawControls(gui, Part(content, parts, 3, frame), frame);
		RunBarCode.DrawBeside(gui, Part(content, parts, 4, frame), frame.View, CodeLines(gui, frame.View), frame.Reveal);
	}

	/// <summary>Skip beside Broken, as much of them as is out. Not drawn while tucked away, so no hidden button can be clicked.</summary>
	private void DrawSkips(ImGui gui, ImRect shown, RunBarFrame frame)
	{
		if (shown.H <= 0f)
		{
			return;
		}

		float row = gui.GetRowHeight();
		float height = row * RunBarBand.ClockHeightRows;
		float button = row * RunBarBand.ButtonRows;
		float y = frame.AtBottom ? shown.Top - height : shown.Y;

		gui.Canvas.PushClipRect(shown);

		try
		{
			RunBarBand.DrawSkips(
				gui,
				new ImRect(shown.X, y, row * _skipRows, height),
				new ImRect(shown.Right - button, y, button, height),
				frame.View,
				(inner, colour) => RunBarBand.SkipInLine(gui, inner, frame.View, colour, _medals)
			);
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}
	}
}
