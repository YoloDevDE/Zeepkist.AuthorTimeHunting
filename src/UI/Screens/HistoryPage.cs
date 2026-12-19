using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>The History page both ATH menus share: every hunt this machine has recorded, each opening its recap in the Mini Menu.</summary>
public class HistoryPage
{
	private IReadOnlyList<HistoryRow> _history = [];

	/// <summary>Reads the records again, so a hunt finished since the last look shows up.</summary>
	public void Refresh()
	{
		_history = RunReportView.HistoryOnly(ZeepkistNetwork.LocalPlayer?.Username,
			Plugin.Instance.Services.History.Records).History;
	}

	public void Draw(ImGui gui)
	{
		if (_history.Count == 0)
		{
			UiText.Left(gui, "No runs recorded yet.", Color.Style.Text.Muted, UiMetrics.Row(gui, 1f));

			return;
		}

		HistoryTable.Header(gui);
		DrawRows(gui);
	}

	private void DrawRows(ImGui gui)
	{
		foreach (HistoryRow record in _history)
		{
			if (!HistoryTable.Row(gui, record, Plugin.Instance.Services.Medals))
			{
				continue;
			}

			Plugin.Instance.Services.Menu.Visible = false;
			Plugin.Instance.Services.MiniMenu.ShowFromHistory(RunReportView.FromRecord(record.Record));
		}
	}
}
