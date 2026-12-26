using System;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     Quick Edit: a window in the middle of the screen that sets up the HUD one window at a time. Choose UI Element,
///     then a click on a HUD window shows its settings, named after it and framed white on the screen, so each change
///     is seen as it is made. Done goes back to choosing; the close button ends it.
/// </summary>
public class QuickEditWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "Quick Edit";

	private const string _choosingText = "Click a HUD element: the Run Bar, the Level Card, the Medals or the Splits.";

	private const string _nothingPointed = "Point at a setting to read what it does.";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoMovingAndResizing;

	/// <summary>How tall the room for the pointed setting's description is, in rows, and how big its text is.</summary>
	private const float _descriptionRows = 3.4f;

	private const float _descriptionSize = 0.8f;

	private const float _widthFraction = 0.26f;
	private const float _minWidth = 420f;
	private const float _maxWidth = 640f;

	/// <summary>How tall the window is taken to be before it has been drawn once, in rows.</summary>
	private const float _fallbackRows = 14f;

	private const float _maxHeightShare = 0.9f;

	private float _contentHeight;

	/// <summary>The setting the pointer was on last, whose description shows under the settings.</summary>
	private string _described;

	/// <summary>Whether a HUD window has been picked and its settings show.</summary>
	private bool _editing;

	private bool _mouseOverWindow;

	public HudTarget Target { get; private set; }

	/// <summary>Whether the next click on a HUD window picks it.</summary>
	public bool Choosing { get; private set; }

	/// <summary>Whether the window of its own is open; in Adjust UI its content shows there instead.</summary>
	public bool Visible { get; private set; }

	/// <summary>Whether the window can open: only while a hunt is on the HUD, and not in Adjust UI, which holds it.</summary>
	public bool CanOpen
	{
		get
		{
			ModServices services = Plugin.Instance.Services;

			return !services.AdjustUi.Visible && services.RunOverlay.ActiveRun != null && services.RunOverlay.Visible;
		}
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		if (!CanOpen)
		{
			Close();
			return;
		}

		try
		{
			DrawWithoutBar(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"QuickEditWindow: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Close();
		}
	}

	/// <summary>Opens the window at Choose UI Element, while it can open.</summary>
	public void Open()
	{
		if (!CanOpen)
		{
			return;
		}

		Visible = true;
		Choosing = false;
		_editing = false;
		_contentHeight = 0f;
	}

	/// <summary>Shows the settings of the HUD window the picker found under a click.</summary>
	public void Pick(HudTarget target)
	{
		Target = target;
		Choosing = false;
		_editing = true;
		_described = null;
		_contentHeight = 0f;
	}

	/// <summary>Closes the window, or ends Quick Edit inside Adjust UI as that closes.</summary>
	public void Close()
	{
		Visible = false;
		Choosing = false;
		_editing = false;
	}

	/// <summary>Whether the settings of <paramref name="target" /> show, here or in Adjust UI, which frames it white.</summary>
	public bool Edits(HudTarget target)
	{
		bool shown = Visible || Plugin.Instance.Services.AdjustUi.Visible;

		return shown && _editing && Target == target;
	}

	/// <summary>
	///     The picked window's settings; or the button that starts choosing one, with the HUD's theme and the
	///     Stopwatch under it; or while choosing, how.
	/// </summary>
	public void DrawPanel(ImGui gui)
	{
		if (_editing)
		{
			DrawSettings(gui);
			return;
		}

		if (Choosing)
		{
			DrawChoosing(gui);
			return;
		}

		if (UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Bullseye, "Choose UI Element",
			    Color.Style.Action.Resume))
		{
			Choosing = true;
		}

		HudWindowEditor.DrawHudTheme(gui);
		HudWindowEditor.DrawStopwatch(gui);
	}

	/// <summary>
	///     The window without a scroll bar: one coming and going would change the width the content is laid out in,
	///     and with it the height, every frame. The mouse wheel still scrolls a window the screen is too small for.
	/// </summary>
	private void DrawWithoutBar(ImGui gui)
	{
		float bar = gui.Style.Scroll.Size;

		gui.Style.Scroll.Size = 0f;

		try
		{
			Draw(gui);
		}
		finally
		{
			gui.Style.Scroll.Size = bar;
		}
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = Mathf.Min(UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows),
			screen.H * _maxHeightShare);
		ImRect rect = new(screen.X + (screen.W - width) * 0.5f, screen.Bottom + (screen.H - height) * 0.5f, width,
			height);
		bool open = true;
		ImStyleWindow style = UiWindow.Translucent(gui);
		string title = _editing ? HudWindowEditor.Name(Target) : _windowTitle;
		bool began = gui.BeginWindow(title, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			Measured(DrawNarrowed(gui), rect);
		}
		finally
		{
			gui.EndWindow();
		}

		if (open)
		{
			return;
		}

		Close();
	}

	/// <summary>Keeps the content's height for the next frame, and with Debug Logs on notes each change of it.</summary>
	private void Measured(float height, ImRect rect)
	{
		if (Mathf.Abs(height - _contentHeight) > 0.5f)
		{
			Logger.LogDebug($"QuickEditWindow: content {_contentHeight:F1} -> {height:F1}, window {rect.W:F0}x{rect.H:F0}");
		}

		_contentHeight = height;
	}

	/// <summary>
	///     The content in a column a little narrower than the window, so it never runs out sideways and only ever
	///     scrolls up and down. Says how tall it came out, from its first row to past its last.
	/// </summary>
	private float DrawNarrowed(ImGui gui)
	{
		return UiBlock.Draw(gui, gui.GetLayoutWidth() - gui.Style.Layout.InnerSpacing, () => DrawPanel(gui));
	}

	/// <summary>What to click, and Cancel.</summary>
	private void DrawChoosing(ImGui gui)
	{
		UiText.Paragraph(gui, _choosingText, Color.Style.Text.Default);

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Back, "Cancel", Color.Style.Action.Restart))
		{
			return;
		}

		Choosing = false;
	}

	/// <summary>The window's settings, a button that puts them all back, and Done, which goes back to choosing.</summary>
	private void DrawSettings(ImGui gui)
	{
		UiFields.Pointed = null;
		HudWindowEditor.Draw(gui, Target);
		_described = UiFields.Pointed?.Description ?? _described;
		gui.AddSpacing();
		DrawDescription(gui);
		DrawResetAll(gui);

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Check, "Done", Color.Style.Action.Stop))
		{
			return;
		}

		_editing = false;
		_contentHeight = 0f;
	}

	/// <summary>What the setting the pointer was on last does, in room of a fixed height so the window keeps its size.</summary>
	private void DrawDescription(ImGui gui)
	{
		float size = gui.Style.Layout.TextSize * _descriptionSize;

		UiText.Wrapped(gui, _described ?? _nothingPointed, Color.Style.Text.Muted, UiMetrics.Row(gui, _descriptionRows),
			size);
	}

	private void DrawResetAll(ImGui gui)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Restart, "Reset All",
			    Color.Style.Action.Restart))
		{
			return;
		}

		foreach (ConfigEntryBase entry in HudWindowEditor.Entries(Target))
		{
			entry.BoxedValue = entry.DefaultValue;
		}
	}
}
