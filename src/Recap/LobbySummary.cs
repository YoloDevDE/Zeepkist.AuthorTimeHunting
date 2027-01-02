using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     The Level Summary in multiplayer: the level with its stamp, then the lobby one row after another, the fastest
///     last and bigger, each medal pressed on like a stamp. Under them the hunt's clock, and small what the player did and what
///     comes
///     next.
/// </summary>
public class LobbySummary
{
	private const float _lineHeight = 1.8f;

	private const float _pictureAspect = 16f / 9f;

	/// <summary>How many players are listed. The player's own row takes the last place when it is not among them.</summary>
	private const int _maxRows = 8;

	/// <summary>How tall each part is and the gaps between them, in lines, from the top down.</summary>
	private const float _titleRows = 1.5f;

	private const float _titleGap = 0.5f;

	private const float _levelRows = 4.2f;

	private const float _levelGap = 0.7f;

	private const float _headerRows = 0.8f;

	private const float _firstRows = 2.1f;

	private const float _playerRows = 1.35f;

	private const float _playerGap = 0.14f;

	private const float _timeGap = 0.4f;

	private const float _timeRows = 2f;

	private const float _footGap = 0.4f;

	private const float _footRows = 2.6f;

	/// <summary>The columns' shares of the width: the place, the time, the finishes and the points. The name gets the rest.</summary>
	private const float _placeShare = 0.05f;

	private const float _timeShare = 0.16f;

	private const float _finishesShare = 0.12f;

	private const float _pointsShare = 0.11f;

	/// <summary>The gap between two columns, and the room inside the tiles, in lines.</summary>
	private const float _columnGap = 0.35f;

	private const float _pad = 0.55f;

	/// <summary>How much bigger the first row's text is, and how small the headings, the badges and the stamp are.</summary>
	private const float _firstSize = 1.3f;

	private const float _headerSize = 0.75f;

	private const float _badgeSize = 0.68f;

	private const float _stampSize = 0.7f;

	private const float _badgeRows = 0.72f;

	private const float _firstTint = 0.35f;

	private const float _badgeTint = 0.24f;

	private const float _radius = 0.18f;

	/// <summary>When the first row comes in, how long all of them take at most, how long one does, and the wait for the winner.</summary>
	private const float _rowsAt = 1.6f;

	private const float _rowsSeconds = 1.6f;

	private const float _rowStep = 0.3f;

	private const float _rowSeconds = 0.25f;

	private const float _winnerPause = 0.4f;

	/// <summary>How long after its row a medal is pressed on, how long that takes, and how much bigger it starts.</summary>
	private const float _pressAfter = 0.2f;

	private const float _pressSeconds = 0.18f;

	private const float _pressGrow = 1.9f;

	/// <summary>When the badges pop up once the winner's medal is on, and how long one takes.</summary>
	private const float _badgesAfter = 0.35f;

	private const float _badgeSeconds = 0.2f;

	private static readonly string _title = UiScreen.Spaced("LEVEL SUMMARY");

	private readonly MedalArt _medals;

	private readonly HudSounds _sounds;

	/// <summary>How many rows have had their sound.</summary>
	private int _heard;

	public LobbySummary(MedalArt medals, HudSounds sounds)
	{
		_medals = medals;
		_sounds = sounds;
	}

	/// <summary>
	///     The whole screen, <paramref name="since" /> seconds after it came up. <paramref name="stamp" /> presses how the
	///     level ended onto its picture, in a text size, and <paramref name="time" /> draws the hunt's clock in its row.
	/// </summary>
	public void Draw(
		ImGui gui,
		LevelSummaryView view,
		NextLevelView next,
		float since,
		Action<ImRect, float> stamp,
		Action<ImRect> time
	)
	{
		List<LobbyRow> rows = Listed(view.Lobby);
		ImRect area = UiScreen.Column(UiScreen.Full(gui));
		float line = Mathf.Min(gui.Style.Layout.TextSize * _lineHeight, area.H / Lines(rows.Count));
		UiColumn body = new(area, line);

		UiText.Centre(gui, _title, Color.Zeepkist.Medal.AuthorText, body.Row(_titleRows), line / _lineHeight * _titleRows);
		body.Space(_titleGap);
		DrawLevel(gui, body.Row(_levelRows), view, line, stamp);
		body.Space(_levelGap);
		DrawHeaders(gui, body.Row(_headerRows), view.Lobby, line);

		for (int i = 0; i < rows.Count; i++)
		{
			DrawPlayer(gui, body.Row(i == 0 ? _firstRows : _playerRows), view.Lobby, rows, i, since, line);
			body.Space(_playerGap);
		}

		body.Space(_timeGap);
		time(body.Row(_timeRows));
		body.Space(_footGap);
		DrawFoot(gui, body.Row(_footRows), view, next, line);
		Sound(rows, since);
	}

	public void Restart()
	{
		_heard = 0;
	}

	/// <summary>The last row comes in first. The fastest waits a moment longer than the others.</summary>
	private static float ArrivesAt(int index, int count)
	{
		float step = Mathf.Min(_rowStep, _rowsSeconds / count);
		float arrives = _rowsAt + (count - 1 - index) * step;

		return index == 0 ? arrives + _winnerPause : arrives;
	}

	/// <summary>The place, the medal, the name with its badges, the best time, the finishes and the points.</summary>
	private static ImRect[] Columns(ImRect row, float line)
	{
		float gap = line * _columnGap;
		float[] widths =
		[
			row.W * _placeShare, line * _playerRows, 0f, row.W * _timeShare, row.W * _finishesShare, row.W * _pointsShare,
		];
		ImRect[] columns = new ImRect[widths.Length];
		float x = row.X + gap;

		widths[2] = row.W - widths.Sum() - gap * (widths.Length + 1);

		for (int i = 0; i < widths.Length; i++)
		{
			columns[i] = new ImRect(x, row.Y, widths[i], row.H);
			x += widths[i] + gap;
		}

		return columns;
	}

	/// <summary>The fastest player's row has the color of their medal, the player's own is lighter.</summary>
	private static void DrawBack(ImGui gui, ImRect row, LobbyRow player, bool first)
	{
		float radius = row.H * _radius;

		gui.Canvas.Rect(row, Color.Style.Surface.Panel, radius);

		if (first && player.Medal != null)
		{
			UiTile.Back(gui, row, MedalColours.Of(player.Medal.Value), _firstTint, radius);
		}

		if (!player.IsLocal)
		{
			return;
		}

		gui.Canvas.Rect(row, Color.Style.Surface.TileHovered, radius);
	}

	private static void DrawBadge(ImGui gui, ImRect rect, LobbyTitle title, float size, float shown)
	{
		int firstVertex = gui.MeshBuffer.VerticesCount;
		float icon = rect.H * 0.6f;
		float inset = rect.H * 0.35f;

		UiTile.Back(gui, rect, title.Colour, _badgeTint, rect.H * 0.5f);
		UiIcons.Draw(gui, new ImRect(rect.X + inset, rect.Center.y - icon * 0.5f, icon, icon), title.Icon, title.Colour);
		UiText.Draw(
			gui,
			title.Text,
			title.Colour,
			new ImRect(rect.X + rect.H * 1.15f, rect.Y, rect.W - rect.H * 1.15f, rect.H),
			size,
			0f
		);
		Fade(gui, firstVertex, shown);
	}

	/// <summary>The player's titles behind their name, as far as they fit.</summary>
	private static void DrawBadges(ImGui gui, ImRect cell, LobbyRow player, float line, float nameSize, float shown)
	{
		if (shown <= 0f)
		{
			return;
		}

		float text = line / _lineHeight;
		float x = cell.X + UiText.Width(gui, player.Name, text * nameSize) + line * _columnGap;

		foreach (LobbyTitle title in player.Titles)
		{
			float height = line * _badgeRows;
			float width = height * 1.55f + UiText.Width(gui, title.Text, text * _badgeSize);

			if (x + width > cell.Right)
			{
				return;
			}

			DrawBadge(
				gui,
				new ImRect(x, cell.Center.y - height * 0.5f, width, height),
				title,
				text * _badgeSize,
				UiMotion.Ease(shown)
			);
			x += width + line * _columnGap * 0.5f;
		}
	}

	private static void DrawColumns(ImGui gui, ImRect row, LobbyLevelView lobby, LobbyRow player, int index, float line)
	{
		ImRect[] columns = Columns(row, line);
		float size = line / _lineHeight * (index == 0 ? _firstSize : 1f);
		bool finished = player.Best > 0f;
		Color32 value = finished ? Color.Style.Text.Default : Color.Style.Text.Muted;

		UiText.Centre(gui, finished ? UiNumbers.Text(index + 1) : "-", PlaceColour(index, finished), columns[0], size);
		UiText.Draw(gui, player.Name, UiTheme.Readable(player.NameColour), columns[2], size, 0f);
		UiText.Right(
			gui,
			finished ? TimeFormatter.FormatTime(player.Best) : "-",
			player.HasTarget ? Color.Style.Status.Positive : value,
			columns[3],
			size
		);
		UiText.Right(gui, player.Finishes > 0 ? UiNumbers.Text(player.Finishes) : "-", value, columns[4], size);

		if (!lobby.ScoresPoints)
		{
			return;
		}

		UiText.Right(
			gui,
			player.Points > 0 ? $"+{player.Points}" : "-",
			player.Points > 0 ? Color.Zeepkist.Medal.Gold : Color.Style.Text.Muted,
			columns[5],
			size
		);
	}

	/// <summary>What the player did on the left, the level up next on the right.</summary>
	private static void DrawFoot(ImGui gui, ImRect row, LevelSummaryView view, NextLevelView next, float line)
	{
		float gap = line * _pad;
		float width = (row.W - gap) * 0.5f;
		ImRect own = new(row.X, row.Y, width, row.H);
		ImRect ahead = new(row.Right - width, row.Y, width, row.H);
		string attempts = view.Attempts + (view.Attempts is "1" or "1 of 1" ? " attempt" : " attempts");
		string delta = view.TargetDelta == null ? "" : $"{view.TargetDeltaLabel} {view.TargetDelta}  -  ";

		gui.Canvas.Rect(own, Color.Style.Surface.Panel, own.H * _radius * 0.5f);
		DrawWords(
			gui,
			new ImRect(own.X + gap, own.Y, own.W - gap * 2f, own.H),
			line,
			"YOU",
			view.Best ?? "never finished",
			Color.Style.Text.Yours,
			delta + attempts,
			Color.Style.Text.Default
		);

		ImRect picture = DrawPictured(gui, ahead, next?.LevelUid);

		DrawWords(
			gui,
			new ImRect(picture.Right + gap, ahead.Y, ahead.Right - picture.Right - gap * 2f, ahead.H),
			line,
			"UP NEXT",
			next?.Name ?? "Picking the next level...",
			Color.Style.Text.LevelName,
			next == null ? "" : $"by {next.Author}",
			Color.Style.Text.AuthorName
		);
	}

	private static void DrawHeaders(ImGui gui, ImRect row, LobbyLevelView lobby, float line)
	{
		ImRect[] columns = Columns(row, line);
		float size = line / _lineHeight * _headerSize;
		Color32 dim = Color.Style.Text.Muted;

		UiText.Draw(gui, "LOBBY", dim, columns[2], size, 0f);
		UiText.Right(gui, "BEST TIME", dim, columns[3], size);
		UiText.Right(gui, "FINISHES", dim, columns[4], size);

		if (!lobby.ScoresPoints)
		{
			return;
		}

		UiText.Right(gui, "POINTS", dim, columns[5], size);
	}

	/// <summary>A tile with a level's picture at its left end. Returns the picture's place.</summary>
	private static ImRect DrawPictured(ImGui gui, ImRect tile, string levelUid)
	{
		float radius = tile.H * _radius * 0.5f;
		ImRect picture = new(tile.X, tile.Y, tile.H * _pictureAspect, tile.H);

		gui.Canvas.Rect(tile, Color.Style.Surface.Panel, radius);
		UiThumbnail.Draw(gui, picture, levelUid, radius);

		return picture;
	}

	/// <summary>A small heading, a big line and a small one under each other.</summary>
	private static void DrawWords(
		ImGui gui,
		ImRect rect,
		float line,
		string heading,
		string big,
		Color32 bigColour,
		string small,
		Color32 smallColour
	)
	{
		float text = line / _lineHeight;
		float height = line * 2.2f;
		UiColumn lines = new(new ImRect(rect.X, rect.Center.y - height * 0.5f, rect.W, height), line);

		UiText.Draw(gui, heading, Color.Style.Text.Muted, lines.Row(0.6f), text * 0.7f, 0f);
		UiText.Draw(gui, big, bigColour, lines.Row(0.9f), text * 1.2f, 0f);
		UiText.Draw(gui, small, smallColour, lines.Row(0.7f), text * 0.8f, 0f);
	}

	private static void Fade(ImGui gui, int firstVertex, float alpha)
	{
		ImMeshBuffer buffer = gui.MeshBuffer;

		if (alpha >= 1f)
		{
			return;
		}

		for (int i = firstVertex; i < buffer.VerticesCount; i++)
		{
			buffer.Vertices[i].Color.a = (byte)(buffer.Vertices[i].Color.a * alpha);
		}
	}

	private static float Lines(int players)
	{
		return _titleRows + _titleGap + _levelRows + _levelGap + _headerRows + _firstRows + _playerGap +
		       (players - 1) * (_playerRows + _playerGap) + _timeGap + _timeRows + _footGap + _footRows;
	}

	/// <summary>The fastest of the lobby, with the player among them.</summary>
	private static List<LobbyRow> Listed(LobbyLevelView lobby)
	{
		List<LobbyRow> rows = lobby.Rows.Take(_maxRows).ToList();
		LobbyRow own = lobby.Rows.FirstOrDefault(row => row.IsLocal);

		if (own == null || rows.Contains(own))
		{
			return rows;
		}

		rows[rows.Count - 1] = own;

		return rows;
	}

	private static Color32 PlaceColour(int index, bool finished)
	{
		if (!finished)
		{
			return Color.Style.Text.Muted;
		}

		return MedalColours.OfPlace(index + 1);
	}

	private static float Progress(float since, float at, float seconds)
	{
		return Mathf.Clamp01((since - at) / seconds);
	}

	/// <summary>The supercoin and "1/3 free skips" at the right end of a line. Nothing in a hunt that never had any.</summary>
	private void DrawFreeSkips(ImGui gui, ImRect row, LevelSummaryView view, float text)
	{
		if (view.FreeSkips == null)
		{
			return;
		}

		int left = view.FreeSkips.Value;
		string words = $"{left}/{view.AllFreeSkips} free skips";
		Color32 colour = left == 0 ? Color.Style.Text.Muted : Color.Style.Skip.Free;
		float icon = row.H * 0.9f;
		float width = UiText.Width(gui, words, text);

		UiText.Right(gui, words, colour, row, text);
		UiWidgets.Medal(
			gui,
			new ImRect(row.Right - width - icon * 1.3f, row.Center.y - icon * 0.5f, icon, icon),
			_medals.FreeSkips(left),
			colour
		);
	}

	/// <summary>The level's picture with the stamp, its name, the free skips left, its target and how many have it.</summary>
	private void DrawLevel(ImGui gui, ImRect tile, LevelSummaryView view, float line, Action<ImRect, float> stamp)
	{
		float text = line / _lineHeight;
		float pad = line * _pad;
		ImRect picture = DrawPictured(gui, tile, view.Uid);
		ImRect words = new(picture.Right + pad, tile.Y + pad, tile.Right - picture.Right - pad * 2f, tile.H - pad * 2f);
		UiColumn lines = new(words, words.H / 3.2f);
		string have = $"{view.Lobby.Medalists} of {view.Lobby.Rows.Count} have it";

		stamp(picture, text * _stampSize);
		UiText.Draw(gui, view.Name, Color.Style.Text.LevelName, lines.Row(1.3f), text * 1.5f, 0f);

		ImRect author = lines.Row(0.9f);

		UiText.Draw(
			gui,
			view.ByAuthor,
			Color.Style.Text.AuthorName,
			new ImRect(author.X, author.Y, author.W * 0.6f, author.H),
			text,
			0f
		);
		DrawFreeSkips(gui, author, view, text);

		ImRect target = lines.Row(1f);

		UiText.Right(gui, have, Color.Style.Text.Default, new ImRect(target.Center.x, target.Y, target.W * 0.5f, target.H), text);
		UiText.Draw(
			gui,
			$"{view.TargetName}  {view.TargetTime}",
			MedalColours.Of(view.Goal),
			new ImRect(target.X, target.Y, target.W * 0.5f, target.H),
			text * 1.1f,
			0f
		);
	}

	/// <summary>The medal of the player's best time, shrinking into its place as it is pressed on.</summary>
	private void DrawMedal(ImGui gui, ImRect cell, LobbyRow player, float pressed)
	{
		if (player.Medal == null || pressed <= 0f)
		{
			return;
		}

		float size = Mathf.Min(cell.H * 0.8f, cell.W) * Mathf.Lerp(_pressGrow, 1f, UiMotion.Ease(pressed));
		ImRect place = new(cell.Center.x - size * 0.5f, cell.Center.y - size * 0.5f, size, size);

		UiWidgets.Medal(gui, place, _medals.Of(player.Medal.Value), MedalColours.Of(player.Medal.Value));
	}

	/// <summary>One player's row, sliding in from the right as it fades in.</summary>
	private void DrawPlayer(ImGui gui, ImRect row, LobbyLevelView lobby, List<LobbyRow> rows, int index, float since, float line)
	{
		float arrives = ArrivesAt(index, rows.Count);
		float arrived = UiMotion.Ease(Progress(since, arrives, _rowSeconds));

		if (arrived <= 0f)
		{
			return;
		}

		LobbyRow player = rows[index];
		ImRect placed = new(row.X + row.W * 0.08f * (1f - arrived), row.Y, row.W, row.H);
		int firstVertex = gui.MeshBuffer.VerticesCount;

		DrawBack(gui, placed, player, index == 0);
		DrawColumns(gui, placed, lobby, player, index, line);
		DrawBadges(
			gui,
			Columns(placed, line)[2],
			player,
			line,
			index == 0 ? _firstSize : 1f,
			Progress(since, ArrivesAt(0, rows.Count) + _pressAfter + _pressSeconds + _badgesAfter, _badgeSeconds)
		);
		Fade(gui, firstVertex, arrived);
		DrawMedal(gui, Columns(placed, line)[1], player, Progress(since, arrives + _pressAfter, _pressSeconds));
	}

	/// <summary>A thud as each medal is pressed on, and a chime for the fastest player's.</summary>
	private void Sound(List<LobbyRow> rows, float since)
	{
		if (_heard >= rows.Count)
		{
			return;
		}

		int index = rows.Count - 1 - _heard;

		if (since < ArrivesAt(index, rows.Count) + _pressAfter + _pressSeconds)
		{
			return;
		}

		_heard++;

		if (rows[index].Medal == null)
		{
			return;
		}

		_sounds.Stamp();

		if (index > 0)
		{
			return;
		}

		_sounds.Chime();
	}
}
