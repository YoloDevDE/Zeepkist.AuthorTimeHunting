using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     One <see cref="ReportSection" /> as a card on the run report: its title, then a label on the left and its
///     value on the right of every row, close enough together to be read as a pair.
/// </summary>
public static class ReportCard
{
	/// <summary>The most of a row a label may take before the value gets the rest.</summary>
	private const float _labelShare = 0.6f;

	public static float Height(ImGui gui, ReportSection section)
	{
		return gui.GetRowHeight() * (section.Rows.Count + 1) + Padding(gui) * 2f;
	}

	public static void Draw(ImGui gui, ImRect rect, ReportSection section)
	{
		gui.Canvas.Rect(rect, Color.Style.Surface.Tile, Padding(gui));

		UiColumn column = new(rect.WithPadding(Padding(gui)), gui.GetRowHeight());

		UiWidgets.Heading(gui, column.Row(1f), section.Title);

		foreach (ReportRow row in section.Rows)
		{
			DrawRow(gui, column.Row(1f), row);
		}
	}

	private static void DrawRow(ImGui gui, ImRect rect, ReportRow row)
	{
		float size = gui.Style.Layout.TextSize;
		float label = Mathf.Min(UiText.Width(gui, row.Label, size), rect.W * _labelShare);
		float gap = gui.Style.Layout.InnerSpacing;

		UiText.Draw(gui, row.Label, Color.Style.Text.Muted, new ImRect(rect.X, rect.Y, label, rect.H), size, 0f);
		UiText.Draw(gui, row.Value, row.ValueColour,
			new ImRect(rect.X + label + gap, rect.Y, rect.W - label - gap, rect.H), size, 1f);
	}

	private static float Padding(ImGui gui)
	{
		return gui.Style.Layout.Spacing * 2f;
	}
}
