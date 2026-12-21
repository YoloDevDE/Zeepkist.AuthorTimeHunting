using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>The History page both ATH menus share: every hunt this machine has recorded, each opening its recap.</summary>
public class HistoryPage
{
	private IReadOnlyList<HistoryRow> _history = [];

	/// <summary>Reads the records again, so a hunt finished since the last look shows up.</summary>
	public void Refresh()
	{
		_history = RunReportView.HistoryOnly(ZeepkistNetwork.LocalPlayer?.Username,
			Plugin.Instance.Services.History.Records).History;
	}

	/// <returns>The report of the run clicked this frame, else null. The menu drawing the page shows it.</returns>
	public RunReportView Draw(ImGui gui)
	{
		if (_history.Count == 0)
		{
			UiText.Left(gui, "No runs recorded yet.", Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));

			return null;
		}

		HistoryTable.Header(gui);

		return DrawRows(gui);
	}

	private RunReportView DrawRows(ImGui gui)
	{
		RunReportView picked = null;

		foreach (HistoryRow record in _history)
		{
			if (!HistoryTable.Row(gui, record, Plugin.Instance.Services.Medals))
			{
				continue;
			}

			picked = Report(record.Record);
		}

		return picked;
	}

	/// <summary>A past run's report. Its code gives its rules back, so they need not be stored with it.</summary>
	private static RunReportView Report(RunRecord record)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;
		RunSettings settings = registry.ParseCode(record.RuleCode);
		bool preset = settings != null && registry.Recognize(settings) != null;

		return RunReportView.FromRecord(record).WithRules(record.Gamemode, record.RuleCode, preset, settings);
	}
}
