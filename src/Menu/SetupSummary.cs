using System.Collections.Generic;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>A card with every rule of the setup at a glance and a button for its code, whichever tab is open.</summary>
public static class SetupSummary
{
	/// <summary>How much of the card's width the labels take.</summary>
	private const float _labelShare = 0.32f;

	private const float _titleRows = 1.6f;

	/// <summary>How much of the title's line Copy Code takes.</summary>
	private const float _buttonShare = 0.34f;

	/// <summary>How tall a line is in rows, when there is room for it.</summary>
	private const float _lineRows = 1.25f;

	/// <summary>Draws the card at the bottom of <paramref name="room" />, or nothing when it does not fit.</summary>
	public static void Draw(ImGui gui, ImRect room, string title, string code, IReadOnlyList<ReportRow> rules)
	{
		float pad = UiMetrics.Gap(gui);
		float count = _titleRows + rules.Count;
		float line = Mathf.Min(gui.GetRowHeight() * _lineRows, (room.H - pad * 2f) / count);

		if (line < gui.GetRowHeight())
		{
			return;
		}

		float height = pad * 2f + line * count;

		ImRect card = new(room.X, room.Y, room.W, height);
		UiColumn rows = new(card.WithPadding(pad), line);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, pad * 0.5f);
		DrawTitle(gui, rows.Row(_titleRows), title, code);

		foreach (ReportRow rule in rules)
		{
			DrawRule(gui, rows.Row(1f), rule);
		}
	}

	/// <summary>The gamemode's name, and Copy Code at the right.</summary>
	private static void DrawTitle(ImGui gui, ImRect row, string title, string code)
	{
		float pad = row.H * 0.1f;
		float width = row.W * _buttonShare;
		ImRect button = new(row.Right - width, row.Y + pad, width, row.H - pad * 2f);
		ImRect name = new(row.X, row.Y, row.W - width - UiMetrics.Gap(gui), row.H);

		UiText.Draw(gui, title, Color.Style.Text.Strong, name,
			UiText.Fit(gui, title, gui.Style.Layout.TextSize * 1.1f, name.W), 0f);

		if (UiWidgets.IconButton(gui, button, UiIcon.Copy, "Copy Code", Color.Style.Action.Skip))
		{
			RuleCodeClipboard.Copy(code);
		}
	}

	private static void DrawRule(ImGui gui, ImRect row, ReportRow rule)
	{
		float text = gui.Style.Layout.TextSize;
		ImRect label = row.TakeLeft(row.W * _labelShare, out ImRect value);

		UiText.Draw(gui, rule.Label, Color.Style.Text.Muted, label, text, 0f);
		UiText.Draw(gui, rule.Value, rule.ValueColour, value, UiText.Fit(gui, rule.Value, text, value.W), 0f);
	}
}
