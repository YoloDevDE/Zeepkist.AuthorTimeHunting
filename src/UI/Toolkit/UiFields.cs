using System;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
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

		return UiFocus.Accepted(id) ? !value : value;
	}

	public static void Url(ImGui gui, string label, ConfigEntry<string> entry)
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

	/// <summary>A label and a number field. With the controller, left and right step the number.</summary>
	public static int Number(ImGui gui, string label, int value, int step, int min, int max)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		uint id = gui.GetNextControlId();

		UiFocus.Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		ImNumericEdit.NumericEdit(gui, ref value, valueRect, "0".AsSpan(), step, min, max);

		return Mathf.Clamp(value + UiFocus.Nudge(id) * step, min, max);
	}
}
