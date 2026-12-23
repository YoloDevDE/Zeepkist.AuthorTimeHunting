using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>The labeled input rows of the ATH menus: checkboxes, number fields and text fields.</summary>
public static class UiFields
{
	public static void Toggle(ImGui gui, string label, ConfigEntry<bool> entry)
	{
		bool value = Toggle(gui, label, entry.Value);

		if (value == entry.Value)
		{
			return;
		}

		entry.Value = value;
	}

	/// <summary>A checkbox. With the controller, A flips it.</summary>
	public static bool Toggle(ImGui gui, string label, bool value)
	{
		ImRect row = UiMetrics.Row(gui, 1.1f);
		uint id = gui.GetNextControlId();

		UiFocus.Register(id, row);
		gui.Checkbox(ref value, label.AsSpan(), row);
		UiSounds.Add(gui.LastControl);

		return UiFocus.Accepted(id) ? !value : value;
	}

	public static void Text(ImGui gui, string label, ConfigEntry<string> entry)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);

		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);

		string value = entry.Value;

		if (gui.TextEdit(ref value, valueRect, false))
		{
			entry.Value = value;
		}
	}

	public static void Number(ImGui gui, string label, ConfigEntry<int> entry, int step, int min, int max)
	{
		int value = Number(gui, label, entry.Value, step, min, max);

		if (value == entry.Value)
		{
			return;
		}

		entry.Value = value;
	}

	public static int Number(ImGui gui, string label, int value, int step, int min, int max)
	{
		return Number(gui, label, value, step, min, max, "");
	}

	/// <summary>
	///     A label, a narrow number field and a hint after it. With the controller, left and right step the number.
	/// </summary>
	public static int Number(ImGui gui, string label, int value, int step, int min, int max, string hint)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		ImRect fieldRect = valueRect.TakeLeft(Mathf.Min(valueRect.W, row.H * 3.5f), gui.Style.Layout.InnerSpacing,
			out ImRect hintRect);
		uint id = gui.GetNextControlId();

		UiFocus.Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		ImNumericEdit.NumericEdit(gui, id, ref value, fieldRect, "0".AsSpan(), step, min, max);
		UiText.Left(gui, hint, Color.Style.Text.Muted, hintRect);

		return Mathf.Clamp(value + UiFocus.Nudge(id) * step, min, max);
	}

	/// <summary>
	///     A label and its options side by side, the chosen one filled. With the controller, left and right move the
	///     choice.
	/// </summary>
	public static T Choice<T>(ImGui gui, string label, T value, IReadOnlyList<T> options, Func<T, string> name)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		uint id = gui.GetNextControlId();
		int chosen = Math.Max(0, options.ToList().IndexOf(value));

		UiFocus.Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);

		int picked = Mathf.Clamp(chosen + UiFocus.Nudge(id), 0, options.Count - 1);

		for (int index = 0; index < options.Count; index++)
		{
			ImRect option = UiWidgets.Column(gui, valueRect, index, options.Count);

			picked = Option(gui, option, name(options[index]), index == chosen) ? index : picked;
		}

		return options[picked];
	}

	/// <summary>
	///     A number field that only takes the given steps, lowest first. Arrows and the controller move it to the next
	///     step; a typed number goes on to the next step in the direction it moved.
	/// </summary>
	public static int Steps(ImGui gui, string label, int value, IReadOnlyList<int> steps)
	{
		return Steps(gui, label, value, steps, "");
	}

	/// <summary>The same, with a hint after the field.</summary>
	public static int Steps(ImGui gui, string label, int value, IReadOnlyList<int> steps, string hint)
	{
		int typed = Number(gui, label, value, 1, steps[0], steps[steps.Count - 1], hint);

		if (typed > value)
		{
			return steps.First(step => step >= typed);
		}

		if (typed < value)
		{
			return steps.Last(step => step <= typed);
		}

		return value;
	}

	/// <summary>One option of a <see cref="Choice{T}" />: a plain button, filled with the accent while chosen.</summary>
	private static bool Option(ImGui gui, ImRect rect, string label, bool chosen)
	{
		uint id = gui.GetNextControlId();

		UiSounds.Add(id);

		if (!chosen)
		{
			return gui.Button(id, label.AsSpan(), rect);
		}

		ImStyleButton previous = gui.Style.Button;
		Color32 accent = Color.Style.Action.Skip;

		gui.Style.Button.Normal.BackColor = accent;
		gui.Style.Button.Hovered.BackColor = accent;
		gui.Style.Button.Pressed.BackColor = accent;
		gui.Style.Button.Normal.FrontColor = Color.Style.Surface.White;
		gui.Style.Button.Hovered.FrontColor = Color.Style.Surface.White;
		gui.Style.Button.Pressed.FrontColor = Color.Style.Surface.White;

		try
		{
			return gui.Button(id, label.AsSpan(), rect);
		}
		finally
		{
			gui.Style.Button = previous;
		}
	}
}
