using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The end-of-run report: a large results screen with tabs, in the shape a party game
///     puts up when the round is over. The medals count up, then the trophies are turned over one by one, each
///     with a cling a step higher - only the first time in a run. Its numbers come in cards rather than one long table.
///     Opens no scrollable of its own: Imui's would cover the header, and every tab already scrolls.
///     Drawn on the ATH Menu's Recap page.
/// </summary>
public class ResultsScreen
{
	private const float _headlineSize = 1.9f;

	/// <summary>How tall a medal tile under the headline is, in rows.</summary>
	private const float _tileRows = 2f;

	/// <summary>The widest a medal tile gets, so the three stay together in the middle.</summary>
	private const float _tileMaxWidth = 170f;

	/// <summary>How tall a level's tile in the list is, in rows.</summary>
	private const float _levelRows = 1.3f;

	private const float _headerSize = 0.8f;

	private const float _thumbnailMaxWidth = 360f;

	/// <summary>How long the medal counts take to count up from zero.</summary>
	private const float _countSeconds = 1f;

	/// <summary>When the first highlight is turned over: once the medals have counted up.</summary>
	private const float _awardsDelay = 1.1f;

	/// <summary>The most trophy cards side by side in the menu, beside its left column.</summary>
	private const int _menuColumns = 3;

	private static readonly float[] _levelWeights = [0.06f, 0.34f, 0.2f, 0.18f, 0.08f, 0.14f];

	private static readonly string[] _levelHeader = ["#", "LEVEL", "BY", "RESULT", "TRIES", "TIME"];

	private readonly MedalArt _medals;

	private readonly HudSounds _sounds;

	/// <summary>How many highlights have had their cling.</summary>
	private int _announced;

	/// <summary>The trophy last opened: its card takes the focus back when the trophies show again.</summary>
	private RunAward _award;

	private LevelRow _level;

	/// <summary>The levels a pressed trophy was earned on, listed in place of the trophies. Null when none is open.</summary>
	private IReadOnlyList<LevelRow> _picked;

	private RunReportView _report;

	/// <summary>The level whose detail B just closed: its row takes the focus back when the list shows again.</summary>
	private LevelRow _returnTo;

	/// <summary>When the report was put up, which everything that counts up or turns over starts from.</summary>
	private float _shownAt;

	public ResultsScreen(MedalArt medals, HudSounds sounds)
	{
		_medals = medals;
		_sounds = sounds;
	}

	public AthController ActiveRun { get; set; }

	public bool Visible => _report != null;

	/// <summary>A level's detail or a trophy's levels are open in place of the trophies or the level list.</summary>
	public bool Drilled => _level != null || _picked != null;

	/// <summary>Without <paramref name="animate" />, everything is already counted up and turned over, without a sound.</summary>
	public void Show(RunReportView report, bool animate)
	{
		_report = report;
		_level = null;
		_picked = null;
		_returnTo = null;
		_shownAt = animate ? Time.unscaledTime : float.NegativeInfinity;
		_announced = animate ? 0 : report.Awards.Count;
	}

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

	/// <summary>A trophy earned on one level opens its detail, one earned on several lists them first.</summary>
	public void OpenAward(RunAward award)
	{
		_award = award;

		List<LevelRow> levels = award.LevelUids
			.Select(uid => _report.Levels.FirstOrDefault(level => level.Uid == uid)).Where(level => level != null)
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

	/// <summary>The level open, or else the levels of the trophy open, with Back for the pointer.</summary>
	public void DrawPicked(ImGui gui)
	{
		if (_level != null)
		{
			DrawLevelDetail(gui, _level);
			return;
		}

		if (_picked == null)
		{
			return;
		}

		if (UiWidgets.Back(gui))
		{
			StepBack();
			return;
		}

		DrawLevelList(gui, _picked);
	}

	/// <summary>The report into the window being drawn: the headline, then the tabs.</summary>
	public void Draw(ImGui gui)
	{
		DrawHeadline(gui, _report);
		DrawTabs(gui, _report);
	}

	/// <summary>Who drove, what it came to, and the three counts on tiles in the middle.</summary>
	private void DrawHeadline(ImGui gui, RunReportView report)
	{
		float text = gui.Style.Layout.TextSize;

		Centered(gui, report.Kicker, UiText.Muted(gui), text * 0.9f);
		Centered(gui, report.PlayerName, UiText.Default(gui), text * _headlineSize);
		Centered(gui, report.Headline, Color.Zeepkist.Medal.AuthorText, text * 1.2f);
		DrawMode(gui, report);

		DrawMedalTiles(gui, report);
	}

	/// <summary>What the hunt was and its code: a preset's name in color, a custom setup's gray.</summary>
	private static void DrawMode(ImGui gui, RunReportView report)
	{
		if (report.Mode == null)
		{
			return;
		}

		Color32 colour = report.IsPreset ? Color.Zeepkist.Medal.AuthorText : UiText.Muted(gui);
		string line = report.RuleCode == null ? report.Mode : $"{report.Mode}  -  {report.RuleCode}";

		Centered(gui, line, colour, gui.Style.Layout.TextSize * 0.9f);
	}

	private void DrawMedalTiles(ImGui gui, RunReportView report)
	{
		float gap = gui.Style.Layout.Spacing * 2f;
		ImRect strip = UiMetrics.Row(gui, _tileRows);
		float width = Mathf.Min(_tileMaxWidth, (strip.W - gap * 2f) / 3f);
		float left = strip.X + (strip.W - width * 3f - gap * 2f) * 0.5f;

		ImRect author = Tile(gui, new ImRect(left, strip.Y, width, strip.H));
		ImRect gold = Tile(gui, new ImRect(left + width + gap, strip.Y, width, strip.H));
		ImRect skull = Tile(gui, new ImRect(left + (width + gap) * 2f, strip.Y, width, strip.H));

		UiWidgets.MedalCount(gui, author, _medals.Of(report.Goal), Counted(report.AuthorMedals),
			Color.Zeepkist.Medal.AuthorText);
		UiWidgets.MedalCount(gui, gold, _medals.Of(report.SkipMedal), Counted(report.GoldMedals),
			Color.Zeepkist.Medal.Gold);
		UiWidgets.IconCount(gui, skull, UiIcon.Skull, Counted(report.Penalties), Color.Style.Status.Penalty);
	}

	/// <summary>The count as far as it has counted up since the report was put up.</summary>
	private int Counted(int count)
	{
		float progress = Mathf.Clamp01((Time.unscaledTime - _shownAt) / _countSeconds);

		return Mathf.RoundToInt(count * UiMotion.Ease(progress));
	}

	/// <summary>Paints a tile and hands back the room inside it.</summary>
	private static ImRect Tile(ImGui gui, ImRect rect)
	{
		gui.Canvas.Rect(rect, Color.Style.Surface.Tile, rect.H * 0.2f);

		return rect.WithPadding(gui.Style.Layout.Spacing * 1.5f);
	}

	private static void Centered(ImGui gui, string text, Color32 colour, float size)
	{
		ImTextSettings settings = new(size, 0.5f, 0f, true);
		gui.Text(text.AsSpan(), in settings, colour);
	}

	private void DrawTabs(ImGui gui, RunReportView report)
	{
		ImRect pane = gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetLayoutHeight());

		gui.BeginTabsPane(pane);

		try
		{
			DrawTabPages(gui, report);
		}
		finally
		{
			gui.EndTabsPane();
		}
	}

	/// <summary>Highlights only where there are some: a run saved before they were kept has none.</summary>
	private void DrawTabPages(ImGui gui, RunReportView report)
	{
		if (report.Awards.Count > 0 && gui.BeginTab("Trophies".AsSpan()))
		{
			DrawAwards(gui);
			gui.EndTab();
		}

		if (gui.BeginTab("Overview".AsSpan()))
		{
			DrawOverview(gui);
			gui.EndTab();
		}

		if (!gui.BeginTab("Levels".AsSpan()))
		{
			return;
		}

		DrawLevels(gui);
		gui.EndTab();
	}

	/// <summary>The trophies turning over, and a cling for each one the moment it does. A pressed card opens its levels.</summary>
	public void DrawAwards(ImGui gui)
	{
		if (Drilled)
		{
			DrawPicked(gui);
			return;
		}

		_returnTo = null;

		int shown = AwardsPanel.Draw(gui, _report.Awards, Time.unscaledTime - _shownAt - _awardsDelay, _menuColumns,
			_award, OpenAward);

		_award = null;

		if (shown <= _announced)
		{
			return;
		}

		_sounds.Award(_announced);
		_announced = shown;
	}

	/// <summary>The run's numbers as cards in two columns.</summary>
	public void DrawOverview(ImGui gui)
	{
		DrawSections(gui, _report.Sections);
	}

	/// <summary>Every level of the run as a row, or the detail of the one opened.</summary>
	public void DrawLevels(ImGui gui)
	{
		if (_level != null)
		{
			DrawLevelDetail(gui, _level);
			return;
		}

		IReadOnlyList<LevelRow> levels = _report.Levels;

		if (levels.Count == 0)
		{
			UiText.Left(gui, "No levels were played.", UiText.Muted(gui), UiMetrics.Row(gui, 1f));
			return;
		}

		DrawLevelList(gui, levels);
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

	/// <summary>The level's picture beside its name, then its times and the effort it took as two cards.</summary>
	private void DrawLevelDetail(ImGui gui, LevelRow level)
	{
		if (UiWidgets.Back(gui))
		{
			CloseLevel();
			return;
		}

		DrawLevelTitle(gui, level);
		DrawSections(gui, LevelSections(gui, level, _report.TargetName, RunSettings.NameOf(_report.SkipMedal)));
		DrawPlay(gui, level);
	}

	/// <summary>Plays the level again, once the run is over and while the lobby's playlist still has it.</summary>
	private void DrawPlay(ImGui gui, LevelRow level)
	{
		int index = Plugin.Instance.Services.Playlist.IndexOf(level.Uid);
		bool enabled = index >= 0 && (ActiveRun == null || ActiveRun.Ctx.IsOver);

		if (!UiWidgets.ActionButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Play, "Play Level", Color.Style.Action.Resume,
			    enabled))
		{
			return;
		}

		Close();
		PlayLevel(index);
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

	private static void DrawLevelTitle(ImGui gui, LevelRow level)
	{
		float text = gui.Style.Layout.TextSize;
		float width = Mathf.Min(gui.GetLayoutWidth() * 0.4f, _thumbnailMaxWidth);
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), width * 9f / 16f);
		float gap = gui.Style.Layout.Spacing * 2f;

		DrawThumbnail(gui, new ImRect(row.X, row.Y, width, row.H), level);

		UiColumn side = new(new ImRect(row.X + width + gap, row.Y, row.W - width - gap, row.H), gui.GetRowHeight());

		UiText.Draw(gui, level.Name, Color.Style.Text.LevelName, side.Row(1.4f), text * 1.4f, 0f);
		UiText.Draw(gui, level.ByAuthor, Color.Style.Text.AuthorName, side.Row(1f), text, 0f);
		side.Space(0.5f);
		UiText.Draw(gui, level.StatusUpper, level.StatusColour, side.Row(1.5f), text * 1.5f, 0f);
	}

	private static IReadOnlyList<ReportSection> LevelSections(ImGui gui, LevelRow level, string targetName,
		string skipName)
	{
		Color32 best = level.BestWithDelta == null ? UiText.Muted(gui) : level.StatusColour;

		return
		[
			new ReportSection("TIMES",
			[
				new ReportRow(targetName, level.TargetTime, Color.Zeepkist.Medal.AuthorText),
				new ReportRow(skipName, level.SkipTime, Color.Zeepkist.Medal.Gold),
				new ReportRow("Your Best", level.BestWithDelta ?? "never finished", best)
			]),
			new ReportSection("EFFORT",
			[
				new ReportRow("Attempts", level.Attempts),
				new ReportRow("Crashes", level.Crashes),
				new ReportRow("Wheels Lost", level.WheelsLost),
				new ReportRow("Time Spent", level.Duration)
			])
		];
	}

	private static void DrawThumbnail(ImGui gui, ImRect box, LevelRow level)
	{
		Texture2D thumbnail = LevelThumbnails.Get(level.Uid);

		if (thumbnail == null)
		{
			gui.Canvas.Rect(box, Color.Style.Surface.Tile, box.H * 0.05f);
			UiText.Centre(gui, "no thumbnail", UiText.Muted(gui), box, gui.Style.Layout.TextSize);
			return;
		}

		gui.Image(thumbnail, box);
	}

	private void DrawLevelList(ImGui gui, IReadOnlyList<LevelRow> levels)
	{
		DrawLevelHeader(gui);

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

	private static void DrawLevelHeader(ImGui gui)
	{
		ImRect row = Inner(gui, UiMetrics.Row(gui, 0.9f));
		float size = gui.Style.Layout.TextSize * _headerSize;

		for (int column = 0; column < _levelHeader.Length; column++)
		{
			UiText.Draw(gui, _levelHeader[column], Color.Style.Text.Muted, LevelCell(row, column), size,
				LevelAlign(column));
		}
	}

	/// <summary>One level of the run on a tile of its own; the whole tile opens it.</summary>
	private static bool DrawLevelRow(ImGui gui, LevelRow level)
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
		UiText.Draw(gui, level.Attempts, Color.Style.Text.Default, LevelCell(row, 4), size, 1f);
		UiText.Draw(gui, level.Duration, Color.Style.Text.Default, LevelCell(row, 5), size, 1f);

		return clicked;
	}

	/// <summary>The words read from the left, the counts from the right.</summary>
	private static float LevelAlign(int column)
	{
		return column >= 4 ? 1f : 0f;
	}

	private static ImRect LevelCell(ImRect row, int column)
	{
		return UiWidgets.Cell(row, _levelWeights, column);
	}

	/// <summary>The tile with room left and right, so the text does not touch its edges.</summary>
	private static ImRect Inner(ImGui gui, ImRect tile)
	{
		float pad = gui.Style.Layout.Spacing * 1.5f;

		return new ImRect(tile.X + pad, tile.Y, tile.W - pad * 2f, tile.H);
	}
}
