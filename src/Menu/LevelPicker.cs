using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.Level;

namespace AuthorTimeHunting.Menu;

/// <summary>Single levels for a playlist hunt: a search by name, the level on screen, and the ones added so far.</summary>
public class LevelPicker
{
	private const int _perPage = 10;

	/// <summary>How long the typing has to rest before the search goes out, and how many letters it takes.</summary>
	private const float _restSeconds = 0.5f;

	private const int _fewestLetters = 2;

	private readonly UiPager _pager = new(_perPage);

	/// <summary>What the last search found, or null when GTR did not answer.</summary>
	private List<LevelItem> _found = [];

	/// <summary>The name searched last.</summary>
	private string _searched = "";

	private bool _searching;

	private string _typed = "";

	private float _typedAt;

	private static PlaylistPicks Picks => Plugin.Instance.Services.PlaylistPicks;

	public void Draw(ImGui gui)
	{
		DrawSearch(gui);
		DrawFound(gui);
		DrawCurrent(gui);
		DrawAdded(gui);
	}

	/// <summary>The level on screen, if the server can play it.</summary>
	private static void DrawCurrent(ImGui gui)
	{
		LevelScriptableObject level = LevelApi.CurrentLevel;

		if (level == null || !AdventureLevels.IsPlayable(level.UID, level.WorkshopID))
		{
			return;
		}

		Heading(gui, "THE LEVEL YOU ARE ON");
		DrawLevel(
			gui,
			new ZeeplistLevel
			{
				UID = level.UID, WorkshopID = level.WorkshopID.ToString(), Name = level.Name, Author = level.Author,
			},
			level.Author
		);
	}

	/// <summary>A level. A click adds it or takes it out again.</summary>
	private static void DrawLevel(ImGui gui, ZeeplistLevel level, string note)
	{
		if (!PickRow.Draw(gui, level.Name, note, Picks.Has(level.UID)))
		{
			return;
		}

		Picks.Toggle(level);
	}

	private static ZeeplistLevel Entry(LevelItem level)
	{
		return new ZeeplistLevel
		{
			UID = level.FileUid, WorkshopID = level.WorkshopId.ToString(), Name = level.Name, Author = level.FileAuthor,
		};
	}

	private static void Heading(ImGui gui, string title)
	{
		gui.AddSpacing(UiMetrics.Gap(gui) * 2f);
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 1f), title);
	}

	private void DrawAdded(ImGui gui)
	{
		if (Picks.Levels.Count == 0)
		{
			return;
		}

		Heading(gui, $"ADDED   {UiNumbers.Text(Picks.Levels.Count)}");

		foreach (ZeeplistLevel level in Picks.Levels.Skip(_pager.First).Take(_perPage).ToList())
		{
			DrawLevel(gui, level, level.Author);
		}

		_pager.Draw(gui, Picks.Levels.Count);
	}

	private void DrawFound(ImGui gui)
	{
		string note = Note();

		if (note != null)
		{
			UiText.Paragraph(gui, note, Color.Style.Text.Muted);
			return;
		}

		foreach (LevelItem level in _found.ToList())
		{
			DrawLevel(gui, Entry(level), $"{level.FileAuthor}, {TimeFormatter.FormatTime(level.ValidationTimeAuthor)}");
		}
	}

	private void DrawSearch(ImGui gui)
	{
		ImRect field = UiMetrics.ButtonRow(gui);

		if (gui.TextEdit(ref _typed, field, false))
		{
			_typedAt = Time.unscaledTime;
		}

		if (_typed.Length == 0)
		{
			UiText.Centre(gui, "Search a level by its name", Color.Style.Text.Muted, field, gui.Style.Layout.TextSize);
		}

		if (_typed.Trim() == _searched || Time.unscaledTime - _typedAt < _restSeconds)
		{
			return;
		}

		Search(_typed.Trim());
	}

	/// <summary>What stands in place of the levels found, or null when there are some.</summary>
	private string Note()
	{
		if (_searching)
		{
			return "Searching...";
		}

		if (_found == null)
		{
			return "GTR does not answer. Try again in a few minutes.";
		}

		if (_found.Count > 0)
		{
			return null;
		}

		return _searched.Length < _fewestLetters ?
			"Click a level to add it, click it again to take it out." :
			"No level has that name.";
	}

	private async void Search(string name)
	{
		_searched = name;
		_found = [];
		_searching = name.Length >= _fewestLetters;

		if (!_searching)
		{
			return;
		}

		List<LevelItem> found = await Plugin.Instance.Services.GraphQL.SearchLevelsAsync(name);

		if (_searched != name)
		{
			return;
		}

		_found = found;
		_searching = false;
	}
}
