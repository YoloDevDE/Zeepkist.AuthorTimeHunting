using AuthorTimeHunting.Community;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     The recap's page about the whole lobby after a multiplayer hunt: what it came to, everyone in order with what they
///     stood out with, and every level with who took it first.
/// </summary>
public class LobbyRecapPage(MedalArt medals)
{
	/// <summary>How tall a line is, in heights of the text.</summary>
	private const float _lineHeight = 1.8f;

	private const float _headlineSize = 1.3f;

	private const float _headerLines = 2.8f;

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

	private readonly UiRowList _levels = new();

	private readonly UiRowList _players = new();

	private LobbyRecapView _view;

	public void Draw(ImGui gui, ImRect page, LobbyRecapView view)
	{
		float line = gui.Style.Layout.TextSize * _lineHeight;
		float height = page.H - line * _headerLines;
		float gap = UiMetrics.Margin(gui) * 2f;
		ImRect players = new(page.X, page.Y, (page.W - gap) * _playersShare, height);
		ImRect levels = new(players.Right + gap, page.Y, page.W - players.W - gap, height);

		_view = view;
		DrawHeader(gui, new UiColumn(page, line));
		DrawPlayers(gui, players, line);
		DrawLevels(gui, levels, line);
	}

	/// <summary>The panel, and the room in it.</summary>
	private static ImRect Card(ImGui gui, ImRect card, float line)
	{
		gui.Canvas.Rect(card, Color.Style.Surface.Panel, line * 0.3f);

		return card.WithPadding(line * _padLines);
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

	private static Color32 CountColour(LobbyCount kind)
	{
		return kind == LobbyCount.Points ? Color.Zeepkist.Medal.Gold : Color.Style.Text.Default;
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
		UiText.Draw(gui, level.Level.Name, Color.Style.Text.LevelName, name, size, 0f);
		UiText.Right(gui, taken, colour, first, size);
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

		UiText.Draw(gui, player.Name, UiTheme.Readable(player.NameColour), name, size, 0f);

		foreach (LobbyTitle title in player.Titles)
		{
			UiIcons.Draw(gui, new ImRect(x, cell.Center.y - icon * 0.5f, icon, icon), title.Icon, title.Colour);
			x += icon + gap;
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

	/// <summary>A count in the color of the title it can earn, muted at 0. The medals stand beside the hunt's medal.</summary>
	private void DrawCount(ImGui gui, ImRect cell, LobbyCount kind, int count, float size)
	{
		Color32 colour = count == 0 ? Color.Style.Text.Muted : CountColour(kind);

		if (kind != LobbyCount.Medals)
		{
			UiText.Centre(gui, UiNumbers.Text(count), colour, cell, size);
			return;
		}

		float icon = cell.H * 0.6f;
		float width = icon * 1.2f + UiText.Width(gui, UiNumbers.Text(count), size);
		float x = cell.Center.x - width * 0.5f;

		UiWidgets.Medal(
			gui,
			new ImRect(x, cell.Center.y - icon * 0.5f, icon, icon),
			medals.Of(_view.Goal),
			MedalColours.Of(_view.Goal)
		);
		UiText.Draw(
			gui,
			UiNumbers.Text(count),
			colour,
			new ImRect(x + icon * 1.2f, cell.Y, cell.Right - x - icon * 1.2f, cell.H),
			size,
			0f
		);
	}

	private void DrawHeader(ImGui gui, UiColumn header)
	{
		float text = gui.Style.Layout.TextSize;

		UiText.Centre(gui, _view.Headline, Color.Style.Text.Strong, header.Row(_headlineSize), text * _headlineSize);
		UiText.Centre(gui, _view.Ending, Color.Style.Text.Muted, header.Row(0.9f), text * 0.9f);
	}

	private void DrawLevels(ImGui gui, ImRect card, float line)
	{
		ImRect inner = Card(gui, card, line);
		ImRect head = new(inner.X, inner.Top - line * _headLines, inner.W, line * _headLines);
		float size = gui.Style.Layout.TextSize * _headText;

		UiText.Draw(gui, "LEVELS", Color.Style.Text.Section, head, size, 0f);
		UiText.Right(gui, "TAKEN FIRST BY", Color.Style.Text.Muted, head, size);
		_levels.Draw(
			gui,
			new ImRect(inner.X, inner.Y, inner.W, head.Y - inner.Y),
			_view.Levels.Count,
			line * _leastLines,
			line * _levelLines,
			(row, index) => DrawLevel(gui, row, _view.Levels[index])
		);
	}

	private void DrawPlayer(ImGui gui, ImRect row, LobbyStanding player)
	{
		ImRect tile = new(row.X, row.Y + row.H * 0.05f, row.W, row.H * 0.9f);
		ImRect[] columns = Columns(tile, _view.Counts.Count);
		float size = Mathf.Min(gui.Style.Layout.TextSize, row.H * _rowText);

		gui.Canvas.Rect(tile, player.IsLocal ? Color.Style.Surface.TileHovered : Color.Style.Surface.Tile, tile.H * 0.15f);
		DrawTeam(gui, tile, player.Team);
		UiText.Centre(gui, UiNumbers.Text(player.Place), MedalColours.OfPlace(player.Place), columns[0], size);
		DrawName(gui, columns[1], player, size);

		for (int i = 0; i < _view.Counts.Count; i++)
		{
			DrawCount(gui, columns[i + 2], _view.Counts[i], player.CountOf(_view.Counts[i]), size);
		}
	}

	private void DrawPlayers(ImGui gui, ImRect card, float line)
	{
		ImRect inner = Card(gui, card, line);
		ImRect head = new(inner.X, inner.Top - line * _headLines, inner.W, line * _headLines);
		float size = gui.Style.Layout.TextSize * _headText;
		ImRect[] columns = Columns(head, _view.Counts.Count);

		UiText.Draw(gui, "LOBBY", Color.Style.Text.Section, columns[1], size, 0f);

		for (int i = 0; i < _view.Counts.Count; i++)
		{
			UiText.Centre(gui, _view.Counts[i].ToString().ToUpperInvariant(), Color.Style.Text.Muted, columns[i + 2], size);
		}

		_players.Draw(
			gui,
			new ImRect(inner.X, inner.Y, inner.W, head.Y - inner.Y),
			_view.Players.Count,
			line * _leastLines,
			line * _playerLines,
			(row, index) => DrawPlayer(gui, row, _view.Players[index])
		);
	}
}
