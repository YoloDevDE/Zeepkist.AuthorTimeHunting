using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Sound;

/// <summary>
///     The Sound part of the settings: a row for every sound with its switch, its volume and a button that plays it. Moving a
///     volume plays the sound at the new volume, so it is heard what it is for.
/// </summary>
public static class SoundControls
{
	/// <summary>How often moving a slider plays its sound at most, so a drag does not pile the sounds up.</summary>
	private const float _previewGapSeconds = 0.25f;

	/// <summary>The silence before a sound starts over while Y is held.</summary>
	private const float _loopGapSeconds = 0.4f;

	/// <summary>The sound the master volume plays while it moves.</summary>
	private const AthSound _masterSample = AthSound.AuthorCollected;

	private const string _sortDescription = "When It Plays follows a hunt from the start lights to the recap. Category puts "
	                                        + "the alarms first, each from A to Z. Press A-Z again to turn it around.";

	private static readonly SoundSort[] _sorts = [SoundSort.Moment, SoundSort.Category, SoundSort.Name];

	private static readonly SnipeHorn[] _horns = [SnipeHorn.Ship, SnipeHorn.War];

	/// <summary>The categories, the most urgent first.</summary>
	private static readonly string[] _categories = ["ALARMING", "WARNING", "INFO", "SUCCESS", "MISC"];

	private static float _nextPreview;

	/// <summary>When the sound may start over while Y is held.</summary>
	private static float _nextLoop;

	private static SoundSort _sort = SoundSort.Moment;

	/// <summary>Whether the names run from Z to A.</summary>
	private static bool _backward;

	/// <summary>The master volume and the order, then every sound in its group, grayed out while the master is off.</summary>
	public static void Draw(ImGui gui, PluginConfig config)
	{
		if (UiFields.SwitchedSlider(gui, "Master Volume", config.Sounds, config.SoundVolume, 5, 0, 100, "%"))
		{
			Preview(_masterSample, true);
		}

		DrawSort(gui);
		UiFields.BeginDisabled(gui, !config.Sounds.Value);

		try
		{
			DrawSounds(gui, config);
		}
		finally
		{
			UiFields.EndDisabled(gui);
		}
	}

	/// <summary>One sound's row outside the Sound settings, grayed out while it cannot play.</summary>
	public static void DrawOne(ImGui gui, SoundSetting setting, bool plays)
	{
		UiFields.BeginDisabled(gui, !plays || !Plugin.Instance.MyConfig.Sounds.Value);

		try
		{
			DrawSound(gui, setting);
		}
		finally
		{
			UiFields.EndDisabled(gui);
		}
	}

	private static void DrawSounds(ImGui gui, PluginConfig config)
	{
		string heading = null;

		foreach (SoundSetting setting in Sorted(config.SoundSettings).ToList())
		{
			heading = DrawHeading(gui, Heading(setting), heading);
			DrawSound(gui, setting);
			DrawHorn(gui, config, setting);
		}
	}

	/// <summary>Under Snipe Start, the horn it blows. Picking the other one plays it.</summary>
	private static void DrawHorn(ImGui gui, PluginConfig config, SoundSetting setting)
	{
		if (setting.Sound != AthSound.SnipeStart)
		{
			return;
		}

		SnipeHorn before = config.SnipeHorn.Value;

		UiFields.Resettable(gui, [config.SnipeHorn],
			() => config.SnipeHorn.Value = UiFields.Choice(gui, "Snipe Start Horn", before, _horns, HornName,
				config.SnipeHorn.Description.Description));

		if (config.SnipeHorn.Value == before)
		{
			return;
		}

		Preview(AthSound.SnipeStart, false);
	}

	private static string HornName(SnipeHorn horn)
	{
		return horn == SnipeHorn.War ? "War Horn" : "Ship Horn";
	}

	/// <summary>The three orders side by side. A press on A-Z while it is picked turns it into Z-A.</summary>
	private static void DrawSort(ImGui gui)
	{
		int pressed = UiFields.Toggles(gui, "Sort by", _sorts, sort => sort == _sort, SortName, _sortDescription);

		if (pressed < 0)
		{
			return;
		}

		_backward = _sort == SoundSort.Name && _sorts[pressed] == SoundSort.Name && !_backward;
		_sort = _sorts[pressed];
	}

	private static string SortName(SoundSort sort)
	{
		return sort switch
		{
			SoundSort.Moment => "When It Plays",
			SoundSort.Category => "Category",
			_ => _backward ? "Z-A" : "A-Z"
		};
	}

	/// <summary>The sounds in the picked order. Inside a category they run from A to Z.</summary>
	private static IEnumerable<SoundSetting> Sorted(IEnumerable<SoundSetting> settings)
	{
		return _sort switch
		{
			SoundSort.Category => settings.OrderBy(setting => Array.IndexOf(_categories, setting.Category))
				.ThenBy(setting => setting.Name),
			SoundSort.Name when _backward => settings.OrderByDescending(setting => setting.Name),
			SoundSort.Name => settings.OrderBy(setting => setting.Name),
			_ => settings
		};
	}

	/// <summary>The group the sound stands in, or null sorted by name, which has none.</summary>
	private static string Heading(SoundSetting setting)
	{
		return _sort switch
		{
			SoundSort.Moment => setting.Moment,
			SoundSort.Category => setting.Category,
			_ => null
		};
	}

	/// <summary>A small heading where a new group of sounds starts. Returns the group drawn now.</summary>
	private static string DrawHeading(ImGui gui, string heading, string previous)
	{
		if (heading == previous)
		{
			return heading;
		}

		UiFields.Group(gui, heading);

		return heading;
	}

	/// <summary>The sound's name, switch and volume, and Play at the right end, which is Y with the controller.</summary>
	private static void DrawSound(ImGui gui, SoundSetting setting)
	{
		float width = gui.GetLayoutWidth();
		float button = UiMetrics.ButtonHeight(gui);
		ImRect cursor = gui.AddLayoutRect(width, 0f);
		bool moved = false;

		UiBlock.Draw(gui, width - button - gui.Style.Layout.InnerSpacing,
			() => moved = UiFields.SwitchedSlider(gui, setting.Name, setting.Enabled, setting.Volume, 5, 0, 100, "%"));

		if (PlayPressed(gui, new ImRect(cursor.X, cursor.Top - button, width, button)))
		{
			Preview(setting.Sound, false);
		}

		if (!moved)
		{
			return;
		}

		Preview(setting.Sound, true);
	}

	/// <summary>Y with the focus on the row while a controller is used, over and over while it is held, else the button at its right end.</summary>
	private static bool PlayPressed(ImGui gui, ImRect row)
	{
		if (!UiFocus.PadInUse)
		{
			return UiWidgets.GlyphButton(gui, new ImRect(row.Right - row.H, row.Y, row.H, row.H), UiIcon.Play,
				Color.Style.Action.Resume, !UiFields.Disabled);
		}

		if (UiFields.Disabled)
		{
			return false;
		}

		// The button's id is still counted, or picking up the controller would move the focus to another row.
		gui.GetNextControlId();

		if (!UiFocus.FocusedIn(row))
		{
			return false;
		}

		UiFocus.Listen(UiHotkey.Y, "Play Sound (Hold to Loop)");

		return UiFocus.PressedY(row) || (UiFocus.HeldY(row) && StartsOver());
	}

	/// <summary>Whether the sound played last is over, and the gap after it too.</summary>
	private static bool StartsOver()
	{
		if (!Plugin.Instance.Services.Sounds.Previewing)
		{
			return Time.unscaledTime >= _nextLoop;
		}

		_nextLoop = Time.unscaledTime + _loopGapSeconds;

		return false;
	}

	/// <summary>Plays the sound, held back while a slider is dragged and the last one has only just played.</summary>
	private static void Preview(AthSound sound, bool dragged)
	{
		if (dragged && Time.unscaledTime < _nextPreview)
		{
			return;
		}

		_nextPreview = Time.unscaledTime + _previewGapSeconds;
		_nextLoop = Time.unscaledTime + _loopGapSeconds;
		Plugin.Instance.Services.Sounds.Preview(sound);
	}
}
