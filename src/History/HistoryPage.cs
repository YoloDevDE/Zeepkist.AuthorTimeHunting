using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.History;

/// <summary>The History page both ATH menus share: every hunt this machine has recorded, each opening its recap.</summary>
public class HistoryPage
{
	private readonly HistoryFilter _filter = new();

	private IReadOnlyList<HistoryRow> _history = [];

	/// <summary>The runs the filter shows, in its order.</summary>
	private IReadOnlyList<HistoryRow> _shown = [];

	/// <summary>A past run's report. Its code gives its rules back, so they need not be stored with it.</summary>
	public static RunReportView Report(RunRecord record)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;
		RunSettings settings = registry.ParseCode(record.RuleCode);
		bool preset = settings != null && registry.Recognize(settings) != null;

		return RunReportView.FromRecord(record)
			.WithEnding(record.RanOutOfTime)
			.WithRules(record.Gamemode, record.RuleCode, preset, settings);
	}

	/// <returns>The report of the run clicked this frame, else null. The menu drawing the page shows it.</returns>
	public RunReportView Draw(ImGui gui)
	{
		if (_history.Count == 0)
		{
			UiText.Left(gui, "No hunts recorded yet.", Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));

			return null;
		}

		bool searched = _filter.DrawBar(gui);

		if (_filter.DrawChoices(gui) || searched)
		{
			_shown = _filter.Apply();
		}

		UiText.Left(gui, _filter.Summary(_shown.Count), Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));
		HistoryTable.Header(gui);

		return DrawRows(gui);
	}

	/// <summary>Reads the records again, so a hunt finished since the last look shows up.</summary>
	public void Refresh()
	{
		_history = RunReportView.HistoryOnly(ZeepkistNetwork.LocalPlayer?.Username, Plugin.Instance.Services.History.Records)
			.History;
		_filter.Read(_history);
		_shown = _filter.Apply();
	}

	private RunReportView DrawRows(ImGui gui)
	{
		RunReportView picked = null;

		foreach (HistoryRow record in _shown)
		{
			if (!HistoryTable.Row(gui, record, Plugin.Instance.Services.Medals))
			{
				continue;
			}

			picked = Report(record.Record);
		}

		return picked;
	}
}
