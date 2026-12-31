using System;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The screen for who is done first in a duel: how far the opponent is, live, with a button to go and watch them while
///     there is something to see.
/// </summary>
public class DuelWaitOverlay(DuelService duel) : IZeepGUIDrawer
{
	/// <summary>Sizes of the panel's rows, in rows of the theme.</summary>
	private const float _titleRows = 1.6f;

	private const float _ruleRows = 0.6f;

	private const float _gapRows = 0.6f;

	private const float _nameRows = 1.5f;

	private const float _barRows = 0.6f;

	private const float _lineRows = 1.1f;

	private const float _buttonRows = 1.6f;

	/// <summary>How many plain lines the panel has: three about the opponent, one about the wait.</summary>
	private const int _lines = 4;

	/// <summary>How many gaps are between its rows.</summary>
	private const int _gaps = 4;

	private const float _panelWidth = 0.7f;

	private const float _padding = 2f;

	private const float _nameSize = 1.3f;

	private const float _countShare = 0.3f;

	private static readonly string _title = UiScreen.Spaced("WAITING FOR YOUR OPPONENT");

	private readonly DuelScreen _screen = new("ATH Duel Wait");

	/// <summary>A made-up wait, or null. Its buttons only close it.</summary>
	public DuelWaitView Preview { get; set; }

	public bool Visible => Preview != null || duel.IsWaiting;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		try
		{
			DuelWaitView view = Preview ?? DuelWaitView.Of(duel);

			_screen.Draw(gui, screen => DrawPanel(gui, screen, view));
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelWaitOverlay: Draw failed: {e.Message}\n{e.StackTrace}");
			Preview = null;
		}
	}

	private void DrawPanel(ImGui gui, ImRect screen, DuelWaitView view)
	{
		float margin = UiMetrics.Margin(gui);
		float row = gui.GetRowHeight();
		float text = gui.Style.Layout.TextSize;
		float pad = margin * _padding;
		float width = UiScreen.Width(screen) * _panelWidth;
		float rows = _titleRows + _ruleRows + _nameRows + _barRows + _lineRows * _lines + _buttonRows + _gapRows * _gaps;
		float height = row * rows + pad * 2f;
		ImRect panel = new(screen.Center.x - width * 0.5f, screen.Center.y - height * 0.5f, width, height);
		UiColumn column = new(panel.WithPadding(pad), row);

		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, margin * 0.5f);
		gui.Canvas.RectOutline(panel, Color.Style.Surface.Outline, 1f, margin * 0.5f);

		UiText.Centre(gui, _title, Color.Zeepkist.Medal.AuthorText, column.Row(_titleRows), text * _titleRows);
		UiScreen.Rule(gui, column.Row(_ruleRows), Color.Zeepkist.Medal.Author);
		column.Space(_gapRows);
		DrawRival(gui, column, view);
		column.Space(_gapRows);
		DrawLine(gui, column.Row(_lineRows), view.Status, Color.Style.Status.Warning);
		column.Space(_gapRows);
		DrawButtons(gui, column.Row(_buttonRows), view);
		ButtonHints.Draw(gui, screen, null, null);
	}

	/// <summary>The opponent's name and medals over a bar, and what they do right now.</summary>
	private static void DrawRival(ImGui gui, UiColumn column, DuelWaitView view)
	{
		DuelEntry rival = view.Rival;
		float size = gui.Style.Layout.TextSize * _nameSize;
		ImRect head = column.Row(_nameRows);
		ImRect name = new(head.X, head.Y, head.W * (1f - _countShare), head.H);
		ImRect bar = column.Row(_barRows);

		UiText.Draw(gui, rival.Name, rival.NameColor, name, UiText.Fit(gui, rival.Name, size, name.W), 0f);
		UiText.Right(gui, view.Count, Color.Zeepkist.Medal.AuthorText, head, size);
		gui.Canvas.Rect(bar, Color.Style.Surface.TileHovered, bar.H * 0.5f);
		DrawShare(gui, bar, view.Share, rival.NameColor);
		column.Space(_gapRows);
		DrawLine(gui, column.Row(_lineRows), $"{rival.Activity} - {rival.LevelName}", rival.ActivityColor);
		DrawLine(gui, column.Row(_lineRows), $"{rival.Attempt} - {rival.Best} - {rival.LevelTime}", Color.Style.Text.Strong);
		DrawLine(gui, column.Row(_lineRows), $"{rival.Clock} - {rival.Lives}", Color.Style.Text.Default);
	}

	private static void DrawShare(ImGui gui, ImRect bar, float share, Color32 color)
	{
		if (share <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(new ImRect(bar.X, bar.Y, Mathf.Max(bar.H, bar.W * share), bar.H), color, bar.H * 0.5f);
	}

	private static void DrawLine(ImGui gui, ImRect row, string text, Color32 color)
	{
		UiText.Centre(gui, text, color, row, UiText.Fit(gui, text, gui.Style.Layout.TextSize, row.W));
	}

	private void DrawButtons(ImGui gui, ImRect row, DuelWaitView view)
	{
		if (view.WatchesIn != null)
		{
			DrawWatch(gui, row);
			return;
		}

		ImRect leave = view.CanSpectate ? UiWidgets.Column(gui, row, 0, 2) : row;

		if (view.CanSpectate && UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Eye, "Spectate",
			    Color.Style.Action.Resume))
		{
			Act(duel.Spectate);
			return;
		}

		if (view.CanSkip)
		{
			DrawSkip(gui, leave);
			return;
		}

		if (!UiHold.Button(gui, leave, "Hold Leave Duel to go without the recap of you both",
			    () => UiWidgets.IconButton(gui, leave, UiIcon.Exit, "Leave Duel", Color.Style.Action.Stop)))
		{
			return;
		}

		Act(duel.LeaveWait);
	}

	/// <summary>The player is about to go back to the host's lobby: not at all, or right now.</summary>
	private void DrawWatch(ImGui gui, ImRect row)
	{
		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Cross, "Stay Here", Color.Style.Action.Stop))
		{
			Act(duel.StayAway);
			return;
		}

		if (!UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Eye, "Watch Now", Color.Style.Action.Resume))
		{
			return;
		}

		Act(duel.Spectate);
	}

	private void DrawSkip(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Trophy, "Show Recap", Color.Style.Action.Skip))
		{
			return;
		}

		Act(duel.SkipWait);
	}

	private void Act(Action action)
	{
		if (Preview != null)
		{
			Preview = null;
			return;
		}

		action();
	}
}
