using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     The recap of the whole lobby after a multiplayer hunt: what it came to, everyone in order with what they stood out
///     with, and every level with who took it first. The player's own recap opens from here.
/// </summary>
public class LobbyRecapOverlay(MedalArt medals, RecapOverlay recap) : IZeepGUIDrawer
{
	/// <summary>How tall a line is, in heights of the text.</summary>
	private const float _lineHeight = 1.8f;

	private const float _titleSize = 1.6f;

	private const float _headlineSize = 1.3f;

	private const float _headerLines = 5.2f;

	private const float _headLines = 1.2f;

	private const float _padLines = 0.6f;

	/// <summary>How tall a player's and a level's row may get, and how small many of them make it, in lines.</summary>
	private const float _playerLines = 1.7f;

	private const float _levelLines = 1.7f;

	private const float _leastLines = 1.1f;

	/// <summary>How much of a row its text fills.</summary>
	private const float _rowText = 0.5f;

	private const float _headText = 0.75f;

	/// <summary>How much of the width the players get, the levels the rest.</summary>
	private const float _playersShare = 0.58f;

	/// <summary>The place's column and each count's, as shares of the players' width. The name gets the rest.</summary>
	private const float _placeShare = 0.07f;

	private const float _countShare = 0.12f;

	private const float _pictureAspect = 16f / 9f;

	private const float _buttonRows = 1.5f;

	private const int _buttons = 2;

	private static readonly string _title = UiScreen.Spaced("HUNT OVER");

	private readonly UiRowList _levels = new();

	private readonly UiRowList _players = new();

	private readonly DuelScreen _screen = new("ATH Lobby Recap");

	/// <summary>The player's own report, which Your Recap plays.</summary>
	private RunReportView _own;

	/// <summary>The player's run in the hunt, or null for a made-up lobby.</summary>
	private CommunityRun _run;

	private LobbyRecapView _view;

	public bool Visible => _view != null;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible || Plugin.Instance.Services.Menu.Visible)
		{
			return;
		}

		try
		{
			_screen.Draw(gui, screen => DrawContent(gui, screen));
		}
		catch (Exception e)
		{
			Logger.LogError($"LobbyRecapOverlay: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Hide();
		}
	}

	/// <summary>Shows the lobby, and behind Your Recap <paramref name="own" />. A made-up lobby has no <paramref name="run" />.</summary>
	public void Show(LobbyRecapView view, CommunityRun run, RunReportView own)
	{
		_view = view;
		_run = run;
		_own = own;
		UiFocus.Reset();
	}

	public void Hide()
	{
		_view = null;
		_run = null;
		_own = null;
	}

	private void DrawContent(ImGui gui, ImRect screen)
	{
		float margin = UiMetrics.Margin(gui);
		float line = gui.Style.Layout.TextSize * _lineHeight;
		float width = UiScreen.Wide(screen);
		float left = screen.Center.x - width * 0.5f;
		ImRect buttons = new(left, screen.Y + ButtonHints.Height(gui) + margin, width, gui.GetRowHeight() * _buttonRows);
		float bottom = buttons.Top + margin * 2f;
		float height = screen.Top - line * _headerLines - bottom;
		float gap = margin * 2f;
		ImRect players = new(left, bottom, (width - gap) * _playersShare, height);
		ImRect levels = new(players.Right + gap, bottom, width - players.W - gap, height);

		DrawHeader(gui, new UiColumn(screen, line));
		DrawPlayers(gui, players, line);
		DrawLevels(gui, levels, line);
		ButtonHints.Draw(gui, screen, null, null);
		DrawButtons(gui, buttons);
	}

	private void DrawHeader(ImGui gui, UiColumn header)
	{
		float text = gui.Style.Layout.TextSize;

		header.Space(1f);
		UiText.Centre(gui, _title, Color.Zeepkist.Medal.AuthorText, header.Row(_titleSize), text * _titleSize);
		UiText.Centre(gui, _view.Headline, Color.Style.Text.Strong, header.Row(_headlineSize), text * _headlineSize);
		UiText.Centre(gui, _view.Ending, Color.Style.Text.Muted, header.Row(0.9f), text * 0.9f);
	}

	private void DrawPlayers(ImGui gui, ImRect card, float line)
	{
		ImRect inner = Card(gui, card, line);
		ImRect head = new(inner.X, inner.Top - line * _headLines, inner.W, line * _headLines);
		float size = gui.Style.Layout.TextSize * _headText;
		string[] titles = CountTitles();
		ImRect[] columns = Columns(head, titles.Length);

		UiText.Draw(gui, "LOBBY", Color.Style.Text.Section, columns[1], size, 0f);

		for (int i = 0; i < titles.Length; i++)
		{
			UiText.Centre(gui, titles[i], Color.Style.Text.Muted, columns[i + 2], UiText.Fit(gui, titles[i], size,
				columns[i + 2].W));
		}

		_players.Draw(gui, new ImRect(inner.X, inner.Y, inner.W, head.Y - inner.Y), _view.Players.Count, line * _leastLines,
			line * _playerLines, (row, index) => DrawPlayer(gui, row, _view.Players[index]));
	}

	/// <summary>The counts' columns: the points where they decide, and the firsts and snipes only when they are known.</summary>
	private string[] CountTitles()
	{
		List<string> titles = ["MEDALS"];

		if (_view.ScoresPoints)
		{
			titles.Insert(0, "POINTS");
		}

		if (_view.KnowsFirsts)
		{
			titles.Add("FIRSTS");
		}

		if (_view.ShowsSnipes)
		{
			titles.Add("SNIPES");
		}

		titles.Add("FINISHES");

		return titles.ToArray();
	}

	private static int CountOf(LobbyStanding player, string title)
	{
		return title switch
		{
			"POINTS" => player.Points,
			"FIRSTS" => player.Firsts,
			"SNIPES" => player.Snipes,
			"FINISHES" => player.Finishes,
			_ => player.Medals
		};
	}

	/// <summary>The place, the name, and the counts at the right.</summary>
	private static ImRect[] Columns(ImRect row, int counts)
	{
		float place = row.W * _placeShare;
		float count = row.W * _countShare;
		float name = row.W - place - count * counts;
		ImRect[] columns = new ImRect[counts + 2];

		columns[0] = new ImRect(row.X, row.Y, place, row.H);
		columns[1] = new ImRect(row.X + place, row.Y, name, row.H);

		for (int i = 0; i < counts; i++)
		{
			columns[i + 2] = new ImRect(columns[1].Right + count * i, row.Y, count, row.H);
		}

		return columns;
	}

	private void DrawPlayer(ImGui gui, ImRect row, LobbyStanding player)
	{
		string[] titles = CountTitles();
		ImRect tile = new(row.X, row.Y + row.H * 0.05f, row.W, row.H * 0.9f);
		ImRect[] columns = Columns(tile, titles.Length);
		float size = Mathf.Min(gui.Style.Layout.TextSize, row.H * _rowText);

		gui.Canvas.Rect(tile, player.IsLocal ? Color.Style.Surface.TileHovered : Color.Style.Surface.Tile, tile.H * 0.15f);
		DrawTeam(gui, tile, player.Team);
		UiText.Centre(gui, UiNumbers.Text(player.Place), PlaceColour(player.Place), columns[0], size);
		DrawName(gui, columns[1], player, size);

		for (int i = 0; i < titles.Length; i++)
		{
			DrawCount(gui, columns[i + 2], titles[i], CountOf(player, titles[i]), size);
		}
	}

	/// <summary>A stripe in the team's color along the row's left edge.</summary>
	private static void DrawTeam(ImGui gui, ImRect tile, int team)
	{
		if (team == 0)
		{
			return;
		}

		gui.Canvas.Rect(new ImRect(tile.X, tile.Y, tile.H * 0.12f, tile.H), TeamColors.Of(team), tile.H * 0.06f);
	}

	/// <summary>The name in the player's chat color, and behind it a symbol for every title.</summary>
	private static void DrawName(ImGui gui, ImRect cell, LobbyStanding player, float size)
	{
		float icon = cell.H * 0.6f;
		float gap = icon * 0.35f;
		float icons = player.Titles.Count * (icon + gap);
		float width = Mathf.Min(UiText.Width(gui, player.Name, size), cell.W - icons - gap);
		ImRect name = new(cell.X, cell.Y, width, cell.H);
		float x = name.Right + gap * 1.5f;

		UiText.Draw(gui, player.Name, UiTheme.Readable(player.NameColour), name, UiText.Fit(gui, player.Name, size, width), 0f);

		foreach (LobbyTitle title in player.Titles)
		{
			UiIcons.Draw(gui, new ImRect(x, cell.Center.y - icon * 0.5f, icon, icon), title.Icon, title.Colour);
			x += icon + gap;
		}
	}

	/// <summary>A count in the color of the title it can earn, muted at 0. The medals stand beside the hunt's medal.</summary>
	private void DrawCount(ImGui gui, ImRect cell, string title, int count, float size)
	{
		Color32 colour = count == 0 ? Color.Style.Text.Muted : CountColour(title);

		if (title != "MEDALS")
		{
			UiText.Centre(gui, UiNumbers.Text(count), colour, cell, size);
			return;
		}

		float icon = cell.H * 0.6f;
		float width = icon * 1.2f + UiText.Width(gui, UiNumbers.Text(count), size);
		float x = cell.Center.x - width * 0.5f;

		UiWidgets.Medal(gui, new ImRect(x, cell.Center.y - icon * 0.5f, icon, icon), medals.Of(_view.Goal),
			MedalColours.Of(_view.Goal));
		UiText.Draw(gui, UiNumbers.Text(count), colour, new ImRect(x + icon * 1.2f, cell.Y, cell.Right - x - icon * 1.2f,
			cell.H), size, 0f);
	}

	private static Color32 CountColour(string title)
	{
		return title == "POINTS" ? Color.Zeepkist.Medal.Gold : Color.Style.Text.Default;
	}

	private static Color32 PlaceColour(int place)
	{
		return place switch
		{
			1 => Color.Zeepkist.Medal.Gold,
			2 => Color.Zeepkist.Medal.Silver,
			3 => Color.Zeepkist.Medal.Bronze,
			_ => Color.Style.Text.Muted
		};
	}

	private void DrawLevels(ImGui gui, ImRect card, float line)
	{
		ImRect inner = Card(gui, card, line);
		ImRect head = new(inner.X, inner.Top - line * _headLines, inner.W, line * _headLines);
		float size = gui.Style.Layout.TextSize * _headText;

		UiText.Draw(gui, "LEVELS", Color.Style.Text.Section, head, size, 0f);
		UiText.Right(gui, "TAKEN FIRST BY", Color.Style.Text.Muted, head, size);
		_levels.Draw(gui, new ImRect(inner.X, inner.Y, inner.W, head.Y - inner.Y), _view.Levels.Count, line * _leastLines,
			line * _levelLines, (row, index) => DrawLevel(gui, row, _view.Levels[index]));
	}

	/// <summary>The level's picture and name, and at the right who took it first, or how the lobby left it.</summary>
	private static void DrawLevel(ImGui gui, ImRect row, LobbyRecapLevel level)
	{
		float size = Mathf.Min(gui.Style.Layout.TextSize, row.H * _rowText);
		float height = row.H * 0.84f;
		ImRect picture = new(row.X, row.Center.y - height * 0.5f, height * _pictureAspect, height);
		ImRect words = new(picture.Right + height * 0.3f, row.Y, row.Right - picture.Right - height * 0.3f, row.H);
		ImRect name = words.TakeLeft(words.W * 0.6f, height * 0.3f, out ImRect first);
		string taken = level.First?.Name ?? (level.Level.IsBroken ? level.Level.Status : "Nobody");
		Color32 colour = level.First == null ? Color.Style.Text.Muted : UiTheme.Readable(level.First.NameColour);

		UiThumbnail.Draw(gui, picture, level.Level.Uid, height * 0.12f);
		UiText.Draw(gui, level.Level.Name, Color.Style.Text.LevelName, name, UiText.Fit(gui, level.Level.Name, size, name.W), 0f);
		UiText.Right(gui, taken, colour, first, UiText.Fit(gui, taken, size, first.W));
	}

	/// <summary>The panel, and the room in it.</summary>
	private static ImRect Card(ImGui gui, ImRect card, float line)
	{
		gui.Canvas.Rect(card, Color.Style.Surface.Panel, line * 0.3f);

		return card.WithPadding(line * _padLines);
	}

	/// <summary>Your Recap, and the way out, which for the host also ends the hunt.</summary>
	private void DrawButtons(ImGui gui, ImRect row)
	{
		float width = row.W * 0.5f;
		ImRect middle = new(row.Center.x - width * 0.5f, row.Y, width, row.H);
		bool stops = _run?.Hunt != null;

		if (UiWidgets.ActionButton(gui, UiWidgets.Column(gui, middle, 0, _buttons), UiIcon.Trophy, "Your Recap",
			    Color.Style.Status.Positive, true))
		{
			OpenOwn();
			return;
		}

		if (!UiWidgets.ActionButton(gui, UiWidgets.Column(gui, middle, 1, _buttons), stops ? UiIcon.Stop : UiIcon.Exit,
			    stops ? "Close and Stop ATH" : "Close", Color.Style.Text.Strong, true))
		{
			return;
		}

		Hide();

		if (!stops)
		{
			return;
		}

		AthRequests.Stop();
	}

	private void OpenOwn()
	{
		CommunityRun run = _run;
		RunReportView own = _own;

		Hide();
		recap.Show(run, own, true);
	}
}
