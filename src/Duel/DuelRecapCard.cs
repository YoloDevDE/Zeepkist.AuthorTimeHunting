using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     A player's card on the recap of a duel: their medals and losses, how long and how often they drove, and their
///     trophies. The card on the right is mirrored: it is drawn from its right edge to the middle.
/// </summary>
public class DuelRecapCard(MedalArt medals, bool mirrored)
{
	/// <summary>How many lines it is tall, with the room inside it.</summary>
	public const float Lines = 7.4f;

	private const float _padLines = 0.5f;

	private const float _nameSize = 1.4f;

	private const float _countSize = 1.5f;

	private const float _symbolLines = 1.6f;

	private float AlignOut => mirrored ? 1f : 0f;

	public void Draw(ImGui gui, ImRect card, RunReportView player, Color32 color, bool won, float line)
	{
		float text = gui.Style.Layout.TextSize;
		UiColumn column = new(card.WithPadding(line * _padLines), line);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, line * 0.3f);
		gui.Canvas.Rect(new ImRect(card.X, card.Top - line * 0.1f, card.W, line * 0.1f), color);

		ImRect name = column.Row(_nameSize);

		UiText.Draw(
			gui,
			player.PlayerName,
			color,
			name,
			UiText.Fit(gui, player.PlayerName, text * _nameSize, name.W * 0.85f),
			AlignOut
		);
		DrawWinner(gui, name, won);
		column.Space(0.2f);
		DrawCounts(gui, column.Row(1.4f), player);
		column.Space(0.3f);
		DrawEffort(gui, column.Row(1f), player);
		column.Space(0.3f);
		DrawTrophies(gui, column.Row(_symbolLines), player.Trophies);
	}

	private ImRect Column(ImGui gui, ImRect row, int index, int count)
	{
		return UiWidgets.Column(gui, row, mirrored ? count - 1 - index : index, count);
	}

	/// <summary>A symbol at the cell's outer edge and its number beside it, dim at 0.</summary>
	private void DrawCount(ImGui gui, ImRect cell, int count, Color32 color, Action<ImRect, Color32> drawSymbol)
	{
		float taken = cell.H + gui.Style.Layout.InnerSpacing;
		Color32 tint = count == 0 ? Color.Style.Text.Muted : color;

		drawSymbol(UiWidgets.Piece(cell, 0f, cell.H, mirrored), tint);
		UiText.Draw(
			gui,
			UiNumbers.Text(count),
			tint,
			UiWidgets.Piece(cell, taken, cell.W - taken, mirrored),
			gui.Style.Layout.TextSize * _countSize,
			AlignOut
		);
	}

	private void DrawCounts(ImGui gui, ImRect row, RunReportView player)
	{
		int columns = player.HasSkipMedal ? 3 : 2;

		DrawCount(
			gui,
			Column(gui, row, 0, columns),
			player.AuthorMedals,
			MedalColours.Of(player.Goal),
			(icon, tint) => UiWidgets.Medal(gui, icon, medals.Of(player.Goal), tint)
		);
		DrawCount(
			gui,
			Column(gui, row, columns - 1, columns),
			player.Penalties,
			Color.Style.Skip.Penalty,
			(icon, tint) => UiIcons.Draw(gui, icon, UiIcon.Heartbreak, tint)
		);

		if (!player.HasSkipMedal)
		{
			return;
		}

		DrawCount(
			gui,
			Column(gui, row, 1, columns),
			player.GoldMedals,
			MedalColours.Of(player.SkipMedal),
			(icon, tint) => UiWidgets.Medal(gui, icon, medals.Of(player.SkipMedal), tint)
		);
	}

	/// <summary>"Driven 12:31    Levels Played 7    Attempts 43", each in a column of its own.</summary>
	private void DrawEffort(ImGui gui, ImRect row, RunReportView player)
	{
		List<ReportRow> stats = player.Sections.SelectMany(section => section.Rows)
			.Where(stat => stat.Label is "Driven" or "Levels Played" or "Attempts")
			.ToList();

		for (int i = 0; i < stats.Count; i++)
		{
			ImRect cell = Column(gui, row, i, stats.Count);
			string words = $"{stats[i].Label}  {stats[i].Value}";

			UiText.Draw(
				gui,
				words,
				Color.Style.Text.Default,
				cell,
				UiText.Fit(gui, words, gui.Style.Layout.TextSize, cell.W),
				AlignOut
			);
		}
	}

	/// <summary>The trophies as symbols, as many as fit. Their names are in the player's own recap.</summary>
	private void DrawTrophies(ImGui gui, ImRect row, IReadOnlyList<RunAward> trophies)
	{
		float step = row.H + gui.Style.Layout.Spacing;
		int shown = Mathf.Min(trophies.Count, (int)(row.W / step));

		if (shown == 0)
		{
			UiText.Draw(gui, "No trophies", Color.Style.Text.Muted, row, gui.Style.Layout.TextSize, AlignOut);
			return;
		}

		for (int i = 0; i < shown; i++)
		{
			TrophyKind kind = trophies[i].Kind;

			AwardChips.DrawSymbol(
				gui,
				UiWidgets.Piece(row, step * i, row.H, mirrored),
				kind,
				TrophyCatalog.ColorOf(kind.Tier),
				kind.Tier == TrophyTier.Mythic
			);
		}
	}

	/// <summary>The cup stands at the middle of the screen.</summary>
	private void DrawWinner(ImGui gui, ImRect name, bool won)
	{
		if (!won)
		{
			return;
		}

		UiIcons.Draw(gui, UiWidgets.Piece(name, name.W - name.H, name.H, mirrored), UiIcon.Trophy, Color.Zeepkist.Medal.Gold);
	}
}
