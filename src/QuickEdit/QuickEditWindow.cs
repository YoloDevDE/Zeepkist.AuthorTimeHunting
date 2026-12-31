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
///     is seen as it is made. Back goes back to choosing; the close button ends it. In the HUD Editor it is always
///     choosing, so a click on any HUD window shows its settings.
/// </summary>
public class QuickEditWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "Quick Edit";

	private const string _choosingText = "Click a HUD element: the Hunt Bar, the Level Card, the Medals, the Splits, "
	                                     + "the Stopwatch, the game's level name or its live ranking.";

	private const string _allHudPage = "All HUD";

	/// <summary>Imui's name for the carousel's dropdown.</summary>
	private const string _pagesMenu = "HUD Pages";

	/// <summary>How wide each carousel arrow is, in row heights.</summary>
	private const float _carouselArrowWidth = 1.4f;

	private const string _resetHudHint = "Hold Reset All HUD to put the whole HUD back";

	private const string _nothingPointed = "Point at a setting to read what it does.";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoMovingAndResizing;

	private const float _headingRows = 1f;

	/// <summary>How tall the room for the pointed setting's description is, in rows, and how big its text is.</summary>
	private const float _descriptionRows = 3.4f;

	private const float _descriptionSize = 0.8f;

	private const float _widthFraction = 0.28f;
	private const float _minWidth = 460f;
	private const float _maxWidth = 700f;

	/// <summary>How tall the window is taken to be before it has been drawn once, in rows.</summary>
	private const float _fallbackRows = 14f;

	private const float _maxHeightShare = 0.9f;

	/// <summary>Whether Choose UI Element was pressed and the next click on a HUD window picks it.</summary>
	private bool _choosing;

	private float _contentHeight;

	/// <summary>The setting the pointer was on last, whose description shows under the settings.</summary>
	private string _described;

	private bool _mouseOverWindow;

	public HudTarget Target { get; private set; }

	/// <summary>Whether a HUD window has been picked and its settings show.</summary>
	public bool Editing { get; private set; }

	/// <summary>Whether the next click on a HUD window picks it: after Choose UI Element, and always in the HUD Editor.</summary>
	public bool Choosing => _choosing || Plugin.Instance.Services.AdjustUi.Picks;

	/// <summary>Whether the picked HUD element follows a drag: while its settings show, if it can move.</summary>
	public bool Moves => Edits(Target) && HudWindowEditor.Movable(Target);

	/// <summary>How many pages the carousel has: All HUD and every HUD window.</summary>
	private static int PageCount => Enum.GetValues(typeof(HudTarget)).Length + 1;

	/// <summary>The page shown: 0 for All HUD, else the picked window's, one past its place in the list.</summary>
	private int Page => Editing ? (int)Target + 1 : 0;

	/// <summary>Whether the window of its own is open; in the HUD Editor its content shows there instead.</summary>
	public bool Visible { get; private set; }

	/// <summary>Whether the window can open: only while a hunt is on the HUD, and not in the HUD Editor, which holds it.</summary>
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
		_choosing = false;
		Editing = false;
		_contentHeight = 0f;
	}

	/// <summary>Shows the settings of the HUD window the picker found under a click.</summary>
	public void Pick(HudTarget target)
	{
		Target = target;
		_choosing = false;
		Editing = true;
		_described = null;
		_contentHeight = 0f;
	}

	/// <summary>Closes the window, or ends Quick Edit inside the HUD Editor as that closes.</summary>
	public void Close()
	{
		Visible = false;
		_choosing = false;
		Editing = false;
	}

	/// <summary>Whether the settings of <paramref name="target" /> show, here or in the HUD Editor, framed white.</summary>
	public bool Edits(HudTarget target)
	{
		bool shown = Visible || Plugin.Instance.Services.AdjustUi.Visible;

		return shown && Editing && Target == target;
	}

	/// <summary>
	///     The general settings, and under a line the carousel with the picked window's settings; or the button that
	///     starts choosing one, with Reset All HUD under it; or while choosing, how.
	/// </summary>
	public void DrawPanel(ImGui gui)
	{
		UiFields.Pointed = null;
		HudWindowEditor.DrawGeneral(gui);
		gui.AddSpacing(UiMetrics.Gap(gui));
		UiWidgets.Rule(gui);
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), _windowTitle);
		DrawCarousel(gui);

		if (Editing)
		{
			DrawSettings(gui);
			return;
		}

		if (_choosing)
		{
			DrawChoosing(gui);
			return;
		}

		DrawChoose(gui);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawResetAllHud(gui);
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
		string title = Editing ? HudWindowEditor.Name(Target) : _windowTitle;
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

	/// <summary>Keeps the content's height for the next frame, and at the log level Debug notes each change of it.</summary>
	private void Measured(float height, ImRect rect)
	{
		if (Mathf.Abs(height - _contentHeight) > 0.5f)
		{
			Logger.LogDebug($"QuickEditWindow: content {_contentHeight:F1} -> {height:F1}, window {rect.W:F0}x{rect.H:F0}");
		}

		_contentHeight = height;
	}

	/// <summary>
	///     The content in a column, so it never runs out sideways and only ever scrolls up and down. Says how tall it came out, from its
	///     first row to past its last.
	/// </summary>
	private float DrawNarrowed(ImGui gui)
	{
		float width = UiMetrics.ColumnWidth(gui);

		return DrawAboveBack(gui, () => UiBlock.Draw(gui, width, () => DrawPanel(gui)));
	}

	/// <summary>
	///     Draws <paramref name="content" /> in the window being drawn, and while a HUD window is picked, Back over the
	///     bottom of it, where it stays while the rest scrolls; the content is cut off above it. Says how tall the
	///     content came out.
	/// </summary>
	public float DrawAboveBack(ImGui gui, Func<float> content)
	{
		if (!Editing)
		{
			return content();
		}

		ImRect window = gui.GetWindowContentRect();
		float button = UiMetrics.ButtonHeight(gui);
		float footer = button + gui.Style.Layout.Spacing;
		float height;

		gui.Canvas.PushClipRect(new ImRect(window.X, window.Y + footer, window.W, window.H - footer));

		try
		{
			height = content();
		}
		finally
		{
			gui.Canvas.PopClipRect();
		}

		DrawBack(gui, new ImRect(window.X, window.Y, UiMetrics.ColumnWidth(gui), button));

		return height;
	}

	/// <summary>
	///     The carousel: arrows either side of the page shown, which go round All HUD and every HUD window in
	///     turn, switched-off ones too, since those cannot be clicked on the screen. A click on the page's name drops
	///     down every page to pick one.
	/// </summary>
	private void DrawCarousel(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		float arrow = row.H * _carouselArrowWidth;
		ImRect name = new(row.X + arrow + UiMetrics.Gap(gui), row.Y, row.W - (arrow + UiMetrics.Gap(gui)) * 2f, row.H);
		bool previous = UiWidgets.Button(gui, new ImRect(row.X, row.Y, arrow, row.H), "<");
		bool next = UiWidgets.Button(gui, new ImRect(row.Right - arrow, row.Y, arrow, row.H), ">");

		DrawPages(gui, name);

		if (previous)
		{
			Turn(-1);
			return;
		}

		if (!next)
		{
			return;
		}

		Turn(1);
	}

	/// <summary>The page's name as a dropdown of every page, the shown one marked.</summary>
	private void DrawPages(ImGui gui, ImRect rect)
	{
		uint id = gui.GetNextControlId();

		if (!ImDropdown.BeginDropdown(gui, id, PageName(Page).AsSpan(), rect, _pagesMenu.AsSpan()))
		{
			return;
		}

		try
		{
			ListPages(gui);
		}
		finally
		{
			gui.EndDropdown();
		}
	}

	private void ListPages(ImGui gui)
	{
		int shown = Page;

		for (int page = 0; page < PageCount; page++)
		{
			if (!gui.Menu(PageName(page).AsSpan(), page == shown))
			{
				continue;
			}

			gui.CloseDropdown();
			ShowPage(page);
		}
	}

	/// <summary>"All HUD" for page 0, else the window's name, with "(off)" while it is switched off.</summary>
	private static string PageName(int page)
	{
		if (page == 0)
		{
			return _allHudPage;
		}

		HudTarget target = (HudTarget)(page - 1);
		string name = HudWindowEditor.Name(target);

		return HudWindowEditor.IsOn(target) ? name : $"{name} (off)";
	}

	/// <summary>Turns the carousel <paramref name="step" /> pages on, All HUD being the page before the Hunt Bar.</summary>
	private void Turn(int step)
	{
		ShowPage((Page + step + PageCount) % PageCount);
	}

	/// <summary>All HUD for page 0, else the settings of its HUD window.</summary>
	private void ShowPage(int page)
	{
		if (page == 0)
		{
			Editing = false;
			_contentHeight = 0f;
			return;
		}

		Pick((HudTarget)(page - 1));
	}

	/// <summary>Choose UI Element; in the HUD Editor, which is always choosing, what to click instead.</summary>
	private void DrawChoose(ImGui gui)
	{
		if (Plugin.Instance.Services.AdjustUi.Visible)
		{
			UiText.Paragraph(gui, _choosingText, Color.Style.Text.Default);
			return;
		}

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Bullseye, "Choose UI Element",
			    Color.Style.Action.Resume))
		{
			return;
		}

		_choosing = true;
	}

	/// <summary>What to click, and Cancel.</summary>
	private void DrawChoosing(ImGui gui)
	{
		UiText.Paragraph(gui, _choosingText, Color.Style.Text.Default);

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Back, "Cancel", Color.Style.Action.Restart))
		{
			return;
		}

		_choosing = false;
	}

	/// <summary>
	///     The window's settings, a button that puts them all back, and room at the end for Back, which stands over
	///     it at the bottom of the window.
	/// </summary>
	private void DrawSettings(ImGui gui)
	{
		HudWindowEditor.Draw(gui, Target);
		_described = UiFields.Pointed?.Description ?? _described;
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawDescription(gui);
		DrawResetAll(gui);
		UiMetrics.ButtonRow(gui);
	}

	/// <summary>Back, at the bottom of the window whatever the scroll, which goes back to choosing.</summary>
	private void DrawBack(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Back, "Back", Color.Style.Action.Restart))
		{
			return;
		}

		Editing = false;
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
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Restart,
			    $"Reset {HudWindowEditor.Name(Target)}", Color.Style.Action.Stop))
		{
			return;
		}

		Reset(HudWindowEditor.Entries(Target));
	}

	/// <summary>Puts every HUD setting back, held so a stray click cannot undo a whole setup.</summary>
	private static void DrawResetAllHud(ImGui gui)
	{
		ImRect rect = UiMetrics.ButtonRow(gui);

		if (!UiHold.Button(gui, rect, _resetHudHint,
			    () => UiWidgets.IconButton(gui, rect, UiIcon.Restart, "Reset All HUD", Color.Style.Action.Stop)))
		{
			return;
		}

		Reset(HudWindowEditor.AllEntries());
	}

	private static void Reset(ConfigEntryBase[] entries)
	{
		foreach (ConfigEntryBase entry in entries)
		{
			entry.BoxedValue = entry.DefaultValue;
		}
	}
}
