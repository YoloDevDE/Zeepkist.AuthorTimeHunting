using System;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     What the HUD Editor has under its general settings: the HUD one element at a time. A click on one on the screen, or the
///     carousel, shows its settings, and it is framed white, so each change is seen as it is made. Back goes back to all of
///     them. The settings hardly anybody needs are behind More.
/// </summary>
public class HudEditorPanel
{
	private const string _heading = "HUD Elements";

	private const string _choosingText = "Click a HUD element to set it up, or drag it: the Hunt Bar, the Level Card, the " +
	                                     "Medals, the Splits, the Stopwatch, the game's level name or its live ranking.";

	private const string _allHudPage = "All HUD";

	/// <summary>Imui's name for the carousel's dropdown.</summary>
	private const string _pagesMenu = "HUD Pages";

	/// <summary>How wide each carousel arrow is, in row heights.</summary>
	private const float _carouselArrowWidth = 1.4f;

	private const string _resetHudHint = "Hold Reset All HUD to put the whole HUD back";

	private const string _nothingPointed = "Point at a setting to read what it does.";

	private const float _headingRows = 1f;

	/// <summary>How tall the room for the pointed setting's description is, in rows, and how big its text is.</summary>
	private const float _descriptionRows = 3.4f;

	private const float _descriptionSize = 0.8f;

	/// <summary>The setting the pointer was on last, whose description shows under the settings.</summary>
	private string _described;

	/// <summary>Whether the settings behind More show too.</summary>
	private bool _more;

	public HudTarget Target { get; private set; }

	/// <summary>Whether a HUD window has been picked and its settings show.</summary>
	public bool Editing { get; private set; }

	/// <summary>Whether the picked HUD element follows a drag: while its settings show, if it can move.</summary>
	public bool Moves => Edits(Target) && HudWindowEditor.Movable(Target);

	/// <summary>How many pages the carousel has: All HUD and every HUD window.</summary>
	private static int PageCount => Enum.GetValues(typeof(HudTarget)).Length + 1;

	/// <summary>The page shown: 0 for All HUD, else the picked window's, one past its place in the list.</summary>
	private int Page => Editing ? (int)Target + 1 : 0;

	/// <summary>Back to all elements, as the HUD Editor closes.</summary>
	public void Close()
	{
		Editing = false;
		_more = false;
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
	///     The general settings, and under a line the carousel with the picked element's settings, or how to pick one with Reset
	///     All HUD under it.
	/// </summary>
	public void DrawPanel(ImGui gui)
	{
		UiFields.Pointed = null;
		HudWindowEditor.DrawGeneral(gui);
		gui.AddSpacing(UiMetrics.Gap(gui));
		UiWidgets.Rule(gui);
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), _heading);
		DrawCarousel(gui);

		if (Editing)
		{
			DrawSettings(gui);
			return;
		}

		UiText.Paragraph(gui, _choosingText, Color.Style.Text.Default);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawResetAllHud(gui);
	}

	/// <summary>Whether <paramref name="target" /> is the element being set up, framed white.</summary>
	public bool Edits(HudTarget target)
	{
		return Plugin.Instance.Services.AdjustUi.Visible && Editing && Target == target;
	}

	/// <summary>Shows the settings of the HUD window the picker found under a click.</summary>
	public void Pick(HudTarget target)
	{
		Target = target;
		Editing = true;
		_described = null;
	}

	/// <summary>Puts every HUD setting back, held so a stray click cannot undo a whole setup.</summary>
	private static void DrawResetAllHud(ImGui gui)
	{
		ImRect rect = UiMetrics.ButtonRow(gui);

		if (!UiHold.Button(
			    gui,
			    rect,
			    _resetHudHint,
			    () => UiWidgets.IconButton(gui, rect, UiIcon.Restart, "Reset All HUD", Color.Style.Action.Stop)
		    ))
		{
			return;
		}

		HudWindowEditor.Reset(HudWindowEditor.AllEntries());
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

	/// <summary>Back, at the bottom of the window whatever the scroll, which goes back to choosing.</summary>
	private void DrawBack(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Back, "Back", Color.Style.Action.Restart))
		{
			return;
		}

		Editing = false;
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

	/// <summary>What the setting the pointer was on last does, in room of a fixed height so the window keeps its size.</summary>
	private void DrawDescription(ImGui gui)
	{
		float size = gui.Style.Layout.TextSize * _descriptionSize;

		UiText.Wrapped(gui, _described ?? _nothingPointed, Color.Style.Text.Muted, UiMetrics.Row(gui, _descriptionRows), size);
	}

	/// <summary>The button for the settings hardly anybody needs, and those while it is on. Nothing for an element without any.</summary>
	private void DrawMore(ImGui gui)
	{
		if (!HudWindowEditor.Movable(Target))
		{
			return;
		}

		gui.AddSpacing(UiMetrics.Gap(gui));

		if (UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Sliders, _more ? "Less" : "More", Color.Style.Action.Skip))
		{
			_more = !_more;
		}

		if (!_more)
		{
			return;
		}

		HudWindowEditor.DrawMore(gui, Target);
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

	private void DrawResetAll(ImGui gui)
	{
		if (!UiWidgets.IconButton(
			    gui,
			    UiMetrics.ButtonRow(gui),
			    UiIcon.Restart,
			    $"Reset {HudWindowEditor.Name(Target)}",
			    Color.Style.Action.Stop
		    ))
		{
			return;
		}

		HudWindowEditor.Reset(HudWindowEditor.Entries(Target));
	}

	/// <summary>
	///     The element's settings, the ones behind More, a button that puts them all back, and room at the end for Back, which
	///     stands over it at the bottom of the window.
	/// </summary>
	private void DrawSettings(ImGui gui)
	{
		HudWindowEditor.Draw(gui, Target);
		DrawMore(gui);
		_described = UiFields.Pointed?.Description ?? _described;
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawDescription(gui);
		DrawResetAll(gui);
		UiMetrics.ButtonRow(gui);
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

	/// <summary>All HUD for page 0, else the settings of its HUD window.</summary>
	private void ShowPage(int page)
	{
		if (page == 0)
		{
			Editing = false;
			return;
		}

		Pick((HudTarget)(page - 1));
	}

	/// <summary>Turns the carousel <paramref name="step" /> pages on, All HUD being the page before the Hunt Bar.</summary>
	private void Turn(int step)
	{
		ShowPage((Page + step + PageCount) % PageCount);
	}
}
