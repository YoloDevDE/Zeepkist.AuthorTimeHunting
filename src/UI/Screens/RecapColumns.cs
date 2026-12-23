using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     A past run's recap in the ATH Menu, in columns like the rest of it: what the run came to and its parts on the
///     left, the part under the pointer or the focus on the right. Every part a controller can reach.
/// </summary>
public class RecapColumns
{
	/// <summary>How much of the page's width the left column takes.</summary>
	private const float _sideShare = 0.26f;

	/// <summary>How tall a part's row is, in rows.</summary>
	private const float _rowRows = 1.6f;

	private readonly ResultsScreen _results;

	/// <summary>Where the part sat last frame, so B knows the focus was in it.</summary>
	private ImRect _content;

	/// <summary>How tall the part was last frame, so the page scrolls as far as it reaches.</summary>
	private float _contentHeight;

	/// <summary>A or right on a part: its first widget takes the focus once the left column is drawn.</summary>
	private bool _focusContent;

	/// <summary>B left the part: the focus goes back to its row.</summary>
	private bool _refocusSection;

	private RunReportView _report;

	private RecapSection _section;

	public RecapColumns(ResultsScreen results)
	{
		_results = results;
	}

	public bool Visible => _results.Visible;

	/// <summary>Opens a run's recap on its highlights, or on its overview when it has none.</summary>
	public void Open(RunReportView report, AthController activeRun)
	{
		_report = report;
		_section = report.Awards.Count > 0 ? RecapSection.Highlights : RecapSection.Overview;
		_contentHeight = 0f;
		_results.ActiveRun = activeRun;
		_results.Show(report, false);
	}

	public void Close()
	{
		_results.Close();
	}

	/// <summary>
	///     B inside the recap: from a level back to the list, from a part back to its row. False when the focus sat
	///     on the left column, where B leaves the recap.
	/// </summary>
	public bool StepBack()
	{
		if (_section != RecapSection.Overview && _results.LevelOpen)
		{
			_results.CloseLevel();

			return true;
		}

		if (!UiFocus.FocusedIn(_content))
		{
			return false;
		}

		_refocusSection = true;

		return true;
	}

	public void Draw(ImGui gui)
	{
		ImRect view = gui.Layout.GetBoundsRect();
		float gap = UiMetrics.Gap(gui) * 2f;
		ImRect side = new(view.X, view.Y, view.W * _sideShare, view.H);
		ImRect area = gui.AddLayoutRect(gui.GetLayoutWidth(), Mathf.Max(gui.GetLayoutHeight(), _contentHeight));

		_content = new ImRect(side.Right + gap, area.Y, area.Right - side.Right - gap, area.H);
		DrawSide(gui, side);
		FocusContent();
		DrawContent(gui);
	}

	/// <summary>When and what the run was and what it came to, then a row for each of its parts.</summary>
	private void DrawSide(ImGui gui, ImRect side)
	{
		UiColumn rows = new(side, gui.GetRowHeight());
		float text = gui.Style.Layout.TextSize;

		UiText.Draw(gui, (_report.Mode ?? "Run").ToUpperInvariant(), Color.Style.Text.Strong, rows.Row(1.4f),
			text * 1.4f, 0f);
		UiText.Draw(gui, _report.Kicker, Color.Style.Text.Muted, rows.Row(1f), text, 0f);
		UiText.Draw(gui, _report.Headline, Color.Zeepkist.Medal.AuthorText, rows.Row(1.2f), text * 1.2f, 0f);
		rows.Space(1f);

		if (_report.Awards.Count > 0)
		{
			DrawSectionRow(gui, side, rows.Row(_rowRows), RecapSection.Highlights, true);
		}

		DrawSectionRow(gui, side, rows.Row(_rowRows), RecapSection.Overview, false);
		DrawSectionRow(gui, side, rows.Row(_rowRows), RecapSection.Levels, true);
	}

	/// <summary>
	///     A part of the recap. Under the pointer or the focus it shows; A, or right where the part has something to
	///     press, moves the focus into it.
	/// </summary>
	private void DrawSectionRow(ImGui gui, ImRect side, ImRect rect, RecapSection section, bool leadsOn)
	{
		bool selected = _section == section;
		CardState state = UiWidgets.MenuRow(gui, rect, section.ToString(), Color.Zeepkist.Medal.Author, selected,
			leadsOn);

		RefocusSection(selected, side);

		if (state == CardState.Idle)
		{
			return;
		}

		_section = section;

		if (state != CardState.Pressed)
		{
			return;
		}

		_focusContent = true;
	}

	/// <summary>
	///     The selected part's row is where a step left out of the part lands, and where the focus goes back to when
	///     B asked for it.
	/// </summary>
	private void RefocusSection(bool selected, ImRect side)
	{
		if (!selected)
		{
			return;
		}

		UiFocus.Entry(side);

		if (!_refocusSection)
		{
			return;
		}

		_refocusSection = false;
		UiFocus.FocusLast();
	}

	private void FocusContent()
	{
		if (!_focusContent)
		{
			return;
		}

		_focusContent = false;
		UiFocus.FocusNext();
	}

	/// <summary>The selected part in its own column, which scrolls with the page while the left column stays.</summary>
	private void DrawContent(ImGui gui)
	{
		gui.Layout.Push(ImAxis.Vertical, _content);

		try
		{
			DrawSection(gui);
			_contentHeight = gui.Layout.GetContentRect().H;
		}
		finally
		{
			gui.Layout.Pop();
		}
	}

	private void DrawSection(ImGui gui)
	{
		switch (_section)
		{
			case RecapSection.Highlights:
				_results.DrawAwards(gui);
				return;
			case RecapSection.Overview:
				_results.DrawOverview(gui);
				return;
			default:
				_results.DrawLevels(gui);
				return;
		}
	}
}
