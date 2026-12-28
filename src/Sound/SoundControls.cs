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

	/// <summary>The sound the master volume plays while it moves.</summary>
	private const AthSound _masterSample = AthSound.AuthorCollected;

	private static float _nextPreview;

	/// <summary>The master volume, then every sound in its group, grayed out while the master is off.</summary>
	public static void Draw(ImGui gui, PluginConfig config)
	{
		if (UiFields.SwitchedSlider(gui, "Master Volume", config.Sounds, config.SoundVolume, 5, 0, 100, "%"))
		{
			Preview(_masterSample, true);
		}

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

	private static void DrawSounds(ImGui gui, PluginConfig config)
	{
		string category = null;

		foreach (SoundSetting setting in config.SoundSettings)
		{
			category = DrawCategory(gui, setting.Category, category);
			DrawSound(gui, setting);
		}
	}

	/// <summary>A small heading where a new group of sounds starts. Returns the group drawn now.</summary>
	private static string DrawCategory(ImGui gui, string category, string previous)
	{
		if (category == previous)
		{
			return category;
		}

		UiFields.Group(gui, category);

		return category;
	}

	/// <summary>The sound's name, switch and volume, and Play at the right end.</summary>
	private static void DrawSound(ImGui gui, SoundSetting setting)
	{
		float width = gui.GetLayoutWidth();
		float button = UiMetrics.ButtonHeight(gui);
		ImRect cursor = gui.AddLayoutRect(width, 0f);
		bool moved = false;

		UiBlock.Draw(gui, width - button - gui.Style.Layout.InnerSpacing,
			() => moved = UiFields.SwitchedSlider(gui, setting.Name, setting.Enabled, setting.Volume, 5, 0, 100, "%"));

		if (UiWidgets.GlyphButton(gui, new ImRect(cursor.Right - button, cursor.Top - button, button, button),
			    UiIcon.Play, Color.Style.Action.Resume, !UiFields.Disabled))
		{
			Preview(setting.Sound, false);
		}

		if (!moved)
		{
			return;
		}

		Preview(setting.Sound, true);
	}

	/// <summary>Plays the sound, held back while a slider is dragged and the last one has only just played.</summary>
	private static void Preview(AthSound sound, bool dragged)
	{
		if (dragged && Time.unscaledTime < _nextPreview)
		{
			return;
		}

		_nextPreview = Time.unscaledTime + _previewGapSeconds;
		Plugin.Instance.Services.Sounds.Preview(sound);
	}
}
