using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The recap of a duel, the same for both players: what each of them did side by side, and level by level who was
///     faster. Each player's own recap opens from here.
/// </summary>
public class DuelRecapOverlay(MedalArt medals, RecapOverlay recap) : IZeepGUIDrawer
{
	/// <summary>How tall a line is, in heights of the text.</summary>
	private const float _lineHeight = 1.8f;

	private const float _titleSize = 1.6f;

	private const float _standingSize = 1.2f;

	/// <summary>The lines of the header, and of a player's card with the room inside it.</summary>
	private const float _headerLines = 4.6f;

	private const float _cardLines = 7.4f;

	private const float _padLines = 0.5f;

	private const float _nameSize = 1.4f;

	private const float _symbolLines = 1.6f;

	private const float _buttonRows = 1.5f;

	private const int _buttons = 3;

	/// <summary>How tall a level's row is, in lines: this with few levels, and never less than that with many.</summary>
	private const float _levelLines = 1.05f;

	private const float _leastLevelLines = 0.62f;

	/// <summary>How much of a level's row its text fills, and how much of the width its name has.</summary>
	private const float _levelText = 0.55f;

	private const float _levelNameShare = 0.44f;

	private const string _notReached = "Not reached";

	private readonly DuelScreen _screen = new("ATH Duel Recap");

	private string _title;

	private DuelRecapView _view;

	/// <summary>Whether it is up, the recap of one player opened from it included.</summary>
	public bool Visible => _view != null;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible || recap.Visible)
		{
			return;
		}

		try
		{
			_screen.Draw(gui, screen => DrawContent(gui, screen));
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelRecapOverlay: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Hide();
		}
	}

	public void Show(DuelRecapView view)
	{
		_view = view;
		_title = UiScreen.Spaced(view.Title);
		UiFocus.Reset();
	}

	public void Hide()
	{
		_view = null;
	}

	private void DrawContent(ImGui gui, ImRect screen)
	{
		float margin = UiMetrics.Margin(gui);
		float line = gui.Style.Layout.TextSize * _lineHeight;
		float width = UiScreen.Wide(screen);
		float left = screen.Center.x - width * 0.5f;
		ImRect buttons = new(left, screen.Y + ButtonHints.Height(gui) + margin, width, gui.GetRowHeight() * _buttonRows);
		ImRect players = new(left, screen.Top - line * (_headerLines + _cardLines), width, line * _cardLines);
		float bottom = buttons.Top + margin * 2f;

		DrawHeader(gui, new UiColumn(screen, line));
		DrawPlayer(gui, UiWidgets.CardColumn(gui, players, 0, 2), _view.Own, Color.Style.Text.Yours, _view.OwnWon);
		DrawPlayer(gui, UiWidgets.CardColumn(gui, players, 1, 2), _view.Rival, Color.Style.Status.Overtime, _view.RivalWon);
		DrawLevels(gui, new ImRect(left, bottom, width, players.Y - margin * 2f - bottom), line);
		DrawButtons(gui, buttons);
		ButtonHints.Draw(gui, screen, null, null);
	}

	private void DrawHeader(ImGui gui, UiColumn header)
	{
		float text = gui.Style.Layout.TextSize;

		header.Space(1f);
		UiText.Centre(gui, _title, _view.TitleColor, header.Row(_titleSize), text * _titleSize);
		UiText.Centre(gui, _view.Standing, Color.Style.Text.Strong, header.Row(_standingSize), text * _standingSize);
	}

	/// <summary>Who it is, their medals and losses, how long and how often they drove, and their trophies.</summary>
	private void DrawPlayer(ImGui gui, ImRect card, RunReportView player, Color32 color, bool won)
	{
		float text = gui.Style.Layout.TextSize;
		float line = text * _lineHeight;
		UiColumn column = new(card.WithPadding(line * _padLines), line);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, line * 0.3f);
		gui.Canvas.Rect(new ImRect(card.X, card.Top - line * 0.1f, card.W, line * 0.1f), color);

		ImRect name = column.Row(_nameSize);

		UiText.Draw(gui, player.PlayerName, color, name, UiText.Fit(gui, player.PlayerName, text * _nameSize, name.W * 0.85f),
			0f);
		DrawWinner(gui, name, won);
		column.Space(0.2f);
		DrawCounts(gui, column.Row(1.4f), player);
		column.Space(0.3f);
		DrawEffort(gui, column.Row(1f), player);
		column.Space(0.3f);
		DrawTrophies(gui, column.Row(_symbolLines), player.Trophies);
	}

	private static void DrawWinner(ImGui gui, ImRect name, bool won)
	{
		if (!won)
		{
			return;
		}

		UiIcons.Draw(gui, new ImRect(name.Right - name.H, name.Y, name.H, name.H), UiIcon.Trophy, Color.Zeepkist.Medal.Gold);
	}

	private void DrawCounts(ImGui gui, ImRect row, RunReportView player)
	{
		int columns = player.HasSkipMedal ? 3 : 2;

		UiWidgets.MedalCount(gui, UiWidgets.Column(gui, row, 0, columns), medals.Of(player.Goal), player.AuthorMedals,
			Color.Zeepkist.Medal.AuthorText);
		UiWidgets.IconCount(gui, UiWidgets.Column(gui, row, columns - 1, columns), UiIcon.Heartbreak, player.Penalties,
			Color.Style.Status.Penalty);

		if (!player.HasSkipMedal)
		{
			return;
		}

		UiWidgets.MedalCount(gui, UiWidgets.Column(gui, row, 1, columns), medals.Of(player.SkipMedal), player.GoldMedals,
			Color.Zeepkist.Medal.Gold);
	}

	/// <summary>"Driven 12:31    Levels Played 7    Attempts 43", each in a column of its own.</summary>
	private static void DrawEffort(ImGui gui, ImRect row, RunReportView player)
	{
		List<ReportRow> stats = player.Sections.SelectMany(section => section.Rows)
			.Where(stat => stat.Label is "Driven" or "Levels Played" or "Attempts").ToList();

		for (int i = 0; i < stats.Count; i++)
		{
			ImRect cell = UiWidgets.Column(gui, row, i, stats.Count);
			string words = $"{stats[i].Label}  {stats[i].Value}";

			UiText.Draw(gui, words, Color.Style.Text.Default, cell,
				UiText.Fit(gui, words, gui.Style.Layout.TextSize, cell.W), 0f);
		}
	}

	/// <summary>The trophies as symbols, as many as fit. Their names are in the player's own recap.</summary>
	private static void DrawTrophies(ImGui gui, ImRect row, IReadOnlyList<RunAward> trophies)
	{
		float step = row.H + gui.Style.Layout.Spacing;
		int shown = Mathf.Min(trophies.Count, (int)(row.W / step));

		if (shown == 0)
		{
			UiText.Left(gui, "No trophies", Color.Style.Text.Muted, row);
			return;
		}

		for (int i = 0; i < shown; i++)
		{
			TrophyKind kind = trophies[i].Kind;

			AwardChips.DrawSymbol(gui, new ImRect(row.X + step * i, row.Y, row.H, row.H), kind, TrophyCatalog.ColorOf(kind.Tier),
				kind.Tier == TrophyTier.Mythic);
		}
	}

	/// <summary>Every level in the middle of its row, the player's time left of it and the opponent's right of it.</summary>
	private void DrawLevels(ImGui gui, ImRect card, float line)
	{
		int count = _view.Levels.Count;
		ImRect inner = card.WithPadding(line * _padLines);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, line * 0.3f);

		if (count == 0)
		{
			return;
		}

		float height = Mathf.Clamp(inner.H / count, line * _leastLevelLines, line * _levelLines);
		int shown = Mathf.Min(count, (int)(inner.H / height + 0.01f));
		int first = count - shown;

		for (int i = 0; i < shown; i++)
		{
			DrawLevel(gui, new ImRect(inner.X, inner.Top - height * (i + 1), inner.W, height), _view.Levels[first + i],
				first + i + 1);
		}
	}

	private void DrawLevel(ImGui gui, ImRect row, DuelLevelRow level, int number)
	{
		float side = row.W * (1f - _levelNameShare) * 0.5f;
		float size = Mathf.Min(gui.Style.Layout.TextSize, row.H * _levelText);
		ImRect name = new(row.X + side, row.Y, row.W - side * 2f, row.H);
		string words = $"{number}. {level.Name}";

		if (number % 2 == 0)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Track, row.H * 0.2f);
		}

		UiText.Centre(gui, words, Color.Style.Text.LevelName, name, UiText.Fit(gui, words, size, name.W));
		DrawTime(gui, new ImRect(row.X, row.Y, side, row.H), level.Own, level.OwnIsFaster, size, true);
		DrawTime(gui, new ImRect(name.Right, row.Y, side, row.H), level.Rival, level.RivalIsFaster, size, false);
	}

	/// <summary>The medal beside the level's name and the best time next to it, green when it is the faster one.</summary>
	private void DrawTime(ImGui gui, ImRect cell, LevelRow level, bool faster, float size, bool right)
	{
		float pad = cell.H * 0.15f;
		float icon = cell.H - pad * 2f;
		float room = icon + pad * 4f;
		ImRect medal = new(right ? cell.Right - pad - icon : cell.X + pad, cell.Y + pad, icon, icon);
		ImRect words = new(right ? cell.X : cell.X + room, cell.Y, cell.W - room, cell.H);
		string time = level == null ? _notReached : level.PersonalBest ?? level.Status;
		Color32 color = faster ? Color.Style.Status.Positive : Color.Style.Text.Default;

		UiText.Draw(gui, time, level?.PersonalBest == null ? Color.Style.Text.Muted : color, words, size, right ? 1f : 0f);

		if (level == null)
		{
			return;
		}

		if (level.Medal == null)
		{
			gui.Canvas.Circle(medal.Center, icon * 0.25f, level.StatusColour);
			return;
		}

		UiWidgets.Medal(gui, medal, medals.Of(level.Medal.Value), level.StatusColour);
	}

	private void DrawButtons(ImGui gui, ImRect row)
	{
		if (UiWidgets.ActionButton(gui, UiWidgets.Column(gui, row, 0, _buttons), UiIcon.Trophy, "Your Recap",
			    Color.Style.Text.Yours, true))
		{
			recap.ShowPast(_view.Own);
			return;
		}

		if (UiWidgets.ActionButton(gui, UiWidgets.Column(gui, row, 1, _buttons), UiIcon.Eye,
			    $"Recap of {_view.Rival.PlayerName}", Color.Style.Status.Overtime, true))
		{
			recap.ShowPast(_view.Rival);
			return;
		}

		if (!UiWidgets.ActionButton(gui, UiWidgets.Column(gui, row, 2, _buttons), UiIcon.Exit, "Leave Duel",
			    Color.Style.Status.Bad, true))
		{
			return;
		}

		Hide();
	}
}
