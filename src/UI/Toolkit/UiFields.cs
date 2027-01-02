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
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     The labeled input rows of the ATH menus: checkboxes, number fields, sliders and text fields. A row drawn for a
///     config entry, under the pointer or the focus, leaves its label and the entry's description in
///     <see cref="Pointed" />, for the page to show the way the game's mod settings do.
/// </summary>
public static class UiFields
{
	private const string _pressKey = "Press a key";

	/// <summary>How tall a group's heading is, in rows.</summary>
	private const float _groupRows = 1f;

	/// <summary>How wide the number after a slider is, in heights of its row.</summary>
	private const float _numberRows = 4f;

	/// <summary>The most options a row shows side by side; one with more opens as a dropdown.</summary>
	private const int _maxSideBySide = 2;

	/// <summary>How wide a switch is, in heights of its row.</summary>
	private const float _switchRows = 1.3f;

	/// <summary>Whether each disabled part drawn now is disabled: the rows inside the innermost decide.</summary>
	private static readonly Stack<bool> _disabled = new();

	/// <summary>Every key of the keyboard, without mouse buttons and controllers.</summary>
	private static readonly KeyCode[] _keyboardKeys = Enum.GetValues(typeof(KeyCode))
		.Cast<KeyCode>()
		.Where(key => key != KeyCode.None && key < KeyCode.Mouse0)
		.ToArray();

	/// <summary>The <see cref="Drag" /> field the held mouse button is moving, or 0.</summary>
	private static uint _dragged;

	/// <summary>Where the pointer was last frame, and how far it has gone since the last step.</summary>
	private static float _dragLast;

	private static float _dragPixels;

	/// <summary>The key field that waits for a key, and the last frame it waited or took one.</summary>
	private static uint _takingKey;

	private static int _keyFrame = -1;

	/// <summary>The dropdown whose list was open last, and the last frame it was.</summary>
	private static uint _list;

	private static int _listFrame = -1;

	/// <summary>The number field being typed in, and what is typed so far.</summary>
	private static uint _numberField;

	private static string _numberText = "";

	/// <summary>The described row under the pointer or the focus this frame, or null. The page clears it each frame.</summary>
	public static (string Label, string Description)? Pointed { get; set; }

	/// <summary>
	///     Whether the rows drawn now are grayed out: they show their values but take no input, and the controller
	///     passes over them. Their description still shows.
	/// </summary>
	public static bool Disabled => _disabled.Contains(true);

	/// <summary>Whether a key field waits for a key or just took one, so hotkeys hold still meanwhile.</summary>
	public static bool TakingKey => Time.frameCount - _keyFrame <= 1;

	/// <summary>Whether Escape belongs to a row: a key field keeps its key, an open list closes.</summary>
	public static bool TakesEscape => TakingKey || ListOpen;

	private static bool ListOpen => Time.frameCount - _listFrame <= 1;

	/// <summary>Grays out the rows up to <see cref="EndDisabled" /> while <paramref name="disabled" />.</summary>
	public static void BeginDisabled(ImGui gui, bool disabled)
	{
		_disabled.Push(disabled);
		gui.BeginReadOnly(Disabled);
	}

	/// <summary>
	///     A label and its two options side by side, the chosen one filled, or a dropdown for more of them. With the
	///     controller, left and right move the choice.
	/// </summary>
	public static T Choice<T>(
		ImGui gui,
		string label,
		T value,
		IReadOnlyList<T> options,
		Func<T, string> name,
		string description
	)
	{
		return Choice(gui, label, value, options, name, null, description);
	}

	/// <summary>The same, each option with a picture before its name, like a medal. A null picture is left out.</summary>
	public static T Choice<T>(
		ImGui gui,
		string label,
		T value,
		IReadOnlyList<T> options,
		Func<T, string> name,
		Func<T, Texture2D> picture,
		string description
	)
	{
		if (options.Count > _maxSideBySide)
		{
			return Dropdown(gui, label, value, options, name, picture, _ => true, description);
		}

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
	///     A label and a dropdown with the chosen option on it. A click or A opens the list; with the controller, left and
	///     right move the choice without it.
	/// </summary>
	public static T Dropdown<T>(
		ImGui gui,
		string label,
		T value,
		IReadOnlyList<T> options,
		Func<T, string> name,
		string description
	)
	{
		return Dropdown(gui, label, value, options, name, null, _ => true, description);
	}

	/// <summary>The same with options that cannot be picked right now, shown gray.</summary>
	public static T Dropdown<T>(
		ImGui gui,
		string label,
		T value,
		IReadOnlyList<T> options,
		Func<T, string> name,
		Func<T, bool> enabled,
		string description
	)
	{
		return Dropdown(gui, label, value, options, name, null, enabled, description);
	}

	public static void EndDisabled(ImGui gui)
	{
		gui.EndReadOnly();
		_disabled.Pop();
	}

	/// <summary>A small heading over the rows of one group.</summary>
	public static void Group(ImGui gui, string title)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _groupRows), title);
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
	///     A label, a narrow number field and a hint after it. With the controller, left and right step the number.
	/// </summary>
	public static int Number(ImGui gui, string label, int value, int step, int min, int max, string hint, string description)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		ImRect fieldRect = valueRect.TakeLeft(
			Mathf.Min(valueRect.W, row.H * 3.5f),
			gui.Style.Layout.InnerSpacing,
			out ImRect hintRect
		);
		uint id = gui.GetNextControlId();

		Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		ImNumericEdit.NumericEdit(gui, id, ref value, fieldRect, "0".AsSpan(), step, min, max);
		UiText.Left(gui, hint, Color.Style.Text.Muted, hintRect);
		Describe(gui, row, label, description);

		return Mathf.Clamp(value + UiFocus.Nudge(id) * step, min, max);
	}

	/// <summary>Whether the hotkey was pressed this frame, and not into a text field or to become a hotkey itself.</summary>
	public static bool Pressed(ImGui gui, ConfigEntry<KeyCode> hotkey)
	{
		if (hotkey.Value == KeyCode.None || !Input.GetKeyDown(hotkey.Value))
		{
			return false;
		}

		return !TakingKey && !UiFocus.Typing(gui) && !TypingInGame();
	}

	/// <summary>
	///     A row <paramref name="draw" /> lays out, narrowed by a button at its right that puts
	///     <paramref name="entries" /> back to their defaults. The button only shows while one of them differs.
	/// </summary>
	public static void Resettable(ImGui gui, ConfigEntryBase[] entries, Action draw)
	{
		if (!Resettable(gui, entries.Any(entry => !Equals(entry.BoxedValue, entry.DefaultValue)), draw))
		{
			return;
		}

		foreach (ConfigEntryBase entry in entries)
		{
			entry.BoxedValue = entry.DefaultValue;
		}
	}

	/// <summary>
	///     A row <paramref name="draw" /> lays out, narrowed by a reset button at its right that only shows while the
	///     row is <paramref name="changed" />. Says whether it was pressed.
	/// </summary>
	public static bool Resettable(ImGui gui, bool changed, Action draw)
	{
		float width = gui.GetLayoutWidth();
		float button = UiMetrics.ButtonHeight(gui);
		ImRect cursor = gui.AddLayoutRect(width, 0f);

		UiBlock.Draw(gui, width - button - gui.Style.Layout.InnerSpacing, draw);

		return changed && !Disabled && UiWidgets.GlyphButton(
			gui,
			new ImRect(cursor.Right - button, cursor.Top - button, button, button),
			UiIcon.Restart,
			Color.Style.Action.Restart,
			true
		);
	}

	/// <summary>
	///     A label, a slider from <paramref name="min" /> to <paramref name="max" /> and the value after it. With the
	///     controller, left and right move it by <paramref name="step" />. Says whether it moved.
	/// </summary>
	public static bool Slider(ImGui gui, string label, ConfigEntry<int> entry, int step, int min, int max, string unit)
	{
		int moved = Slider(gui, label, entry.Value, step, min, max, $"{entry.Value}{unit}", entry.Description.Description);

		if (moved == entry.Value)
		{
			return false;
		}

		entry.Value = moved;

		return true;
	}

	/// <summary>
	///     A label, a slider from <paramref name="min" /> to <paramref name="max" /> and <paramref name="shown" /> after
	///     it. With the controller, left and right move it by <paramref name="step" />.
	/// </summary>
	public static int Slider(ImGui gui, string label, int value, int step, int min, int max, string shown, string description)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		int moved = Bar(gui, row, label, value, step, min, max, description);

		UiText.Left(gui, shown, Disabled ? Color.Style.Text.Muted : Color.Style.Text.Default, NumberRect(gui, row));

		return moved;
	}

	/// <summary>
	///     A slider over the given steps, lowest first, with the step it stands on after it in <paramref name="name" />'s
	///     words. With the controller, left and right move it one step. The number can also be typed: any from the lowest
	///     step, or 1, to <paramref name="most" />.
	/// </summary>
	public static int Steps(
		ImGui gui,
		string label,
		int value,
		IReadOnlyList<int> steps,
		int most,
		Func<int, string> name,
		string description
	)
	{
		int least = Math.Min(steps[0], 1);
		int current = Mathf.Clamp(value, least, most);
		int index = steps.ToList().IndexOf(steps.OrderBy(step => Math.Abs(step - current)).First());
		ImRect row = UiMetrics.ButtonRow(gui);
		int moved = Bar(gui, row, label, index, 1, 0, steps.Count - 1, description);
		int typed = Number(gui, NumberRect(gui, row), current, least, most, name);

		return moved == index ? typed : steps[moved];
	}

	/// <summary>
	///     A label and a switch: blue and Enabled, or gray and Disabled. A click or A flips it; with the controller,
	///     left is off and right is on.
	/// </summary>
	public static bool Switch(ImGui gui, string label, bool value, string description)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		float gap = gui.Style.Layout.InnerSpacing;
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W) - gap, gap, out ImRect valueRect);
		ImRect track = valueRect.TakeLeft(row.H * _switchRows, gui.Style.Layout.InnerSpacing * 2f, out ImRect word);
		uint id = gui.GetNextControlId();

		Register(id, row);
		UiSounds.Add(id);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, description);

		bool pressed = gui.InvisibleButton(id, valueRect) || UiFocus.Accepted(id);
		int nudge = UiFocus.Nudge(id);

		DrawSwitch(gui, track, value);
		UiText.Left(gui, value ? "Enabled" : "Disabled", Disabled ? Color.Style.Text.Muted : Color.Style.Text.Default, word);

		if (nudge != 0)
		{
			return nudge > 0;
		}

		return pressed && !Disabled ? !value : value;
	}

	/// <summary>
	///     A slider with a switch before it, grayed out while the switch is off. The controller reaches each on its own:
	///     A flips the switch, or takes hold of the slider for left and right. Says whether it moved or was switched on.
	/// </summary>
	public static bool SwitchedSlider(
		ImGui gui,
		string label,
		ConfigEntry<bool> enabled,
		ConfigEntry<int> entry,
		int step,
		int min,
		int max,
		string unit
	)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		float gap = gui.Style.Layout.InnerSpacing;
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W) - gap, gap, out ImRect rest);
		ImRect track = rest.TakeLeft(row.H * _switchRows, gap * 2f, out ImRect bar);
		uint id = gui.GetNextControlId();

		Register(id, track);
		UiSounds.Add(id);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, entry.Description.Description);

		bool flipped = !Disabled && (gui.InvisibleButton(id, track) || UiFocus.Accepted(id));

		DrawSwitch(gui, track, enabled.Value);

		int moved = SwitchedBar(gui, bar, enabled.Value, entry.Value, step, min, max, unit);
		bool changed = moved != entry.Value;

		entry.Value = moved;
		enabled.Value = flipped ? !enabled.Value : enabled.Value;

		return changed || (flipped && enabled.Value);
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
		return Toggle(gui, UiMetrics.Row(gui, 1.1f), label, value, description);
	}

	/// <summary>The same where the caller puts it.</summary>
	public static bool Toggle(ImGui gui, ImRect row, string label, bool value, string description)
	{
		uint id = gui.GetNextControlId();

		Register(id, row);
		gui.Checkbox(ref value, label.AsSpan(), row);
		UiSounds.Add(gui.LastControl);
		Describe(gui, row, label, description);

		return UiFocus.Accepted(id) ? !value : value;
	}

	/// <summary>
	///     A label and its options side by side, any number of them filled. Each option is a button of its own, so the
	///     controller moves between them and A presses one.
	/// </summary>
	/// <returns>The index of the option pressed this frame, or -1.</returns>
	public static int Toggles<T>(
		ImGui gui,
		string label,
		IReadOnlyList<T> options,
		Func<T, bool> lit,
		Func<T, string> name,
		string description
	)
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

	/// <summary>Whether one of the game's own text fields, like the chat, takes the keys right now.</summary>
	public static bool TypingInGame()
	{
		GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
		TMP_InputField field = selected == null ? null : selected.GetComponent<TMP_InputField>();

		return field != null && field.isFocused;
	}

	/// <summary>The label and the slider of a row, without the number after it.</summary>
	private static int Bar(ImGui gui, ImRect row, string label, int value, int step, int min, int max, string description)
	{
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		ImRect sliderRect = valueRect.TakeLeft(valueRect.W - row.H * _numberRows, out ImRect _);
		uint id = gui.GetNextControlId();
		float moved = value;

		Register(id, row);
		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		gui.Slider(ref moved, min, max, sliderRect, step);
		Describe(gui, row, label, description);

		return Mathf.Clamp(Mathf.RoundToInt(moved) + UiFocus.Nudge(id) * step, min, max);
	}

	/// <summary>Opens the dropdown's list, its words gray while the rows are.</summary>
	private static bool BeginList(ImGui gui, uint id, string chosen, ImRect rect, string label)
	{
		ImStyleButton previous = gui.Style.Dropdown.Button;

		CloseList(gui, id);

		if (Disabled)
		{
			gui.Style.Dropdown.Button.Normal.FrontColor = Color.Style.Text.Muted;
		}

		try
		{
			return NoteList(id, ImDropdown.BeginDropdown(gui, id, chosen.AsSpan(), rect, label.AsSpan()));
		}
		finally
		{
			gui.Style.Dropdown.Button = previous;
		}
	}

	/// <summary>Draws the picture at the left end of the rect and gives back the rest. Without one, its place stays empty.</summary>
	private static ImRect BesidePicture(ImGui gui, ImRect rect, Texture2D picture)
	{
		ImRect square = rect.TakeLeft(rect.H, gui.Style.Layout.InnerSpacing, out ImRect rest);

		if (picture != null)
		{
			gui.Image(picture, square.WithPadding(rect.H * 0.1f), true);
		}

		return rest;
	}

	/// <summary>Escape closes this dropdown's list, before it is drawn.</summary>
	private static void CloseList(ImGui gui, uint id)
	{
		if (_list != id || !ListOpen || !Input.GetKeyDown(KeyCode.Escape))
		{
			return;
		}

		UiPadList.Close(gui, id);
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

	/// <summary>An option that cannot be picked right now: gray, and a click does nothing.</summary>
	private static void DrawGrayRow(ImGui gui, string name)
	{
		ImStyleButton previous = gui.Style.Menu.ItemNormal;

		gui.Style.Menu.ItemNormal.Normal.FrontColor = Color.Style.Text.Muted;
		gui.Style.Menu.ItemNormal.Hovered = gui.Style.Menu.ItemNormal.Normal;
		gui.Style.Menu.ItemNormal.Pressed = gui.Style.Menu.ItemNormal.Normal;

		try
		{
			gui.Menu(name.AsSpan(), false);
		}
		finally
		{
			gui.Style.Menu.ItemNormal = previous;
		}
	}

	/// <summary>Imui's number field with the value in its middle, between the arrows. Says the value typed into it.</summary>
	private static int DrawNumber(ImGui gui, uint id, ImRect field, int value, int step, int min, int max)
	{
		ImAlignment alignment = gui.Style.TextEdit.Alignment;
		int typed = value;

		gui.Style.TextEdit.Alignment = new ImAlignment(0.5f, 0.5f);

		try
		{
			ImNumericEdit.NumericEdit(gui, id, ref typed, field, "0".AsSpan(), step, min, max, ImNumericEditFlag.Slider);

			return typed;
		}
		finally
		{
			gui.Style.TextEdit.Alignment = alignment;
		}
	}

	/// <summary>A pill in the color of on or off, its knob at the right for on.</summary>
	private static void DrawSwitch(ImGui gui, ImRect rect, bool on)
	{
		float height = rect.H * 0.66f;
		float radius = height * 0.5f;
		ImRect pill = new(rect.X, rect.Center.y - radius, rect.W, height);
		Color32 colour = on ? Color.Style.Action.Skip : Color.Style.Action.Off;

		gui.Canvas.Rect(pill, Disabled ? Color.Style.Surface.Unlit : colour, radius);
		gui.Canvas.Circle(
			new Vector2(on ? pill.Right - radius : pill.X + radius, pill.Center.y),
			radius * 0.74f,
			Color.Style.Surface.White
		);
	}

	/// <summary>The dropdown with the chosen option's picture before it, when options have pictures.</summary>
	private static T Dropdown<T>(
		ImGui gui,
		string label,
		T value,
		IReadOnlyList<T> options,
		Func<T, string> name,
		Func<T, Texture2D> picture,
		Func<T, bool> enabled,
		string description
	)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);
		uint id = gui.GetNextControlId();
		int chosen = Math.Max(0, options.ToList().IndexOf(value));

		Register(id, row);

		int taken = UiPadList.Follow(gui, id, chosen, (from, push) => Nudged(options, enabled, from, push));
		int marked = UiPadList.MarkedIn(id);
		int picked = marked < 0 ? Nudged(options, enabled, taken, UiFocus.Nudge(id)) : taken;

		UiText.Left(gui, label, Color.Style.Text.Muted, labelRect);
		Describe(gui, row, label, description);

		if (picture != null)
		{
			valueRect = BesidePicture(gui, valueRect, picture(options[chosen]));
		}

		if (!BeginList(gui, id, name(options[chosen]), valueRect, label))
		{
			return options[picked];
		}

		try
		{
			return options[Listed(gui, options, name, picture, enabled, chosen, marked, picked)];
		}
		finally
		{
			gui.EndDropdown();
		}
	}

	private static bool Fine()
	{
		return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
	}

	/// <summary>One option of an open dropdown, its picture before its name when the options have pictures.</summary>
	private static bool ListRow<T>(ImGui gui, T option, Func<T, string> name, Func<T, Texture2D> picture, bool chosen)
	{
		if (picture == null)
		{
			return gui.Menu(name(option).AsSpan(), chosen);
		}

		float spacing = gui.Style.Layout.InnerSpacing;
		float side = gui.GetRowHeight();

		gui.Style.Layout.InnerSpacing = spacing + side;

		bool clicked = gui.Menu(name(option).AsSpan(), chosen);

		gui.Style.Layout.InnerSpacing = spacing;
		BesidePicture(gui, gui.LastControlRect, picture(option));

		return clicked;
	}

	/// <summary>The open dropdown's options, the chosen one marked. Says the one clicked, or <paramref name="picked" />.</summary>
	private static int Listed<T>(
		ImGui gui,
		IReadOnlyList<T> options,
		Func<T, string> name,
		Func<T, Texture2D> picture,
		Func<T, bool> enabled,
		int chosen,
		int marked,
		int picked
	)
	{
		int clicked = picked;

		for (int index = 0; index < options.Count; index++)
		{
			if (!enabled(options[index]))
			{
				DrawGrayRow(gui, name(options[index]));
				continue;
			}

			if (!MarkedRow(gui, index == marked, options[index], name, picture, index == chosen))
			{
				continue;
			}

			clicked = index;
			gui.CloseDropdown();
		}

		return clicked;
	}

	/// <summary>An option, lit like under the mouse while the controller has it marked.</summary>
	private static bool MarkedRow<T>(
		ImGui gui,
		bool marked,
		T option,
		Func<T, string> name,
		Func<T, Texture2D> picture,
		bool chosen
	)
	{
		ImStyleButton previous = gui.Style.Menu.ItemNormal;

		gui.Style.Menu.ItemNormal = marked ? gui.Style.Menu.ItemActive : previous;

		try
		{
			return ListRow(gui, option, name, picture, chosen);
		}
		finally
		{
			gui.Style.Menu.ItemNormal = previous;
		}
	}

	/// <summary>Remembers the dropdown as the one with its list open. Passes <paramref name="open" /> on.</summary>
	private static bool NoteList(uint id, bool open)
	{
		if (!open)
		{
			return false;
		}

		_list = id;
		_listFrame = Time.frameCount;

		return true;
	}

	/// <summary>The next option the controller can go to in that direction, or the chosen one when there is none.</summary>
	private static int Nudged<T>(IReadOnlyList<T> options, Func<T, bool> enabled, int chosen, int nudge)
	{
		int next = chosen + nudge;

		while (nudge != 0 && next >= 0 && next < options.Count)
		{
			if (enabled(options[next]))
			{
				return next;
			}

			next += nudge;
		}

		return chosen;
	}

	/// <summary>A number in <paramref name="name" />'s words that becomes a text field with the bare number once clicked.</summary>
	private static int Number(ImGui gui, ImRect rect, int value, int least, int most, Func<int, string> name)
	{
		uint id = gui.GetNextControlId();

		if (Disabled)
		{
			UiText.Left(gui, name(value), Color.Style.Text.Muted, rect);
			return value;
		}

		string text = NumberText(gui, id, value, name);

		if (!gui.TextEdit(id, ref text, ref gui.Storage.Get<ImTextEditState>(id), rect, false))
		{
			return value;
		}

		_numberText = text;

		return int.TryParse(text.Trim(), out int typed) ? Mathf.Clamp(typed, least, most) : value;
	}

	/// <summary>Where the number after a slider goes, at the right end of the row.</summary>
	private static ImRect NumberRect(ImGui gui, ImRect row)
	{
		float width = row.H * _numberRows - gui.Style.Layout.InnerSpacing;

		return new ImRect(row.Right - width, row.Y, width, row.H);
	}

	/// <summary>The words while nobody types here, else what is typed so far, starting with the whole number selected.</summary>
	private static string NumberText(ImGui gui, uint id, int value, Func<int, string> name)
	{
		if (!gui.IsControlActive(id))
		{
			_numberField = _numberField == id ? 0 : _numberField;
			return name(value);
		}

		if (_numberField == id)
		{
			return _numberText;
		}

		_numberField = id;
		_numberText = value.ToString();
		ImTextEdit.SelectAll(gui, id, _numberText.Length);

		return _numberText;
	}

	/// <summary>One option of a row of options, its name shrunk when it is too long for its button.</summary>
	private static bool Option(ImGui gui, uint id, ImRect rect, string label, bool chosen)
	{
		bool pressed = OptionButton(gui, id, rect, chosen);
		float margin = rect.H * 0.12f;
		ImRect words = new(rect.X + margin, rect.Y, rect.W - margin * 2f, rect.H);

		UiText.Centre(gui, label, OptionColour(chosen), words, gui.Style.Layout.TextSize);

		return pressed;
	}

	/// <summary>A plain button without words, filled with the accent while chosen.</summary>
	private static bool OptionButton(ImGui gui, uint id, ImRect rect, bool chosen)
	{
		UiSounds.Add(id);

		if (!chosen)
		{
			return gui.Button(id, "".AsSpan(), rect);
		}

		ImStyleButton previous = gui.Style.Button;
		Color32 accent = Color.Style.Action.Skip;

		gui.Style.Button.Normal.BackColor = accent;
		gui.Style.Button.Hovered.BackColor = accent;
		gui.Style.Button.Pressed.BackColor = accent;

		try
		{
			return gui.Button(id, "".AsSpan(), rect);
		}
		finally
		{
			gui.Style.Button = previous;
		}
	}

	private static Color32 OptionColour(bool chosen)
	{
		if (Disabled)
		{
			return Color.Style.Text.Muted;
		}

		return chosen ? Color.Style.Surface.White : Color.Style.Text.Default;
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

		gui.Image(picture, new ImRect(left, rect.Center.y - size * 0.5f, size, size), true);
		UiText.Draw(gui, label, OptionColour(chosen), new ImRect(left + size * 1.2f, rect.Y, words, rect.H), text, 0f);

		return pressed;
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
	private static void Register(uint id, ImRect rect)
	{
		if (Disabled)
		{
			return;
		}

		UiFocus.Register(id, rect);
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

	/// <summary>The slider and the number after it, which nothing moves while they are switched off.</summary>
	private static int SwitchedBar(ImGui gui, ImRect bar, bool on, int value, int step, int min, int max, string unit)
	{
		ImRect sliderRect = bar.TakeLeft(bar.W - bar.H * _numberRows, out ImRect _);
		uint id = gui.GetNextControlId();
		float moved = value;

		BeginDisabled(gui, !on);

		try
		{
			Register(id, sliderRect);
			gui.Slider(ref moved, min, max, sliderRect, step);
			UiText.Left(
				gui,
				$"{value}{unit}",
				Disabled ? Color.Style.Text.Muted : Color.Style.Text.Default,
				NumberRect(gui, bar)
			);

			return Disabled ? value : Mathf.Clamp(Mathf.RoundToInt(moved) + UiFocus.HeldNudge(id) * step, min, max);
		}
		finally
		{
			EndDisabled(gui);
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
}
