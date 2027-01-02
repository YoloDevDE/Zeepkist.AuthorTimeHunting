using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     The Animation Test, for Devmode: a button for every animation, on the HUD Editor's made-up hunt but without
///     anything to edit. It makes room while what plays covers the screen.
/// </summary>
public class AnimationTestWindow(ModServices services) : IZeepGUIDrawer
{
	private const string _windowTitle = "Animation Test";

	private const string _intro = "Every button plays its animation from the start, with sound. Nothing is sent or saved.";

	private const float _widthFraction = 0.26f;

	private const float _minWidth = 440f;

	private const float _maxWidth = 620f;

	/// <summary>How tall the window is taken to be before it has been drawn once, in rows.</summary>
	private const float _fallbackRows = 16f;

	private const int _columns = 3;

	/// <summary>How tall a button of the deck is, in buttons.</summary>
	private const float _tileButtons = 1.6f;

	private static readonly AnimationGroup[] _groups = (AnimationGroup[])Enum.GetValues(typeof(AnimationGroup));

	private float _contentHeight;

	private AnimationGroup _group;

	private bool _mouseOverWindow;

	public AnimationDeck Deck { get; } = new(services);

	private bool Open => services.AdjustUi.Visible && services.AdjustUi.Testing;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Open)
		{
			return;
		}

		bool covered = Deck.CoversScreen;

		Deck.Tick();

		if (covered || Deck.CoversScreen || Developer.Photographing)
		{
			return;
		}

		if (UiEscape.Pressed(gui))
		{
			services.AdjustUi.Finish();
			return;
		}

		try
		{
			DrawWithoutBar(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"AnimationTestWindow: Draw failed: {e.Message}\n{e.StackTrace}");
		}
	}

	private static UiIcon IconOf(AnimationGroup group)
	{
		return group switch
		{
			AnimationGroup.HuntBar => UiIcon.Stopwatch,
			AnimationGroup.Level => UiIcon.Flag,
			AnimationGroup.Finish => UiIcon.Check,
			AnimationGroup.Cards => UiIcon.Layers,
			AnimationGroup.Recap => UiIcon.Trophy,
			AnimationGroup.Multiplayer => UiIcon.People,
			AnimationGroup.Duel => UiIcon.Lightning,
			_ => UiIcon.Compass,
		};
	}

	private static string NameOf(AnimationGroup group)
	{
		return group == AnimationGroup.HuntBar ? "Hunt Bar" : group.ToString();
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height, ImWindowAnchor.BottomRight);
		bool open = true;
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, ImWindowFlag.NoResizing);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			_contentHeight = UiBlock.Draw(gui, UiMetrics.ColumnWidth(gui), () => DrawContent(gui));
		}
		finally
		{
			gui.EndWindow();
		}

		if (open)
		{
			return;
		}

		services.AdjustUi.Finish();
	}

	private void DrawContent(ImGui gui)
	{
		UiText.Paragraph(gui, _intro, Color.Style.Text.Muted);
		DrawControls(gui, UiMetrics.ButtonRow(gui));
		DrawTogether(gui, UiMetrics.ButtonRow(gui));
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawGroups(gui);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawDeck(gui, Deck.Entries.Where(entry => entry.Group == _group).ToList());
	}

	private void DrawControls(ImGui gui, ImRect row)
	{
		string label = Deck.Last == null ? "Replay Last" : $"Replay {Deck.Last.Label}";

		if (UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, row, 0, 2),
			    UiIcon.Repeat,
			    label,
			    Color.Style.Action.Resume,
			    Deck.Last != null
		    ))
		{
			Deck.Play(Deck.Last);
		}

		if (!UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Stop, "Stop Animation", Color.Style.Action.Stop))
		{
			return;
		}

		Deck.Stop();
	}

	private void DrawDeck(ImGui gui, List<AnimationEntry> entries)
	{
		float height = UiMetrics.ButtonHeight(gui) * _tileButtons;
		ImRect row = default;

		for (int index = 0; index < entries.Count; index++)
		{
			row = index % _columns == 0 ? UiMetrics.CardRow(gui, height) : row;

			DrawEntry(gui, UiWidgets.CardColumn(gui, row, index % _columns, _columns), entries[index]);
		}
	}

	private void DrawEntry(ImGui gui, ImRect rect, AnimationEntry entry)
	{
		Color32 accent = entry == Deck.Last ? Color.Style.Action.Resume : Color.Style.Action.Skip;

		if (!UiWidgets.IconTile(gui, rect, entry.Icon, entry.Label, accent, true))
		{
			return;
		}

		Deck.Play(entry);
	}

	private void DrawGroup(ImGui gui, ImRect rect, AnimationGroup group)
	{
		Color32 accent = group == _group ? Color.Style.Action.Restart : Color.Style.Action.Off;

		if (!UiWidgets.IconButton(gui, rect, IconOf(group), NameOf(group), accent))
		{
			return;
		}

		_group = group;
	}

	/// <summary>The groups to switch between, the open one lit.</summary>
	private void DrawGroups(ImGui gui)
	{
		ImRect row = default;

		for (int index = 0; index < _groups.Length; index++)
		{
			row = index % _columns == 0 ? UiMetrics.ButtonRow(gui) : row;

			DrawGroup(gui, UiWidgets.Column(gui, row, index % _columns, _columns), _groups[index]);
		}
	}

	private void DrawTogether(ImGui gui, ImRect row)
	{
		string label = Deck.Together ? "Plays Together: On" : "Plays Together: Off";
		Color32 accent = Deck.Together ? Color.Style.Action.Resume : Color.Style.Action.Off;

		if (!UiWidgets.IconButton(gui, row, UiIcon.Layers, label, accent))
		{
			return;
		}

		Deck.Together = !Deck.Together;
	}

	/// <summary>A scroll bar coming and going would change the width, and with it the height, every frame.</summary>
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
}
