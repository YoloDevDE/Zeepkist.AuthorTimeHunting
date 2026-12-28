using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>The ATH Menu's page for Casual's playlist: the saved playlists, ten at a time, the picked one marked.</summary>
public class PlaylistPicker
{
	private const int _perPage = 10;

	/// <summary>How tall a playlist's tile is, in rows.</summary>
	private const float _rowSize = 1.3f;

	/// <summary>How much of a tile the level count takes, at its right end.</summary>
	private const float _countShare = 0.25f;

	private const int _pagerColumns = 3;

	private int _page;

	private List<PlaylistSaveJSON> _playlists;

	/// <summary>Reads the folder again, so a playlist saved since the last look shows up, and turns to the picked one.</summary>
	public void Open()
	{
		_playlists = PlaylistLibrary.Load();
		_page = Math.Max(0, _playlists.FindIndex(IsPicked)) / _perPage;
	}

	/// <summary>The playlist picked last, while its file is still there with levels the server can play.</summary>
	public PlaylistSaveJSON Picked()
	{
		_playlists ??= PlaylistLibrary.Load();

		return _playlists.FirstOrDefault(IsPicked);
	}

	/// <returns>True once a playlist was picked, which is all the page is for.</returns>
	public bool Draw(ImGui gui)
	{
		if (_playlists.Count == 0)
		{
			UiText.Paragraph(gui, "No saved playlist has a workshop level. Make one in the game's playlist menu, "
			                      + "then come back.", Color.Style.Text.Muted);

			return false;
		}

		bool picked = DrawRows(gui);

		DrawPager(gui);

		return picked;
	}

	private static bool IsPicked(PlaylistSaveJSON playlist)
	{
		return playlist.name == Plugin.Instance.MyConfig.CasualPlaylist.Value;
	}

	private bool DrawRows(ImGui gui)
	{
		foreach (PlaylistSaveJSON playlist in _playlists.Skip(_page * _perPage).Take(_perPage))
		{
			if (!DrawRow(gui, playlist))
			{
				continue;
			}

			Plugin.Instance.MyConfig.CasualPlaylist.Value = playlist.name;

			return true;
		}

		return false;
	}

	/// <summary>The playlist's name and how many levels it has, the picked one in the hunt's color.</summary>
	private static bool DrawRow(ImGui gui, PlaylistSaveJSON playlist)
	{
		ImRect tile = UiMetrics.Row(gui, _rowSize);
		bool picked = IsPicked(playlist);

		gui.Canvas.Rect(tile, picked ? Color.Style.Surface.TileHovered : Color.Style.Surface.Tile, tile.H * 0.2f);

		bool clicked = UiWidgets.Clickable(gui, tile);
		float pad = gui.Style.Layout.Spacing * 1.5f;
		ImRect row = new(tile.X + pad, tile.Y, tile.W - pad * 2f, tile.H);
		ImRect name = row.TakeLeft(row.W * (1f - _countShare), out ImRect count);

		UiText.Left(gui, playlist.name, picked ? Color.Zeepkist.Medal.AuthorText : Color.Style.Text.Default, name);
		UiText.Right(gui, $"{playlist.levels.Count} {UiNumbers.Noun(playlist.levels.Count, "level")}", Color.Style.Text.Muted,
			count,
			gui.Style.Layout.TextSize);

		return clicked;
	}

	/// <summary>Previous and Next with the page between them, only when there is more than one page.</summary>
	private void DrawPager(ImGui gui)
	{
		int pages = (_playlists.Count + _perPage - 1) / _perPage;

		if (pages <= 1)
		{
			return;
		}

		gui.AddSpacing();

		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, _pagerColumns), UiIcon.Back, "Previous",
			    Color.Style.Action.Restart, _page > 0))
		{
			_page--;
		}

		UiText.Centre(gui, $"Page {_page + 1} of {pages}", Color.Style.Text.Muted,
			UiWidgets.Column(gui, row, 1, _pagerColumns), gui.Style.Layout.TextSize);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 2, _pagerColumns), UiIcon.Skip, "Next",
			    Color.Style.Action.Restart, _page < pages - 1))
		{
			_page++;
		}
	}
}
