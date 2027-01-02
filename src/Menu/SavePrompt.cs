using System;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     Asks whether to save a gamemode before its setup is left. A card alone on the page, so nothing behind it can be
///     clicked while what comes next waits.
/// </summary>
public class SavePrompt
{
	/// <summary>How wide the card is at most, in rows.</summary>
	private const float _widthRows = 26f;

	private const string _title = "SAVE YOUR GAMEMODE?";

	private const string _message =
		"You changed the rules and have not saved them. Saved, your gamemode is in Custom Gamemodes whenever you want it.";

	private bool _focus;

	/// <summary>What waits for the answer, or null while nothing does.</summary>
	private Action _leave;

	private string _name = "";

	/// <summary>The name typed for the gamemode.</summary>
	public string Name => _name;

	public bool Visible => _leave != null;

	public void Close()
	{
		_leave = null;
	}

	public SaveAnswer Draw(ImGui gui)
	{
		ImRect view = gui.Layout.GetBoundsRect();
		float pad = UiMetrics.Gap(gui) * 2f;
		float gap = gui.Style.Layout.InnerSpacing;
		float text = gui.Style.Layout.TextSize;
		float width = Mathf.Min(view.W, gui.GetRowHeight() * _widthRows);
		float words = UiText.WrappedHeight(gui, _message, text, width - pad * 2f);
		float button = UiMetrics.ButtonHeight(gui);
		float title = gui.GetRowHeight() * 1.6f;
		float height = pad * 4f + title + words + button * 2f + gap * 2f;
		ImRect card = new(view.X + (view.W - width) * 0.5f, view.Center.y - height * 0.5f, width, height);
		UiColumn rows = new(card.WithPadding(pad), 1f);

		gui.Canvas.Rect(card, Color.Style.Surface.Panel, pad * 0.3f);
		gui.Canvas.RectOutline(card, Color.Style.Action.Resume, 2f, pad * 0.3f);
		UiText.Draw(gui, _title, Color.Style.Text.Strong, rows.Row(title), text * 1.4f, 0f);
		UiText.Wrapped(gui, _message, Color.Style.Text.Default, rows.Row(words), text);
		rows.Space(pad);
		DrawName(gui, rows.Row(button));
		rows.Space(pad);

		return DrawButtons(gui, rows.Row(button));
	}

	/// <summary>Closes the question and does what waited for it.</summary>
	public void Leave()
	{
		Action leave = _leave;

		Close();
		leave();
	}

	/// <summary>Asks before <paramref name="leave" />, with <paramref name="name" /> already filled in.</summary>
	public void Open(Action leave, string name)
	{
		_leave = leave;
		_name = name;
		_focus = true;
	}

	private SaveAnswer DrawButtons(ImGui gui, ImRect row)
	{
		Focus();

		bool save = UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 3), UiIcon.Check, "Save", Color.Style.Action.Resume);
		bool discard = UiWidgets.IconButton(
			gui,
			UiWidgets.Column(gui, row, 1, 3),
			UiIcon.Exit,
			"Don't Save",
			Color.Style.Action.Stop
		);
		bool stay = UiWidgets.IconButton(
			gui,
			UiWidgets.Column(gui, row, 2, 3),
			UiIcon.Back,
			"Keep Editing",
			Color.Style.Action.Restart
		);

		if (save)
		{
			return SaveAnswer.Save;
		}

		if (discard)
		{
			return SaveAnswer.Discard;
		}

		return stay ? SaveAnswer.KeepEditing : SaveAnswer.None;
	}

	private void DrawName(ImGui gui, ImRect row)
	{
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect field);

		UiText.Left(gui, "Save as", Color.Style.Text.Muted, label);
		gui.TextEdit(ref _name, field, false);
	}

	/// <summary>Puts the focus on Save once the question opens.</summary>
	private void Focus()
	{
		if (!_focus)
		{
			return;
		}

		_focus = false;
		UiFocus.FocusNext();
	}
}
