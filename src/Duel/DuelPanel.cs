using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The window before a duel: the challenger picks an opponent from the lobby and waits for the answer, the challenged
///     player sees the rules and says yes or no.
/// </summary>
public class DuelPanel(DuelService duel) : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Duel";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoCloseButton;

	private const float _widthFraction = 0.29f;

	private const float _minWidth = 420f;

	private const float _maxWidth = 600f;

	/// <summary>The rows the window is tall before it has measured what it holds.</summary>
	private const float _fallbackRows = 8f;

	/// <summary>Name, Challenge.</summary>
	private static readonly float[] _playerColumns = [0.6f, 0.4f];

	private float _contentHeight;

	private bool _mouseOverWindow;

	/// <summary>What the window showed last frame, so the focus starts anew on another question.</summary>
	private DuelPhase _shown;

	public bool Visible => duel.Phase is DuelPhase.Choosing or DuelPhase.Waiting or DuelPhase.Asked or DuelPhase.Accepted;

	/// <summary>A challenge can come in the middle of a level, so it only takes the controller once the game is paused.</summary>
	public bool OwnsController =>
		duel.Phase is DuelPhase.Choosing or DuelPhase.Waiting ||
		(duel.Phase == DuelPhase.Asked && GameStateObserver.IsGamePaused);

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			_shown = duel.Phase;
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelPanel: Draw failed, calling the duel off: {e.Message}\n{e.StackTrace}");
			duel.Cancel();
		}
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height, ImWindowAnchor.MiddleRight);
		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawFocused(gui);
			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The controller only moves through the window while the window has it.</summary>
	private void DrawFocused(ImGui gui)
	{
		if (!OwnsController)
		{
			DrawContent(gui);
			return;
		}

		if (_shown != duel.Phase)
		{
			_shown = duel.Phase;
			UiFocus.Reset();
		}

		UiFocus.Begin(gui);

		try
		{
			DrawContent(gui);
		}
		finally
		{
			UiFocus.End(gui);
		}
	}

	private void DrawContent(ImGui gui)
	{
		switch (duel.Phase)
		{
			case DuelPhase.Choosing:
				DrawPlayers(gui);
				break;
			case DuelPhase.Asked:
				DrawChallenge(gui);
				break;
			default:
				DrawWaiting(gui);
				break;
		}
	}

	private void DrawPlayers(ImGui gui)
	{
		List<ZeepkistNetworkPlayer> others = (ZeepkistNetwork.PlayerList ?? []).Where(player => !player.IsLocal).ToList();

		gui.Separator("WHO DO YOU CHALLENGE?".AsSpan());

		if (others.Count == 0)
		{
			UiText.Paragraph(gui, "Nobody else is in this lobby yet.", Color.Style.Text.Muted);
		}

		foreach (ZeepkistNetworkPlayer player in others)
		{
			DrawPlayer(gui, UiMetrics.ButtonRow(gui), player);
		}

		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawCancel(gui);
	}

	private void DrawPlayer(ImGui gui, ImRect row, ZeepkistNetworkPlayer player)
	{
		UiText.Left(gui, player.GetTaggedUsername(), UiText.Default(gui), UiWidgets.Cell(row, _playerColumns, 0));

		// The list is still being drawn once someone in it is challenged.
		if (!UiWidgets.IconButton(gui, UiWidgets.Cell(row, _playerColumns, 1), UiIcon.People, "Challenge",
			    Color.Style.Action.Resume) || duel.Phase != DuelPhase.Choosing)
		{
			return;
		}

		duel.Challenge(player);
	}

	private void DrawWaiting(ImGui gui)
	{
		string name = duel.Rivals.Count == 0 ? "" : duel.Rivals[0].Name;

		gui.Separator("DUEL".AsSpan());
		UiText.Paragraph(gui, duel.Phase == DuelPhase.Accepted ? $"Connecting to {name}..." : $"Waiting for {name} to answer...",
			UiText.Default(gui));
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawCancel(gui);
	}

	private void DrawCancel(ImGui gui)
	{
		bool pressed = UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Back, "Cancel", Color.Style.Action.Stop);

		if (!pressed && !(OwnsController && UiFocus.Cancelled))
		{
			return;
		}

		duel.Cancel();
	}

	private void DrawChallenge(ImGui gui)
	{
		gui.Separator("DUEL".AsSpan());
		UiText.Paragraph(gui, $"{duel.Rivals[0].Name} challenges you!", Color.Style.Text.Strong);
		DrawRules(gui, duel.Rules);
		UiText.Paragraph(gui, "Same levels, each of you in a lobby of your own.", Color.Style.Text.Muted);
		UiText.Paragraph(gui, "Type /ath duel accept in the chat, or pause the game to answer with the controller.",
			Color.Style.Text.Muted);
		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect row = UiMetrics.ButtonRow(gui);
		bool declined = UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Cross, "Decline",
			Color.Style.Action.Stop);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Check, "Accept", Color.Style.Action.Resume))
		{
			duel.Accept();
			return;
		}

		if (!declined)
		{
			return;
		}

		duel.Decline();
	}

	private static void DrawRules(ImGui gui, RunSettings rules)
	{
		UiWidgets.BeginLines(gui);
		UiWidgets.Line(gui, "Target", rules.GoalName, Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Ends After", EndOf(rules), Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Time", rules.Timed ? GamemodeRules.Span(rules.DurationMs) : "No Limit", Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Free Skips", rules.FreeSkips.ToString(), Color.Style.Text.Strong);
		gui.EndTable();
	}

	private static string EndOf(RunSettings rules)
	{
		if (rules.EndTargets > 0)
		{
			return $"{rules.EndTargets} medals";
		}

		return rules.EndLevels > 0 ? $"{rules.EndLevels} levels" : "The time";
	}
}
