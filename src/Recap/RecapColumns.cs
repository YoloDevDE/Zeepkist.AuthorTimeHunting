using AuthorTimeHunting.History;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     A past run's recap in the ATH Menu: what the run was and came to on the left, the run on one page on the
///     right - its numbers, its levels, its trophies and its stats. Every part a controller can reach.
/// </summary>
public class RecapColumns
{
	/// <summary>How much of the page's width the left column takes.</summary>
	private const float _sideShare = 0.26f;

	/// <summary>How tall Back is in the left column, in rows, and how much of the column's width it takes.</summary>
	private const float _backRows = 1.4f;

	private const float _backShare = 0.5f;

	private readonly ResultsScreen _results;

	/// <summary>How tall the page was last frame, so the menu scrolls as far as it reaches.</summary>
	private float _contentHeight;

	/// <summary>The recap just opened: the page's first widget takes the focus.</summary>
	private bool _focusContent;

	/// <summary>Show Recap was pressed: once the menu is back, its button takes the focus again.</summary>
	private bool _refocusShow;

	private RunReportView _report;

	public RecapColumns(ResultsScreen results)
	{
		_results = results;
	}

	public bool Visible => _results.Visible;

	public void Open(RunReportView report, AthController activeRun)
	{
		_report = report;
		_contentHeight = 0f;
		_focusContent = true;
		_results.ActiveRun = activeRun;
		_results.Show(report, false);
	}

	public void Close()
	{
		_results.Close();
	}

	/// <summary>B inside the recap: from a level back to the list, from the list back to the page. False on the page.</summary>
	public bool StepBack()
	{
		return _results.StepBack();
	}

	public void Draw(ImGui gui)
	{
		ImRect view = gui.Layout.GetBoundsRect();
		float gap = UiMetrics.Gap(gui) * 2f;
		ImRect side = new(view.X, view.Y, view.W * _sideShare, view.H);
		ImRect area = gui.AddLayoutRect(UiScroll.SteadyWidth(gui), Mathf.Max(gui.GetLayoutHeight(), _contentHeight));

		DrawSide(gui, side);
		DrawContent(gui, new ImRect(side.Right + gap, area.Y, area.Right - side.Right - gap, area.H), view.Top);
	}

	/// <summary>
	///     When and what the run was and what it came to, Show Recap, Share, Copy Code, and Back while a level or a
	///     trophy's levels are open: they stay here while the page scrolls.
	/// </summary>
	private void DrawSide(ImGui gui, ImRect side)
	{
		UiColumn rows = new(side, gui.GetRowHeight());
		float text = gui.Style.Layout.TextSize;

		UiText.Draw(gui, (_report.Mode ?? "Run").ToUpperInvariant(), Color.Style.Text.Strong, rows.Row(1.4f),
			text * 1.4f, 0f);
		UiText.Draw(gui, _report.Kicker, Color.Style.Text.Muted, rows.Row(1f), text, 0f);
		UiText.Draw(gui, _report.Headline, Color.Zeepkist.Medal.AuthorText, rows.Row(1.2f), text * 1.2f, 0f);
		rows.Space(1f);
		DrawShowRecap(gui, rows.Row(_backRows));
		rows.Space(0.4f);
		DrawActions(gui, rows.Row(_backRows));
		rows.Space(0.4f);
		DrawBack(gui, rows.Row(_backRows));
	}

	/// <summary>Plays the run's recap again, trophies first, as it came up after the run.</summary>
	private void DrawShowRecap(ImGui gui, ImRect rect)
	{
		bool pressed = UiWidgets.IconButton(gui, rect, UiIcon.Trophy, "Show Recap", Color.Style.Action.Resume);

		if (_refocusShow)
		{
			_refocusShow = false;
			UiFocus.FocusLast();
		}

		if (!pressed)
		{
			return;
		}

		_refocusShow = true;
		Plugin.Instance.Services.Recap.ShowPast(_report);
	}

	private void DrawActions(ImGui gui, ImRect row)
	{
		DrawShare(gui, UiWidgets.Column(gui, row, 0, 2));
		DrawCopyCode(gui, UiWidgets.Column(gui, row, 1, 2));
	}

	/// <summary>Copies the run's rule code. A run from before there were codes has none, and no button.</summary>
	private void DrawCopyCode(ImGui gui, ImRect rect)
	{
		if (string.IsNullOrEmpty(_report.RuleCode)
		    || !UiWidgets.IconButton(gui, rect, UiIcon.Copy, "Copy Code", Color.Zeepkist.Medal.Author))
		{
			return;
		}

		RuleCodeClipboard.Copy(_report.RuleCode);
	}

	/// <summary>Shares the run as a picture and a Discord text, the way Share on the recap after a run does.</summary>
	private void DrawShare(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Share, "Share", Color.Style.Action.Skip))
		{
			return;
		}

		Plugin.Instance.Services.Recap.SharePast(_report);
	}

	private void DrawBack(ImGui gui, ImRect row)
	{
		if (!_results.Drilled)
		{
			return;
		}

		if (!UiWidgets.BackButton(gui, new ImRect(row.X, row.Y, row.W * _backShare, row.H)))
		{
			return;
		}

		_results.StepBack();
	}

	/// <summary>
	///     The page in its own column, which scrolls with the menu while the left column stays. The d-pad does not
	///     leave it; B does.
	/// </summary>
	private void DrawContent(ImGui gui, ImRect content, float viewTop)
	{
		UiFocus.Fence(content);
		gui.Layout.Push(ImAxis.Vertical, content);

		try
		{
			FocusContent();
			_results.DrawPage(gui, viewTop);
			_contentHeight = gui.Layout.GetContentRect().H;
		}
		finally
		{
			gui.Layout.Pop();
		}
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
}
