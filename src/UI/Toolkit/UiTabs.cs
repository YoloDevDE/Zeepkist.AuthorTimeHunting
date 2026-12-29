using System;
using System.Collections.Generic;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Tabs like a folder's over a page: the open one grows into the folder the page's rows sit in, the others stand
///     behind it, paler. The mouse clicks them; the controller and the keyboard never land on them but page through
///     them with LB and RB or Q and E, round from the last to the first.
/// </summary>
public class UiTabs
{
	/// <summary>How see-through a closed tab is, and one under the pointer, as a share of the folder's own.</summary>
	private const float _closedShare = 0.45f;

	private const float _hoveredShare = 0.7f;

	/// <summary>How big the dot on a marked tab is, and how far it sits from the corner, as a share of the tab's height.</summary>
	private const float _markSize = 0.2f;

	private const float _markInset = 0.32f;

	/// <summary>How tall the folder was last frame, so it stands behind the rows before they are drawn.</summary>
	private float _folderHeight;

	/// <summary>Where the folder starts: the top of the rows, right under the tabs.</summary>
	private float _folderTop;

	/// <summary>Draws the tabs, the last thing in the page's fixed header. A <paramref name="marked" /> one has a dot.</summary>
	/// <returns>The tab open from now on.</returns>
	public T Bar<T>(ImGui gui, IReadOnlyList<T> tabs, T open, Func<T, string> name,
		Func<T, bool> marked)
	{
		float pad = Pad(gui);
		ImRect line = gui.AddLayoutRect(gui.GetLayoutWidth(), UiMetrics.ButtonHeight(gui));
		ImRect row = new(line.X - pad, line.Y, line.W + pad * 2f, line.H);
		int index = Math.Max(0, IndexOf(tabs, open));
		int picked = (index + UiFocus.Tab + tabs.Count) % tabs.Count;

		UiFocus.Listen(UiHotkey.Shoulders, "Tabs");
		for (int tab = 0; tab < tabs.Count; tab++)
		{
			ImRect rect = UiWidgets.Column(gui, row, tab, tabs.Count);

			picked = DrawTab(gui, rect, name(tabs[tab]), tab == index) ? tab : picked;
			DrawMark(gui, rect, marked(tabs[tab]));
		}

		return Open(tabs, index, picked);
	}

	/// <summary>Draws the folder behind the rows that follow. Call it before the first and <see cref="End" /> after the last.</summary>
	public void Begin(ImGui gui)
	{
		float pad = Pad(gui);
		ImRect top = gui.AddLayoutRect(gui.GetLayoutWidth(), pad);

		_folderTop = top.Top;
		DrawFolder(gui, new ImRect(top.X - pad, top.Top - _folderHeight, top.W + pad * 2f, _folderHeight));
	}

	/// <summary>The folder ends a little under the last row drawn since <see cref="Begin" />.</summary>
	public void End(ImGui gui)
	{
		float pad = Pad(gui);

		_folderHeight = _folderTop - gui.Layout.GetContentRect().Y + pad;
		gui.AddSpacing(pad);
	}

	/// <summary>The room between the folder's edge and its rows.</summary>
	private static float Pad(ImGui gui)
	{
		return UiMetrics.Gap(gui) * 0.5f;
	}

	/// <summary>The folder under the tabs, square where the first tab grows out of it.</summary>
	private static void DrawFolder(ImGui gui, ImRect folder)
	{
		float radius = UiMetrics.ButtonHeight(gui) * 0.3f;

		gui.Canvas.Rect(folder, Color.Style.Surface.Panel, new ImRectRadius(0f, radius, radius, radius));
	}

	/// <summary>
	///     A tab, round at the top. The open one is the folder's color with the author purple along its top; the
	///     others are paler, a little less so under the pointer.
	/// </summary>
	/// <returns>True when it was clicked.</returns>
	private static bool DrawTab(ImGui gui, ImRect rect, string label, bool open)
	{
		uint id = gui.GetNextControlId();
		bool hovered = rect.Contains(gui.Input.MousePosition);
		float radius = rect.H * 0.3f;
		float size = UiText.Fit(gui, label, gui.Style.Layout.TextSize, rect.W * 0.95f);
		Color32 panel = Color.Style.Surface.Panel;

		UiSounds.Add(id);

		bool clicked = gui.InvisibleButton(id, rect);

		if (open)
		{
			gui.Canvas.Rect(rect, panel, new ImRectRadius(radius, radius));
			gui.Canvas.Rect(new ImRect(rect.X + radius, rect.Top - 2f, rect.W - radius * 2f, 2f),
				Color.Zeepkist.Medal.Author);
			UiText.Draw(gui, label, Color.Style.Text.Strong, rect, size, 0.5f);

			return clicked;
		}

		float share = hovered ? _hoveredShare : _closedShare;

		gui.Canvas.Rect(rect, new Color32(panel.r, panel.g, panel.b, (byte)(panel.a * share)),
			new ImRectRadius(radius, radius));
		UiText.Draw(gui, label, hovered ? Color.Style.Text.Default : Color.Style.Text.Muted, rect,
			size, 0.5f);

		return clicked;
	}

	private static void DrawMark(ImGui gui, ImRect rect, bool marked)
	{
		if (!marked)
		{
			return;
		}

		float inset = rect.H * _markInset;

		gui.Canvas.Circle(new Vector2(rect.Right - inset, rect.Top - inset), rect.H * _markSize * 0.5f,
			Color.Style.Status.Close);
	}

	/// <summary>A tab changed by LB or RB also takes the focus to its first row.</summary>
	private static T Open<T>(IReadOnlyList<T> tabs, int index, int picked)
	{
		if (picked == index)
		{
			return tabs[index];
		}

		if (UiFocus.Tab != 0)
		{
			UiFocus.FocusNext();
		}

		return tabs[picked];
	}

	private static int IndexOf<T>(IReadOnlyList<T> tabs, T open)
	{
		for (int tab = 0; tab < tabs.Count; tab++)
		{
			if (EqualityComparer<T>.Default.Equals(tabs[tab], open))
			{
				return tab;
			}
		}

		return -1;
	}
}
