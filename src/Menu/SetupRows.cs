using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The rows of Create Gamemode: each marks a rule that differs from the preset, says the preset's value and can put it
///     back.
/// </summary>
public static class SetupRows
{
	/// <summary>How wide the bar at a changed rule is, and how big the preset's value is written under it.</summary>
	public const float MarkWidth = 4f;

	private const float _standardSize = 0.78f;

	/// <summary>The rows Quick Edit has too.</summary>
	public static readonly SharedRuleRows Shared = new(new SetupRowStyle());

	/// <summary>The two answers of a yes or no row, yes first.</summary>
	public static readonly bool[] YesNo = [true, false];

	/// <summary>The rules every reset button of the setup goes back to: those of the preset it starts from.</summary>
	public static RunSettings Preset => Plugin.Instance.Services.Gamemodes.PresetRules;

	/// <summary>
	///     A row that says what the preset has once it is <paramref name="changed" />: a bar at its left, the
	///     <paramref name="standard" /> small in the room under it, so no row moves, and a reset button.
	/// </summary>
	/// <returns>Whether the reset button was pressed.</returns>
	public static bool ChangeableRow(ImGui gui, bool changed, string standard, Action draw)
	{
		float gap = UiMetrics.Gap(gui);
		float top = gui.AddLayoutRect(gui.GetLayoutWidth(), 0f).Top - gap;
		bool reset = RoomyRow(gui, changed, draw);

		if (!changed || UiFields.Disabled)
		{
			return reset;
		}

		ImRect end = gui.AddLayoutRect(gui.GetLayoutWidth(), 0f);
		float bottom = end.Top + gui.Style.Layout.Spacing;
		float label = UiMetrics.LabelWidth(end.W);
		ImRect note = new(end.X + label, end.Top - gap, end.W - label, bottom - end.Top + gap);

		gui.Canvas.Rect(new ImRect(end.X - gap * 0.6f, bottom, MarkWidth, top - bottom), SetupChanges.Accent);
		UiText.Draw(gui, $"Default: {standard}", SetupChanges.Accent, note, gui.Style.Layout.TextSize * _standardSize, 0f);

		return reset;
	}

	/// <summary>Two options side by side or more as a dropdown, with a reset button.</summary>
	public static T Choice<T>(
		ImGui gui,
		string label,
		T value,
		T preset,
		IReadOnlyList<T> options,
		Func<T, string> name,
		string description
	)
	{
		return Choice(gui, label, value, preset, options, name, null, description);
	}

	/// <summary>The same, each option with a picture before its name.</summary>
	public static T Choice<T>(
		ImGui gui,
		string label,
		T value,
		T preset,
		IReadOnlyList<T> options,
		Func<T, string> name,
		Func<T, Texture2D> picture,
		string description
	)
	{
		return Resettable(
			gui,
			value,
			preset,
			name(preset),
			() => UiFields.Choice(gui, label, value, options, name, picture, description)
		);
	}

	/// <summary>
	///     Rows that only count under other rules. While <paramref name="settable" /> is false they are left out, or
	///     with Show Disabled Settings shown gray, on a copy, so the setup stays as it is.
	/// </summary>
	public static void DrawRows(ImGui gui, RunSettings setup, bool settable, Action<RunSettings> rows)
	{
		if (settable)
		{
			rows(setup);
			return;
		}

		if (!Plugin.Instance.MyConfig.ShowDisabledSettings.Value)
		{
			return;
		}

		UiFields.BeginDisabled(gui, true);

		try
		{
			rows(setup.Copy());
		}
		finally
		{
			UiFields.EndDisabled(gui);
		}
	}

	/// <summary>A slider over the steps, whose number can also be typed, with a reset button.</summary>
	public static int Number(
		ImGui gui,
		string label,
		RuleNumber number,
		int value,
		int preset,
		IReadOnlyList<int> steps,
		Func<int, string> name,
		string description
	)
	{
		return Resettable(
			gui,
			value,
			preset,
			name(preset),
			() => UiFields.Steps(gui, label, value, steps, number.Most, name, $"{description} {number.TypeHint}")
		);
	}

	/// <summary>
	///     A row with a button at its right that puts the value back to <paramref name="preset" />, while it differs.
	/// </summary>
	/// <returns>The value after this frame.</returns>
	public static T Resettable<T>(ImGui gui, T value, T preset, string standard, Func<T> draw)
	{
		T drawn = value;
		bool reset = ChangeableRow(gui, !Equals(value, preset), standard, () => drawn = draw());

		return reset ? preset : drawn;
	}

	/// <summary>A row under some room, with a reset button at its right while it is <paramref name="changed" />.</summary>
	public static bool RoomyRow(ImGui gui, bool changed, Action draw)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));

		return UiFields.Resettable(gui, changed, draw);
	}

	/// <summary>A gap, then the section's title, so the section does not run into the one above it.</summary>
	public static void Section(ImGui gui, string title)
	{
		gui.AddSpacing(UiMetrics.Gap(gui) * 2f);
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), title);
	}

	/// <summary>Enabled or Disabled, with a reset button.</summary>
	public static bool Switch(ImGui gui, string label, bool value, bool preset, string description)
	{
		return Resettable(
			gui,
			value,
			preset,
			preset ? "Enabled" : "Disabled",
			() => UiFields.Switch(gui, label, value, description)
		);
	}
}
