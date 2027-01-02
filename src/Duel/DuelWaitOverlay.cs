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

	private const string _goingBack = "Going back to";

	private const string _lobbyOf = "'s Lobby";

	/// <summary>The space between two words, in heights of the text.</summary>
	private const float _wordSpace = 0.3f;

	private static readonly string _title = UiScreen.Spaced("WAITING FOR YOUR OPPONENT");

	private readonly DuelScreen _screen = new("ATH Duel Wait");

	private readonly UiFoldedWindow _small = new("ATH Duel Wait Folded", UiIcon.Hourglass, 5.5f);

	private bool _folded;

	/// <summary>A made-up wait, or null. Its buttons only close it.</summary>
	public DuelWaitView Preview { get; set; }

	public bool Visible => Preview != null || duel.IsWaiting || duel.GoesBack;

	/// <summary>Whether it covers the screen. Escape folds it into a small button.</summary>
	public bool Open => Visible && !_folded;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			_folded = false;
			return;
		}

		try
		{
			DuelWaitView view = Preview ?? DuelWaitView.Of(duel);

			if (_folded && !view.GoesBack)
			{
				Unfold(_small.Clicked(gui, "Waiting"));
				return;
			}

			if (Input.GetKeyDown(KeyCode.Escape))
			{
				StepBack(view);
				return;
			}

			_folded = false;
			Draw(gui, view);
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelWaitOverlay: Draw failed: {e.Message}\n{e.StackTrace}");
			Preview = null;
		}
	}

	private static void DrawLine(ImGui gui, ImRect row, string text, Color32 color)
	{
		UiText.Centre(gui, text, color, row, UiText.Fit(gui, text, gui.Style.Layout.TextSize, row.W));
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

	private void Act(Action action)
	{
		if (Preview != null)
		{
			Preview = null;
			return;
		}

		action();
	}

	/// <summary>The way back to the host leaves the last finish in sight.</summary>
	private void Draw(ImGui gui, DuelWaitView view)
	{
		if (view.GoesBack)
		{
			_screen.Draw(gui, Color.clear, screen => DrawReturn(gui, screen, view.Rival));
			return;
		}

		_screen.Draw(gui, Color.Style.Surface.Shade, screen => DrawPanel(gui, screen, view));
	}

	private void DrawButtons(ImGui gui, ImRect row, DuelWaitView view)
	{
		ImRect leave = view.CanSpectate ? UiWidgets.Column(gui, row, 0, 2) : row;

		if (view.CanSpectate && UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, row, 1, 2),
			    UiIcon.Eye,
			    "Spectate",
			    Color.Style.Action.Resume
		    ))
		{
			Act(duel.Spectate);
			return;
		}

		if (view.CanSkip)
		{
			DrawSkip(gui, leave);
			return;
		}

		if (!UiHold.Button(
			    gui,
			    leave,
			    "Hold Leave Duel to go without the recap of you both",
			    () => UiWidgets.IconButton(gui, leave, UiIcon.Exit, "Leave Duel", Color.Style.Action.Stop)
		    ))
		{
			return;
		}

		Act(duel.LeaveWait);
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
		ButtonHints.Draw(gui, screen, null, UiFocus.PadInUse ? null : "Hide");
	}

	/// <summary>"Going back to Akane's Lobby" in the middle of the screen, with the name in its chat color.</summary>
	private void DrawReturn(ImGui gui, ImRect screen, DuelEntry host)
	{
		float row = gui.GetRowHeight();
		float margin = UiMetrics.Margin(gui);
		float size = gui.Style.Layout.TextSize * _titleRows;
		float space = size * _wordSpace;
		float text = UiText.Width(gui, _goingBack, size) + space + UiText.Width(gui, host.Name, size) +
		             UiText.Width(gui, _lobbyOf, size);
		float pad = margin * _padding;
		float height = row * (_titleRows + _gapRows + _buttonRows) + pad * 2f;
		ImRect panel = new(screen.Center.x - text * 0.5f - pad, screen.Center.y - height * 0.5f, text + pad * 2f, height);
		UiColumn column = new(panel.WithPadding(pad), row);
		ImRect line = column.Row(_titleRows);

		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, margin * 0.5f);

		float x = UiText.Run(gui, _goingBack, Color.Style.Text.Strong, line, line.X, size) + space;

		x = UiText.Run(gui, host.Name, host.NameColor, line, x, size);
		UiText.Run(gui, _lobbyOf, Color.Style.Text.Strong, line, x, size);
		column.Space(_gapRows);

		if (!UiWidgets.IconButton(gui, column.Row(_buttonRows), UiIcon.Cross, "Stay Here", Color.Style.Action.Skip))
		{
			return;
		}

		Act(duel.StayAway);
	}

	private void DrawSkip(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Trophy, "Show Recap", Color.Style.Action.Skip))
		{
			return;
		}

		Act(duel.SkipWait);
	}

	/// <summary>Escape stays here instead of going back to the host, and puts the wait away without leaving the duel.</summary>
	private void StepBack(DuelWaitView view)
	{
		if (view.GoesBack)
		{
			Act(duel.StayAway);
			return;
		}

		Act(() => _folded = true);
	}

	private void Unfold(bool clicked)
	{
		if (!clicked)
		{
			return;
		}

		_folded = false;
		Plugin.Instance.Services.PauseMenu.Close();
	}
}
