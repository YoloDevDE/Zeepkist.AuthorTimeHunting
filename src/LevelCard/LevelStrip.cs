using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The Level Card under the Hunt Bar, as wide as it: the level, the bar of its attempts, and the attempt and the time in one
///     line. The list of attempts slides out of it.
/// </summary>
public static class LevelStrip
{
	/// <summary>How tall the line is, and the bar of attempts in it, in rows.</summary>
	private const float _lineRows = 1.3f;

	private const float _barRows = 0.4f;

	/// <summary>The room around it, in rows: at the sides, and above and below.</summary>
	private const float _sideRows = 0.5f;

	private const float _padRows = 0.15f;

	private const string _by = " by ";

	/// <summary>The level's name, the bar and the effort, as shares of the width.</summary>
	private static readonly float[] _columns = [0.38f, 0.3f, 0.32f];

	/// <summary>The line on the side of the Hunt Bar, which is under it at the bottom of the screen.</summary>
	public static void Draw(ImGui gui, RunHudView view, AthCtx ctx, ImRect strip, bool bottom)
	{
		float row = gui.GetRowHeight();
		ImRect rect = new(
			strip.X + row * _sideRows,
			strip.Y + row * _padRows,
			strip.W - row * _sideRows * 2f,
			strip.H - row * _padRows * 2f
		);
		float height = row * _lineRows;
		float cards = row * CardRows.Count(ctx);
		float list = rect.H - height - cards;
		ImRect line = new(rect.X, bottom ? rect.Y : rect.Top - height, rect.W, height);
		ImRect below = new(rect.X, bottom ? line.Top : rect.Y, rect.W, cards + list);
		ImRect bar = UiWidgets.Cell(line, _columns, 1);
		float gap = row * _sideRows;
		float barHeight = row * _barRows;

		DrawName(gui, view, UiWidgets.Cell(line, _columns, 0));
		AttemptList.DrawBar(gui, new ImRect(bar.X + gap, bar.Center.y - barHeight * 0.5f, bar.W - gap * 2f, barHeight), ctx);
		EffortRow.Draw(gui, view, UiWidgets.Cell(line, _columns, 2));
		CardRows.Draw(gui, new UiColumn(below, row), ctx);
		AttemptList.Draw(gui, new ImRect(below.X, below.Y, below.W, list), ctx);
	}

	/// <summary>How tall it is with the list <paramref name="shown" /> of the way out.</summary>
	public static float Height(ImGui gui, AthCtx ctx, float shown)
	{
		return gui.GetRowHeight() * (_lineRows + _padRows * 2f + CardRows.Count(ctx)) + AttemptList.Height(gui, ctx) * shown;
	}

	/// <summary>"Level A-01 by Yannic". A long name gets smaller, and leaves out who made the level before that.</summary>
	private static void DrawName(ImGui gui, RunHudView view, ImRect cell)
	{
		float size = gui.Style.Layout.TextSize;
		float whole = UiText.Width(gui, view.LevelName + _by + view.Author, size);

		if (whole > cell.W || !Plugin.Instance.MyConfig.ShowLevelCardAuthor.Value)
		{
			UiText.Left(gui, view.LevelName, Color.Style.Text.LevelName, cell);
			return;
		}

		float x = UiText.Run(gui, view.LevelName, Color.Style.Text.LevelName, cell, cell.X, size);

		x = UiText.Run(gui, _by, Color.Style.Text.Muted, cell, x, size);
		UiText.Run(gui, view.Author, Color.Style.Text.AuthorName, cell, x, size);
	}
}
