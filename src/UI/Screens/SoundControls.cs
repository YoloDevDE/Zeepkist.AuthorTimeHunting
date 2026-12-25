using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Sound part of the settings: every sound under its own name, with a button that plays it, a box that turns
///     it on and its volume. Moving a volume plays the sound at the new volume, so it is heard what it is for.
/// </summary>
public static class SoundControls
{
	/// <summary>How often moving a slider plays its sound at most, so a drag does not pile the sounds up.</summary>
	private const float _previewGapSeconds = 0.25f;

	/// <summary>The sound the master volume plays while it moves.</summary>
	private const AthSound _masterSample = AthSound.AuthorCollected;

	private const float _nameRows = 1.2f;

	/// <summary>How wide the Play button is, in rows.</summary>
	private const float _playRows = 4f;

	private static float _nextPreview;

	/// <summary>All sounds on or off and the master volume, then every sound in its group.</summary>
	public static void Draw(ImGui gui, PluginConfig config)
	{
		UiFields.Toggle(gui, "Enable All Sounds", config.Sounds);

		if (UiFields.Slider(gui, "Master Volume", config.SoundVolume, 5, 0, 100, "%"))
		{
			Preview(_masterSample, true);
		}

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

		gui.AddSpacing();
		UiText.Left(gui, category, Color.Style.Text.Section, UiMetrics.Row(gui, 0.9f));

		return category;
	}

	/// <summary>
	///     A line, the sound's name with Play after it - where the sliders start, or past a longer name - then Enable
	///     Sound and Volume under it.
	/// </summary>
	private static void DrawSound(ImGui gui, SoundSetting setting)
	{
		gui.AddSpacing();

		float size = gui.Style.Layout.TextSize * 1.1f;
		ImRect title = UiMetrics.Row(gui, _nameRows);
		float nameEnd = title.X + UiText.Width(gui, setting.Name, size) + gui.Style.Layout.InnerSpacing * 2f;
		float playLeft = Mathf.Max(nameEnd, title.X + UiMetrics.LabelWidth(title.W));
		ImRect play = new(playLeft, title.Y, Mathf.Min(title.Right - playLeft, gui.GetRowHeight() * _playRows),
			title.H);

		UiText.Draw(gui, setting.Name, Color.Style.Text.Strong, title, size, 0f);
		gui.Canvas.Rect(new ImRect(title.X, title.Top - 1f, title.W, 1f), Color.Style.Surface.Outline);
		UiFields.Describe(gui, title, setting.Name, setting.Description);

		if (UiWidgets.IconButton(gui, play, UiIcon.Play, "Play", Color.Style.Action.Resume))
		{
			Preview(setting.Sound, false);
		}

		UiFields.Toggle(gui, "Enable Sound", setting.Enabled);

		if (!UiFields.Slider(gui, "Volume", setting.Volume, 5, 0, 100, "%"))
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
