using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Run Bar's Vertical layout: one band standing against the screen's left or right edge, the timeline down
///     its edge, and on it the medals, the clock, Skip and Broken one under the other. The Run Controls slide out of
///     it beside the clock as a tab, away from the edge.
/// </summary>
public class RunBarColumn
{
	private const string _windowTitle = "ATH Run Bar Column";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How tall a medal's row and Skip's section are, in rows.</summary>
	private const float _medalRows = 1.2f;

	private const float _skipRows = 1.4f;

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
	public void Draw(ImGui gui, AthController run, RunHudView view, HudVertical vertical, HudHorizontal horizontal,
		float reveal, Color32 author)
	{
		float height = BodyHeight(gui);
		float tab = RunBarBand.TabSize(gui).x * UiMotion.Ease(reveal);
		ImRect rect = RunBarPlacement.Place(gui, vertical, horizontal, BodyWidth(gui) + tab, height, height);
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

	private void DrawWindow(ImGui gui, ImRect rect, AthController run, RunHudView view, bool left, float reveal,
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

	/// <summary>The band against the edge, the timeline down that edge, the sections beside it, the tab past them.</summary>
	private void DrawContent(ImGui gui, ImRect rect, AthController run, RunHudView view, bool left, float reveal,
		Color32 author, Color32 back)
	{
		float row = gui.GetRowHeight();
		float pad = row * RunBarBand.PadRows;
		float strip = row * RunBarBand.StripRows;
		float sections = row * RunBarBand.ClockWidthRows;
		float end = pad + row * RunBarBand.SectionGapRows;
		float width = BodyWidth(gui);

		ImRect body = new(left ? rect.X : rect.Right - width, rect.Y, width, rect.H);
		ImRect content = new(left ? body.Right - pad - sections : body.X + pad, body.Y + end, sections,
			body.H - end * 2f);

		gui.Canvas.Rect(body, back, RunBarBand.Radius(gui));
		UiWarningFrame.Draw(gui, body, RunBarBand.Radius(gui), view);
		UiWidgets.TimelineDown(gui, new ImRect(left ? body.X + pad : body.Right - pad - strip, body.Y + pad, strip,
			body.H - pad * 2f), view.Timeline, view.Minute);

		ImRect clock = DrawSections(gui, content, view, author);

		DrawTab(gui, body, clock, run, view, left, reveal, back);
	}

	/// <summary>Medals, clock, Skip and Broken from top to bottom, a hairline between each. Returns the clock's place.</summary>
	private ImRect DrawSections(ImGui gui, ImRect content, RunHudView view, Color32 author)
	{
		float row = gui.GetRowHeight();
		float gap = row * RunBarBand.SectionGapRows;
		float medal = row * _medalRows;
		float x = content.X;
		float width = content.W;

		ImRect clock = new(x, content.Top - medal * 3f - gap * 2f - row * RunBarBand.ClockHeightRows, width,
			row * RunBarBand.ClockHeightRows);
		ImRect skip = new(x, clock.Y - gap * 2f - row * _skipRows, width, row * _skipRows);
		ImRect broken = new(x, skip.Y - gap * 2f - row * RunBarBand.ButtonRows, width, row * RunBarBand.ButtonRows);

		RunBarBand.DrawMedals(gui, new ImRect(x, content.Top - medal, width, medal),
			new ImRect(x, content.Top - medal * 2f, width, medal), new ImRect(x, content.Top - medal * 3f, width, medal),
			view, author, _medals);
		Divider(gui, clock.Top + gap, content);
		RunOverlay.DrawClock(gui, view, clock);
		Divider(gui, skip.Top + gap, content);
		Divider(gui, broken.Top + gap, content);
		RunBarBand.DrawSkips(gui, skip, broken, view, _medals);

		return clock;
	}

	private static void Divider(ImGui gui, float y, ImRect content)
	{
		RunBarBand.Divider(gui, new ImRect(content.X + content.W * 0.15f, y, content.W * 0.7f, 1f));
	}

	/// <summary>
	///     The tab beside the clock, on the side away from the edge. Not drawn at all while fully in, so a button
	///     cannot be clicked through the band's edge.
	/// </summary>
	private static void DrawTab(ImGui gui, ImRect body, ImRect clock, AthController run, RunHudView view, bool left,
		float reveal, Color32 back)
	{
		if (reveal <= 0f)
		{
			return;
		}

		Vector2 size = RunBarBand.TabSize(gui);
		float radius = RunBarBand.Radius(gui);
		float y = clock.Center.y - size.y * 0.5f;

		if (left)
		{
			RunBarBand.DrawTab(gui, new ImRect(body.Right, y, size.x, size.y), new ImRectRadius(0f, radius, radius),
				back, run, view);

			return;
		}

		RunBarBand.DrawTab(gui, new ImRect(body.X - size.x, y, size.x, size.y), new ImRectRadius(radius, 0f, 0f, radius),
			back, run, view);
	}

	private static float BodyWidth(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + RunBarBand.StripRows + RunBarBand.StripGapRows +
		                             RunBarBand.ClockWidthRows);
	}

	/// <summary>The sections and the room around them: a hairline with its gaps between each two, a gap at each end.</summary>
	private static float BodyHeight(ImGui gui)
	{
		return gui.GetRowHeight() * (RunBarBand.PadRows * 2f + _medalRows * 3f + RunBarBand.ClockHeightRows +
		                             _skipRows + RunBarBand.ButtonRows + RunBarBand.SectionGapRows * 8f);
	}
}
