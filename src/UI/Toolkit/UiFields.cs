using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.IO.Events;
using Imui.Style;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The labeled input rows of the ATH menus: checkboxes, number fields, sliders and text fields. A row drawn for a
///     config entry, under the pointer or the focus, leaves its label and the entry's description in
///     <see cref="Pointed" />, for the page to show the way the game's mod settings do.
/// </summary>
public static class UiFields
{
	private const string _pressKey = "Press a key";

	/// <summary>Whether each disabled part drawn now is disabled: the rows inside the innermost decide.</summary>
	private static readonly Stack<bool> _disabled = new();

	/// <summary>Every key of the keyboard, without mouse buttons and controllers.</summary>
	private static readonly KeyCode[] _keyboardKeys = Enum.GetValues(typeof(KeyCode)).Cast<KeyCode>()
		.Where(key => key != KeyCode.None && key < KeyCode.Mouse0).ToArray();

	/// <summary>The <see cref="Drag" /> field the held mouse button is moving, or 0.</summary>
	private static uint _dragged;

	/// <summary>Where the pointer was last frame, and how far it has gone since the last step.</summary>
	private static float _dragLast;

	private static float _dragPixels;

	/// <summary>The key field that waits for a key, and the last frame it waited or took one.</summary>
	private static uint _takingKey;

	private static int _keyFrame = -1;

	/// <summary>The described row under the pointer or the focus this frame, or null. The page clears it each frame.</summary>
	public static (string Label, string Description)? Pointed { get; set; }

	/// <summary>
	///     Whether the rows drawn now are grayed out: they show their values but take no input, and the controller
	///     passes over them. Their description still shows.
	/// </summary>
	public static bool Disabled => _disabled.Contains(true);

	/// <summary>Whether a key field waits for a key or just took one, so hotkeys hold still meanwhile.</summary>
	public static bool TakingKey => Time.frameCount - _keyFrame <= 1;

	/// <summary>Grays out the rows up to <see cref="EndDisabled" /> while <paramref name="disabled" />.</summary>
	public static void BeginDisabled(ImGui gui, bool disabled)
	{
		_disabled.Push(disabled);
		gui.BeginReadOnly(Disabled);
	}

	public static void EndDisabled(ImGui gui)
	{
		gui.EndReadOnly();
		_disabled.Pop();
	}

	public static void Toggle(ImGui gui, string label, ConfigEntry<bool> entry)
	{
		bool value = Toggle(gui, label, entry.Value, entry.Description.Description);

		if (value == entry.Value)
		{
			return;
		}

		entry.Value = value;
	}

	/// <summary>A checkbox. With the controller, A flips it.</summary>
	public static bool Toggle(ImGui gui, string label, bool value)
	{
		return Toggle(gui, label, value, null);
	}

	/// <summary>The same, with a description to show while it is pointed at.</summary>
	public static bool Toggle(ImGui gui, string label, bool value, string description)
	{
		ImRect row = UiMetrics.Row(gui, 1.1f);
		uint id = gui.GetNextControlId();

		Register(id, row);
		gui.Checkbox(ref value, label.AsSpan(), row);
		UiSounds.Add(gui.LastControl);
		Describe(gui, row, label, description);

		return UiFocus.Accepted(id) ? !value : value;
	}

	public static void Text(ImGui gui, string label, ConfigEntry<string> entry)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);

		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, entry.Description.Description);

		string value = entry.Value;

		if (gui.TextEdit(ref value, valueRect, false))
		{
			entry.Value = value;
		}
	}

	/// <summary>
	///     A label and a button with the key on it. A click waits for the next key pressed and takes it; Escape keeps
	///     the key there was, Backspace takes none.
	/// </summary>
	public static void Key(ImGui gui, string label, ConfigEntry<KeyCode> entry)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		uint id = gui.GetNextControlId();
		bool waiting = _takingKey == id && TakingKey;

		Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, entry.Description.Description);
		UiSounds.Add(id);

		if (gui.Button(id, (waiting ? _pressKey : entry.Value.ToString()).AsSpan(), valueRect) || UiFocus.Accepted(id))
		{
			_takingKey = waiting ? 0 : id;
			_keyFrame = waiting ? -1 : Time.frameCount;
			return;
		}

		if (!waiting)
		{
			return;
		}

		_keyFrame = Time.frameCount;
		TakeKey(entry);
	}

	public static void Number(ImGui gui, string label, ConfigEntry<int> entry, int step, int min, int max)
	{
		int value = Number(gui, label, entry.Value, step, min, max, "", entry.Description.Description);

		if (value == entry.Value)
		{
			return;
		}

		entry.Value = value;
	}

	/// <summary>
	///     A label and a number field: hold the mouse button on it and slide left or right to move the value in steps
	///     of <paramref name="step" />, of one while Ctrl is held; double-click it to type the value. With the
	///     controller, left and right move it by <paramref name="step" />.
	/// </summary>
	public static void Drag(ImGui gui, string label, ConfigEntry<int> entry, int step, int min, int max)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect field);
		uint id = gui.GetNextControlId();

		Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, entry.Description.Description);

		int value = Mathf.Clamp(Dragged(gui, id, field, entry.Value, step) + UiFocus.Nudge(id) * step, min, max);

		value = DrawNumber(gui, id, field, value, step, min, max);
		DrawArrows(gui, id, field);

		if (value == entry.Value)
		{
			return;
		}

		entry.Value = value;
	}

	/// <summary>
	///     A row <paramref name="draw" /> lays out, narrowed by a button at its right that puts
	///     <paramref name="entries" /> back to their defaults. The button only shows while one of them differs.
	/// </summary>
	public static void Resettable(ImGui gui, ConfigEntryBase[] entries, Action draw)
	{
		float width = gui.GetLayoutWidth();
		float button = UiMetrics.ButtonHeight(gui);
		ImRect cursor = gui.AddLayoutRect(width, 0f);

		UiBlock.Draw(gui, width - button - gui.Style.Layout.InnerSpacing, draw);
		DrawReset(gui, new ImRect(cursor.Right - button, cursor.Top - button, button, button), entries);
	}

	/// <summary>
	///     A label, a slider from <paramref name="min" /> to <paramref name="max" /> and the value after it. With the
	///     controller, left and right move it by <paramref name="step" />. Says whether it moved.
	/// </summary>
	public static bool Slider(ImGui gui, string label, ConfigEntry<int> entry, int step, int min, int max,
		string unit)
	{
		int moved = Slider(gui, label, entry.Value, step, min, max, $"{entry.Value}{unit}",
			entry.Description.Description);

		if (moved == entry.Value)
		{
			return false;
		}

		entry.Value = moved;

		return true;
	}

	/// <summary>
	///     Leaves the row's label and description in <see cref="Pointed" /> while the pointer is anywhere on the row,
	///     its label too, or the focus is in it. A row scrolled out of sight is not pointed at.
	/// </summary>
	public static void Describe(ImGui gui, ImRect row, string label, string description)
	{
		if (string.IsNullOrEmpty(description) || !PointedAt(gui, row))
		{
			return;
		}

		Pointed = (label, description);
	}

	/// <summary>
	///     A label, a narrow number field and a hint after it. With the controller, left and right step the number.
	/// </summary>
	public static int Number(ImGui gui, string label, int value, int step, int min, int max, string hint,
		string description)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		ImRect fieldRect = valueRect.TakeLeft(Mathf.Min(valueRect.W, row.H * 3.5f), gui.Style.Layout.InnerSpacing,
			out ImRect hintRect);
		uint id = gui.GetNextControlId();

		Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		ImNumericEdit.NumericEdit(gui, id, ref value, fieldRect, "0".AsSpan(), step, min, max);
		UiText.Left(gui, hint, Color.Style.Text.Muted, hintRect);
		Describe(gui, row, label, description);

		return Mathf.Clamp(value + UiFocus.Nudge(id) * step, min, max);
	}

	/// <summary>
	///     A label and its options side by side, the chosen one filled. With the controller, left and right move the
	///     choice.
	/// </summary>
	public static T Choice<T>(ImGui gui, string label, T value, IReadOnlyList<T> options, Func<T, string> name,
		string description)
	{
		return Choice(gui, label, value, options, name, null, description);
	}

	/// <summary>The same, each option with a picture before its name, like a medal. A null picture is left out.</summary>
	public static T Choice<T>(ImGui gui, string label, T value, IReadOnlyList<T> options, Func<T, string> name,
		Func<T, Texture2D> picture, string description)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		uint id = gui.GetNextControlId();
		int chosen = Math.Max(0, options.ToList().IndexOf(value));

		Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, description);

		int picked = Mathf.Clamp(chosen + UiFocus.Nudge(id), 0, options.Count - 1);

		for (int index = 0; index < options.Count; index++)
		{
			ImRect option = UiWidgets.Column(gui, valueRect, index, options.Count);

			Texture2D shown = picture?.Invoke(options[index]);

			picked = PictureOption(gui, option, name(options[index]), shown, index == chosen) ? index : picked;
		}

		return options[picked];
	}

	/// <summary>
	///     A label and a dropdown with the chosen option on it, for more options than fit side by side. A click opens
	///     the list; with the controller, left and right move the choice.
	/// </summary>
	public static T Dropdown<T>(ImGui gui, string label, T value, IReadOnlyList<T> options, Func<T, string> name,
		string description)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		uint id = gui.GetNextControlId();
		int chosen = Math.Max(0, options.ToList().IndexOf(value));
		int picked = Mathf.Clamp(chosen + UiFocus.Nudge(id), 0, options.Count - 1);

		Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, description);

		if (!ImDropdown.BeginDropdown(gui, id, name(options[chosen]).AsSpan(), valueRect, label.AsSpan()))
		{
			return options[picked];
		}

		try
		{
			return options[Listed(gui, options, name, chosen, picked)];
		}
		finally
		{
			gui.EndDropdown();
		}
	}

	/// <summary>
	///     A label and its options side by side, any number of them filled. Each option is a button of its own, so the
	///     controller moves between them and A presses one.
	/// </summary>
	/// <returns>The index of the option pressed this frame, or -1.</returns>
	public static int Toggles<T>(ImGui gui, string label, IReadOnlyList<T> options, Func<T, bool> lit,
		Func<T, string> name, string description)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		int pressed = -1;

		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, description);

		for (int index = 0; index < options.Count; index++)
		{
			ImRect option = UiWidgets.Column(gui, valueRect, index, options.Count);
			uint id = gui.GetNextControlId();

			Register(id, option);

			if (!Option(gui, id, option, name(options[index]), lit(options[index])) && !UiFocus.Accepted(id))
			{
				continue;
			}

			pressed = index;
		}

		return pressed;
	}

	/// <summary>
	///     A slider over the given steps, lowest first, with the step it stands on after it in <paramref name="name" />'s
	///     words. With the controller, left and right move it one step.
	/// </summary>
	public static int Steps(ImGui gui, string label, int value, IReadOnlyList<int> steps, Func<int, string> name,
		string description)
	{
		int index = steps.ToList().IndexOf(steps.OrderBy(step => Math.Abs(step - value)).First());

		return steps[Slider(gui, label, index, 1, 0, steps.Count - 1, name(steps[index]), description)];
	}

	/// <summary>
	///     A label, a slider from <paramref name="min" /> to <paramref name="max" /> and <paramref name="shown" /> after
	///     it. With the controller, left and right move it by <paramref name="step" />.
	/// </summary>
	public static int Slider(ImGui gui, string label, int value, int step, int min, int max, string shown,
		string description)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		ImRect sliderRect = valueRect.TakeLeft(valueRect.W - row.H * 4f, gui.Style.Layout.InnerSpacing,
			out ImRect numberRect);
		uint id = gui.GetNextControlId();
		float moved = value;

		Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		gui.Slider(ref moved, min, max, sliderRect, step);
		UiText.Left(gui, shown, Disabled ? Color.Style.Text.Muted : Color.Style.Text.Default, numberRect);
		Describe(gui, row, label, description);

		return Mathf.Clamp(Mathf.RoundToInt(moved) + UiFocus.Nudge(id) * step, min, max);
	}

	private static bool PointedAt(ImGui gui, ImRect row)
	{
		if (UiFocus.Active)
		{
			return UiFocus.FocusedIn(row);
		}

		Vector2 mouse = gui.Input.MousePosition;
		ImCanvasSettings settings = gui.Canvas.GetActiveSettingsCopy();

		return row.Contains(mouse) && (!settings.ClipRect.Enabled || settings.ClipRect.Rect.Contains(mouse));
	}

	/// <summary>Puts a row in the controller's reach, unless it is grayed out.</summary>
	/// <summary>The open dropdown's options, the chosen one marked. Says the one clicked, or <paramref name="picked" />.</summary>
	private static int Listed<T>(ImGui gui, IReadOnlyList<T> options, Func<T, string> name, int chosen, int picked)
	{
		int clicked = picked;

		for (int index = 0; index < options.Count; index++)
		{
			if (!gui.Menu(name(options[index]).AsSpan(), index == chosen))
			{
				continue;
			}

			clicked = index;
			gui.CloseDropdown();
		}

		return clicked;
	}

	/// <summary>
	///     The value while the mouse button held on <paramref name="field" /> slides it: as many pixels as the pointer
	///     goes, right up and left down, a whole step at a time on the steps' grid. The press is kept from Imui's own field,
	///     which only gets the double-click that starts typing. Letting go ends it.
	/// </summary>
	private static int Dragged(ImGui gui, uint id, ImRect field, int value, int step)
	{
		if (gui.IsControlActive(id))
		{
			return value;
		}

		ImMouseEvent press = gui.Input.MouseEvent;
		Vector2 pointer = gui.Input.MousePosition;
		bool single = press.Type == ImMouseEventType.Down && press.LeftButton && press.Count < 2;

		if (!Disabled && single && field.Contains(pointer))
		{
			_dragged = id;
			_dragLast = pointer.x;
			_dragPixels = 0f;
			gui.Input.UseMouseEvent();
			return value;
		}

		if (_dragged != id)
		{
			return value;
		}

		if (!Input.GetMouseButton(0))
		{
			_dragged = 0;
			return value;
		}

		gui.Input.UseMouseEvent();
		_dragPixels += pointer.x - _dragLast;
		_dragLast = pointer.x;

		int size = Fine() ? 1 : step;
		int steps = (int)(_dragPixels / size);

		_dragPixels -= steps * size;

		return Stepped(value, steps, size);
	}

	/// <summary>The value <paramref name="steps" /> steps on, the first one landing on the steps' grid.</summary>
	private static int Stepped(int value, int steps, int step)
	{
		if (steps == 0)
		{
			return value;
		}

		float cells = value / (float)step;
		int grid = (steps > 0 ? Mathf.FloorToInt(cells) : Mathf.CeilToInt(cells)) * step;

		return grid + steps * step;
	}

	private static bool Fine()
	{
		return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
	}

	/// <summary>Imui's number field with the value in its middle, between the arrows. Says the value typed into it.</summary>
	private static int DrawNumber(ImGui gui, uint id, ImRect field, int value, int step, int min, int max)
	{
		ImAlignment alignment = gui.Style.TextEdit.Alignment;
		int typed = value;

		gui.Style.TextEdit.Alignment = new ImAlignment(0.5f, 0.5f);

		try
		{
			ImNumericEdit.NumericEdit(gui, id, ref typed, field, "0".AsSpan(), step, min, max,
				ImNumericEditFlag.Slider);

			return typed;
		}
		finally
		{
			gui.Style.TextEdit.Alignment = alignment;
		}
	}

	/// <summary>Arrows at the field's ends, which say it slides, while the value is not being typed.</summary>
	private static void DrawArrows(ImGui gui, uint id, ImRect field)
	{
		if (gui.IsControlActive(id))
		{
			return;
		}

		Color32 colour = _dragged == id ? Color.Style.Text.Strong : Color.Style.Text.Muted;
		float size = gui.Style.Layout.TextSize;
		float arrow = field.H;

		UiText.Centre(gui, "<", colour, new ImRect(field.X, field.Y, arrow, field.H), size);
		UiText.Centre(gui, ">", colour, new ImRect(field.Right - arrow, field.Y, arrow, field.H), size);
	}

	/// <summary>The button that puts the entries back, while one of them differs from its default.</summary>
	private static void DrawReset(ImGui gui, ImRect button, ConfigEntryBase[] entries)
	{
		if (entries.All(entry => Equals(entry.BoxedValue, entry.DefaultValue)))
		{
			return;
		}

		if (!UiWidgets.GlyphButton(gui, button, UiIcon.Restart, Color.Style.Action.Restart, !Disabled))
		{
			return;
		}

		foreach (ConfigEntryBase entry in entries)
		{
			entry.BoxedValue = entry.DefaultValue;
		}
	}

	/// <summary>The key pressed this frame into <paramref name="entry" />, which ends the waiting.</summary>
	private static void TakeKey(ConfigEntry<KeyCode> entry)
	{
		KeyCode pressed = _keyboardKeys.FirstOrDefault(Input.GetKeyDown);

		if (pressed == KeyCode.None)
		{
			return;
		}

		_takingKey = 0;

		if (pressed == KeyCode.Escape)
		{
			return;
		}

		entry.Value = pressed == KeyCode.Backspace ? KeyCode.None : pressed;
	}

	private static void Register(uint id, ImRect rect)
	{
		if (Disabled)
		{
			return;
		}

		UiFocus.Register(id, rect);
	}

	/// <summary>An option with its picture and name side by side in its middle, or only its name without a picture.</summary>
	private static bool PictureOption(ImGui gui, ImRect rect, string label, Texture2D picture, bool chosen)
	{
		uint id = gui.GetNextControlId();

		if (picture == null)
		{
			return Option(gui, id, rect, label, chosen);
		}

		bool pressed = Option(gui, id, rect, "", chosen);
		float size = rect.H * 0.7f;
		float text = gui.Style.Layout.TextSize;
		float words = Mathf.Min(UiText.Width(gui, label, text), rect.W - size * 1.4f);
		float left = rect.Center.x - (size * 1.2f + words) * 0.5f;
		Color32 colour = chosen ? Color.Style.Surface.White : Color.Style.Text.Default;
		Color32 shownColour = Disabled ? Color.Style.Text.Muted : colour;

		gui.Image(picture, new ImRect(left, rect.Center.y - size * 0.5f, size, size), true);
		UiText.Draw(gui, label, shownColour, new ImRect(left + size * 1.2f, rect.Y, words, rect.H), text, 0f);

		return pressed;
	}

	/// <summary>One option of a row of options: a plain button, filled with the accent while chosen.</summary>
	public static bool Option(ImGui gui, uint id, ImRect rect, string label, bool chosen)
	{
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
