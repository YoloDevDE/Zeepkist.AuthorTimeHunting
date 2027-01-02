using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.History;

/// <summary>
///     The pages of a hunt's report: its numbers in cards, its levels, stats and trophies, and the detail of each. Opens no
///     scrollable of its own: Imui's would cover the header. Drawn on the ATH Menu's Recap page and in the recap over the
///     race.
/// </summary>
public class ResultsScreen
{
	/// <summary>How tall a level's tile in the list is, in rows.</summary>
	private const float _levelRows = 1.3f;

	private const float _headerSize = 0.8f;

	/// <summary>How much of the page's width a level's card takes, and its text against the theme's.</summary>
	private const float _cardShare = 0.5f;

	private const float _cardText = 0.85f;

	private static readonly float[] _levelWeights = [0.05f, 0.26f, 0.16f, 0.15f, 0.17f, 0.09f, 0.12f];

	private static readonly string[] _levelHeader = ["#", "LEVEL", "BY", "RESULT", "HIGHEST MEDAL", "ATTEMPTS", "TIME"];

	private readonly MedalArt _medals;

	/// <summary>The trophy last opened: its card takes the focus back when the trophies show again.</summary>
	private RunAward _award;

	/// <summary>How tall the stats and trophies beside a level's card were last frame, so the page makes room for them.</summary>
	private float _awardsHeight;

	/// <summary>The open level as the Level Summary's card shows it, made once per level opened.</summary>
	private LevelSummaryView _card;

	private LevelRow _level;

	/// <summary>The levels a pressed trophy was earned on, listed in place of the trophies. Null when none is open.</summary>
	private IReadOnlyList<LevelRow> _picked;

	private RunReportView _report;

	/// <summary>The level whose detail B just closed: its row takes the focus back when the list shows again.</summary>
	private LevelRow _returnTo;

	public ResultsScreen(MedalArt medals, bool playsLevels)
	{
		_medals = medals;
		PlaysLevels = playsLevels;
	}

	public AthController ActiveRun { get; set; }

	/// <summary>Whether a level's detail offers to play it again: on the recap over the race, not for a past run.</summary>
	public bool PlaysLevels { get; set; }

	public bool Visible => _report != null;

	/// <summary>A level's detail, a trophy's levels or all the levels are open in place of the page.</summary>
	public bool Drilled => _level != null || _picked != null;

	public void Close()
	{
		_report = null;
	}

	/// <summary>Back from a level's detail to the list it was opened from, with the focus on its row.</summary>
	public void CloseLevel()
	{
		_returnTo = _level;
		_level = null;
	}

	/// <summary>
	///     The run on one page: its numbers, a bar of its levels, its stats and its trophies. A pressed level bar,
	///     trophy or level opens in place of the page, until B or Back leads back to it. <paramref name="viewTop" /> is
	///     the top of what shows of the page as it scrolls, where a list's header stays.
	/// </summary>
	public void DrawPage(ImGui gui, float viewTop)
	{
		if (Drilled)
		{
			DrawDrilled(gui, viewTop);
			return;
		}

		DrawSections(gui, _report.Sections);

		if (LevelsBar.Draw(gui, UiMetrics.Row(gui, LevelsBar.Rows), _report.Levels))
		{
			OpenLevels(_report.Levels);
		}

		DrawAwardRow(gui, "STATS", _report.Stats, _award);
		DrawAwardRow(gui, "TROPHIES", _report.Trophies, _award);
		_award = null;
	}

	/// <summary>
	///     The level open, or else the levels of the trophy open, with Back for the pointer on top - for the recap
	///     over the race, which has no column beside it to keep Back in.
	/// </summary>
	public void DrawPicked(ImGui gui)
	{
		if (Drilled && UiWidgets.Back(gui))
		{
			StepBack();
			return;
		}

		DrawDrilled(gui, float.PositiveInfinity);
	}

	/// <summary>A trophy earned on one level opens its detail, one earned on several lists them first.</summary>
	public void OpenAward(RunAward award)
	{
		_award = award;

		List<LevelRow> levels = award.LevelUids.Select(uid => _report.Levels.FirstOrDefault(level => level.Uid == uid))
			.Where(level => level != null)
			.ToList();

		if (levels.Count == 1)
		{
			_level = levels[0];
			return;
		}

		OpenLevels(levels);
	}

	/// <summary>Lists these levels in place of the trophies, each opening its detail.</summary>
	public void OpenLevels(IReadOnlyList<LevelRow> levels)
	{
		_picked = levels;
		_level = null;
	}

	public void Show(RunReportView report)
	{
		_report = report;
		_level = null;
		_picked = null;
		_returnTo = null;
	}

	/// <summary>
	///     B one step back: from a level to the list it came from, from a trophy's levels to the trophies. False when
	///     nothing was open.
	/// </summary>
	public bool StepBack()
	{
		if (_level != null)
		{
			CloseLevel();
			return true;
		}

		if (_picked == null)
		{
			return false;
		}

		_picked = null;

		return true;
	}

	private static void DrawLevelHeader(ImGui gui, ImRect rect)
	{
		ImRect row = Inner(gui, rect);
		float size = gui.Style.Layout.TextSize * _headerSize;

		for (int column = 0; column < _levelHeader.Length; column++)
		{
			UiText.Draw(gui, _levelHeader[column], Color.Style.Text.Muted, LevelCell(row, column), size, LevelAlign(column));
		}
	}

	/// <summary>The cards in two columns, each card going into whichever column is shorter so far.</summary>
	private static void DrawSections(ImGui gui, IReadOnlyList<ReportSection> sections)
	{
		if (sections.Count == 0)
		{
			return;
		}

		float gap = gui.Style.Layout.Spacing * 2f;
		float width = (gui.GetLayoutWidth() - gap) * 0.5f;
		List<ImRect> placed = Place(gui, sections, width, gap);
		float height = 0f;

		foreach (ImRect card in placed)
		{
			height = Mathf.Max(height, -card.Y);
		}

		ImRect area = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), height);

		for (int i = 0; i < sections.Count; i++)
		{
			ImRect card = placed[i];

			ReportCard.Draw(gui, new ImRect(area.X + card.X, area.Top + card.Y, card.W, card.H), sections[i]);
		}
	}

	/// <summary>The header again at the top of what shows, on a panel over the rows, once the page scrolled past it.</summary>
	private static void DrawStickyHeader(ImGui gui, ImRect header, float viewTop)
	{
		if (header.Top <= viewTop)
		{
			return;
		}

		ImRect sticky = new(header.X, viewTop - header.H, header.W, header.H);

		gui.Canvas.Rect(sticky, Color.Style.Surface.Backdrop, sticky.H * 0.2f);
		DrawLevelHeader(gui, sticky);
	}

	private static List<RunAward> EarnedOn(IReadOnlyList<RunAward> awards, LevelRow level)
	{
		return awards.Where(award => award.LevelUids.Contains(level.Uid)).ToList();
	}

	/// <summary>The tile with room left and right, so the text does not touch its edges.</summary>
	private static ImRect Inner(ImGui gui, ImRect tile)
	{
		float pad = gui.Style.Layout.Spacing * 1.5f;

		return new ImRect(tile.X + pad, tile.Y, tile.W - pad * 2f, tile.H);
	}

	/// <summary>The words read from the left, the counts from the right.</summary>
	private static float LevelAlign(int column)
	{
		return column >= 5 ? 1f : 0f;
	}

	private static ImRect LevelCell(ImRect row, int column)
	{
		return UiWidgets.Cell(row, _levelWeights, column);
	}

	/// <summary>Where each card goes, measured from the top left corner of the area: x to the right, y down as negative.</summary>
	private static List<ImRect> Place(ImGui gui, IReadOnlyList<ReportSection> sections, float width, float gap)
	{
		List<ImRect> placed = [];
		float left = 0f;
		float right = 0f;

		foreach (ReportSection section in sections)
		{
			float height = ReportCard.Height(gui, section);

			if (left <= right)
			{
				placed.Add(new ImRect(0f, -left - height, width, height));
				left += height + gap;
				continue;
			}

			placed.Add(new ImRect(width + gap, -right - height, width, height));
			right += height + gap;
		}

		return placed;
	}

	private static async void PlayLevel(int index)
	{
		try
		{
			await Plugin.Instance.Services.Playlist.SkipToLevel(index);
		}
		catch (Exception e)
		{
			Logger.LogError($"ResultsScreen: Could not play the level: {e.Message}");
			FrogNotification.Error("The level could not be played");
		}
	}

	/// <summary>
	///     The trophies or the stats under their heading, all there at once. A pressed card opens its levels; the
	///     card of <paramref name="refocus" /> takes the focus.
	/// </summary>
	private void DrawAwardRow(ImGui gui, string heading, IReadOnlyList<RunAward> awards, RunAward refocus)
	{
		if (awards.Count == 0)
		{
			return;
		}

		AwardsPanel.DrawHeading(gui, heading, awards);
		AwardsPanel.Draw(gui, awards, float.PositiveInfinity, refocus, OpenAward);
	}

	/// <summary>The level open, or else the levels of the trophy open, their header staying at <paramref name="viewTop" />.</summary>
	private void DrawDrilled(ImGui gui, float viewTop)
	{
		if (_level != null)
		{
			DrawLevelDetail(gui, _level, viewTop);
			return;
		}

		if (_picked == null)
		{
			return;
		}

		DrawLevelList(gui, _picked, viewTop);
	}

	/// <summary>
	///     The stats and trophies of the run earned on the level, beside its card. None takes the focus by itself:
	///     the card the level was opened from would hold it there.
	/// </summary>
	private void DrawEarned(ImGui gui, ImRect side, LevelRow level)
	{
		gui.Layout.Push(ImAxis.Vertical, side);

		try
		{
			DrawAwardRow(gui, "STATS", EarnedOn(_report.Stats, level), null);
			DrawAwardRow(gui, "TROPHIES", EarnedOn(_report.Trophies, level), null);
			_awardsHeight = gui.Layout.GetContentRect().H;
		}
		finally
		{
			gui.Layout.Pop();
		}
	}

	/// <summary>
	///     The level as a small recap: its card the way the Level Summary shows it, stamp and all, and beside it the
	///     stats and trophies of the run earned on it. Only they scroll: the card stays at <paramref name="viewTop" />.
	/// </summary>
	private void DrawLevelDetail(ImGui gui, LevelRow level, float viewTop)
	{
		if (_card == null || _card.Uid != level.Uid)
		{
			_card = LevelSummaryView.FromRow(level, _report);
		}

		float text = gui.Style.Layout.TextSize * _cardText;
		float width = gui.GetLayoutWidth() * _cardShare;
		float gap = UiMetrics.Gap(gui) * 2f;
		float cardHeight = LevelSummaryOverlay.CardHeight(gui, text, width);
		ImRect area = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), Mathf.Max(cardHeight, _awardsHeight));

		float cardTop = Mathf.Min(area.Top, viewTop);

		Plugin.Instance.Services.LevelSummary.DrawCard(
			gui,
			new ImRect(area.X, cardTop - cardHeight, width, cardHeight),
			_card,
			text,
			1f
		);
		DrawEarned(gui, new ImRect(area.X + width + gap, area.Y, area.W - width - gap, area.H), level);
		DrawPlay(gui, level);
	}

	/// <summary>The levels under their header. Scrolled past it, the header stays at <paramref name="viewTop" />.</summary>
	private void DrawLevelList(ImGui gui, IReadOnlyList<LevelRow> levels, float viewTop)
	{
		ImRect header = UiMetrics.Row(gui, 0.9f);

		DrawLevelHeader(gui, header);

		foreach (LevelRow level in levels)
		{
			bool clicked = DrawLevelRow(gui, level);

			ReturnFocus(level);

			if (!clicked)
			{
				continue;
			}

			_level = level;
		}

		_returnTo = null;
		DrawStickyHeader(gui, header, viewTop);
	}

	/// <summary>One level of the run on a tile of its own; the whole tile opens it.</summary>
	private bool DrawLevelRow(ImGui gui, LevelRow level)
	{
		ImRect tile = UiMetrics.Row(gui, _levelRows);
		float size = gui.Style.Layout.TextSize;

		gui.Canvas.Rect(tile, Color.Style.Surface.Tile, tile.H * 0.2f);

		bool clicked = UiWidgets.Clickable(gui, tile);
		ImRect row = Inner(gui, tile);

		UiText.Draw(gui, UiNumbers.Text(level.Index), Color.Style.Text.Muted, LevelCell(row, 0), size, 0f);
		UiText.Draw(gui, level.Name, Color.Style.Text.LevelName, LevelCell(row, 1), size, 0f);
		UiText.Draw(gui, level.Author, Color.Style.Text.Muted, LevelCell(row, 2), size, 0f);
		UiText.Draw(gui, level.Status, level.StatusColour, LevelCell(row, 3), size, 0f);
		DrawMedal(gui, LevelCell(row, 4), level.Medal, size);
		UiText.Draw(gui, level.Attempts, Color.Style.Text.Default, LevelCell(row, 5), size, 1f);
		UiText.Draw(gui, level.Duration, Color.Style.Text.Default, LevelCell(row, 6), size, 1f);

		return clicked;
	}

	/// <summary>The best medal the level earned, its picture before its name in its color. None without one.</summary>
	private void DrawMedal(ImGui gui, ImRect cell, HuntMedal? medal, float size)
	{
		if (medal == null)
		{
			UiText.Draw(gui, "None", Color.Style.Text.Muted, cell, size, 0f);
			return;
		}

		float side = cell.H * 0.7f;
		ImRect icon = new(cell.X, cell.Y + (cell.H - side) * 0.5f, side, side);
		ImRect name = new(icon.Right + side * 0.3f, cell.Y, cell.W - side * 1.3f, cell.H);

		UiWidgets.Medal(gui, icon, _medals.Of(medal.Value), MedalColours.Of(medal.Value));
		UiText.Draw(gui, RunSettings.NameOf(medal.Value), MedalColours.Of(medal.Value), name, size, 0f);
	}

	/// <summary>
	///     Plays the level again, once the run is over and while the lobby's playlist still has it. Only on the recap
	///     over the race, not in the history.
	/// </summary>
	private void DrawPlay(ImGui gui, LevelRow level)
	{
		if (!PlaysLevels)
		{
			return;
		}

		int index = Plugin.Instance.Services.Playlist.IndexOf(level.Uid);
		bool enabled = index >= 0 && (ActiveRun == null || ActiveRun.Ctx.IsOver);

		ImRect row = UiMetrics.ButtonRow(gui);

		if (!UiHold.Button(
			    gui,
			    row,
			    "Hold Play Level to play it",
			    UiHold.StartSeconds,
			    () => UiWidgets.ActionButton(gui, row, UiIcon.Play, "Play Level", Color.Style.Action.Resume, enabled)
		    ) || !enabled)
		{
			return;
		}

		Close();
		PlayLevel(index);
	}

	/// <summary>Puts the focus on the level row just drawn when it is the one whose detail was just closed.</summary>
	private void ReturnFocus(LevelRow level)
	{
		if (_returnTo == null || !ReferenceEquals(level, _returnTo))
		{
			return;
		}

		UiFocus.FocusLast();
	}
}
