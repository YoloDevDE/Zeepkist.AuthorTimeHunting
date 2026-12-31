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
///     The window around a duel: the challenger waits for an opponent and picks them, the challenged player sees the rules
///     and says yes or no, and after the duel it counts down to what happens next.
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

	/// <summary>The player pressed B, so the controller is back with the pause menu until the game is paused again.</summary>
	private bool _released;

	/// <summary>The frame B was pressed in. It must not close the pause menu as well.</summary>
	private int _releasedFrame = -1;

	/// <summary>What the window showed last frame, so the focus starts anew on another question.</summary>
	private DuelPhase _shown;

	private DuelView _view = new();

	/// <summary>A made-up state to show in place of the duel's, or null. Its buttons only close it.</summary>
	public DuelView Preview { get; set; }

	public bool Visible => _view.Asks || _view.IsPausing;

	/// <summary>
	///     The window never takes the controls of a race. With the controller it can be used while the game is paused, until
	///     B gives the pause menu back; the mouse always works on both.
	/// </summary>
	public bool OwnsController =>
		(_view.Asks && GameStateObserver.IsGamePaused && UiFocus.PadInUse && !_released &&
		 !Plugin.Instance.Services.Recap.Visible)
		|| Time.frameCount == _releasedFrame;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);
		_view = Preview ?? DuelView.Of(duel);

		if (!GameStateObserver.IsGamePaused)
		{
			_released = false;
		}

		if (!Visible)
		{
			_shown = _view.Phase;
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelPanel: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Act(Close);
		}
	}

	/// <summary>Does what a button says, which for a made-up state is only to close the window.</summary>
	private void Act(Action action)
	{
		if (Preview != null)
		{
			Preview = null;
			return;
		}

		action();
	}

	/// <summary>Before a duel it is called off, in one the question is dropped, after one the player stays where they are.</summary>
	private void Close()
	{
		duel.Controls.TakeBack();
		duel.Controls.Answer(false);

		if (_view.IsBefore)
		{
			duel.Cancel();
			return;
		}

		duel.Stay();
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

		if (_shown != _view.Phase)
		{
			_shown = _view.Phase;
			UiFocus.Reset();
		}

		UiFocus.Begin(gui);

		try
		{
			Release();
			DrawContent(gui);
		}
		finally
		{
			UiFocus.End(gui);
		}
	}

	private void Release()
	{
		if (!UiFocus.Cancelled)
		{
			return;
		}

		_released = true;
		_releasedFrame = Time.frameCount;
	}

	private void DrawContent(ImGui gui)
	{
		if (_view.Vote != null)
		{
			DrawVote(gui, _view.Vote);
			DrawControllerHint(gui);
			return;
		}

		if (_view.IsPausing)
		{
			DrawPause(gui);
			return;
		}

		switch (_view.Phase)
		{
			case DuelPhase.Choosing:
				DrawPlayers(gui);
				break;
			case DuelPhase.Asked:
				DrawChallenge(gui);
				break;
			case DuelPhase.Waiting or DuelPhase.Accepted:
				DrawWaiting(gui);
				break;
			case DuelPhase.Decided when _view.PlaysOn:
				DrawAfter(gui,
					$"You can still take this level's medal. In {_view.ClosesIn}s your attempt becomes the last one.",
					"Continue Level", "Back to Lobby");
				break;
			case DuelPhase.Decided:
				DrawAfter(gui, $"Your hunt ends in {_view.ClosesIn}s.", "Keep Hunting", "End Hunt");
				break;
			case DuelPhase.Returning:
				DrawAfter(gui, $"Back to the lobby you met in in {_view.ClosesIn}s.", "Stay Here", "Go Now");
				break;
		}

		DrawControllerHint(gui);
	}

	private void DrawVote(ImGui gui, DuelVote vote)
	{
		gui.Separator("DUEL".AsSpan());

		if (vote.Own)
		{
			DrawOwnVote(gui, vote);
			return;
		}

		UiText.Paragraph(gui, $"{_view.Rival} asks {DuelControls.Words(vote.Ask)}.", Color.Style.Text.Strong);
		UiText.Paragraph(gui, $"No answer in {_view.VoteLeft}s is a no. /ath duel accept says yes too.",
			Color.Style.Text.Muted);
		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect row = UiMetrics.ButtonRow(gui);
		bool declined = UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Cross, "Decline",
			Color.Style.Action.Stop);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Check, "Agree", Color.Style.Action.Resume))
		{
			Act(() => duel.Controls.Answer(true));
			return;
		}

		if (!declined)
		{
			return;
		}

		Act(() => duel.Controls.Answer(false));
	}

	/// <summary>Waiting for the answer. Who wants to end the duel can also give it up without one.</summary>
	private void DrawOwnVote(ImGui gui, DuelVote vote)
	{
		UiText.Paragraph(gui, $"You ask {_view.Rival} {DuelControls.Words(vote.Ask).Replace("their", "your")}.",
			Color.Style.Text.Strong);
		UiText.Paragraph(gui, $"Waiting for the answer, {_view.VoteLeft}s left.", Color.Style.Text.Muted);
		gui.AddSpacing(UiMetrics.Gap(gui));

		bool ends = vote.Ask == DuelAsk.End;
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect back = ends ? UiWidgets.Column(gui, row, 0, 2) : row;

		if (UiWidgets.IconButton(gui, back, UiIcon.Undo, "Take It Back", Color.Style.Action.Skip))
		{
			Act(duel.Controls.TakeBack);
			return;
		}

		if (!ends || !UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Stop, "Give Up Duel",
			    Color.Style.Action.Stop))
		{
			return;
		}

		Act(duel.Controls.GiveUp);
	}

	private void DrawPause(ImGui gui)
	{
		gui.Separator("PAUSE".AsSpan());
		UiText.Paragraph(gui, $"You both take a break, {_view.PauseLeft}s left.", Color.Style.Text.Strong);
		UiText.Paragraph(gui, "It ends for both of you when one of you goes on. This is all the pause the duel has.",
			Color.Style.Text.Muted);
	}

	private void DrawPlayers(ImGui gui)
	{
		List<ZeepkistNetworkPlayer> others = (ZeepkistNetwork.PlayerList ?? []).Where(player => !player.IsLocal).ToList();

		gui.Separator("WHO DO YOU CHALLENGE?".AsSpan());
		DrawNote(gui);

		if (others.Count == 0)
		{
			UiText.Paragraph(gui, "Waiting for your opponent.", Color.Style.Text.Strong);
			UiText.Paragraph(gui, "Send them the room ID. Once they are in this lobby, you challenge them here.",
				Color.Style.Text.Muted);
		}

		foreach (ZeepkistNetworkPlayer player in others)
		{
			DrawPlayer(gui, UiMetrics.ButtonRow(gui), player);
		}

		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect row = UiMetrics.ButtonRow(gui);

		DrawCancel(gui, UiWidgets.Column(gui, row, 0, 2));
		DrawCopy(gui, UiWidgets.Column(gui, row, 1, 2));
	}

	/// <summary>Why nothing came of the last challenge.</summary>
	private void DrawNote(ImGui gui)
	{
		if (_view.Note == null)
		{
			return;
		}

		UiText.Paragraph(gui, _view.Note, Color.Style.Status.Warning);
		gui.AddSpacing(UiMetrics.Gap(gui));
	}

	/// <summary>The ID itself stays off the screen, as a stream would show it to everyone.</summary>
	private static void DrawCopy(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Copy, "Copy Room ID", Color.Style.Action.Skip))
		{
			return;
		}

		GUIUtility.systemCopyBuffer = GameStateObserver.LobbyId;
		FrogNotification.Success("Room ID copied");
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
		gui.Separator("DUEL".AsSpan());
		UiText.Paragraph(gui, WaitingText(),
			UiText.Default(gui));
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawCancel(gui, UiMetrics.ButtonRow(gui));
	}

	private string WaitingText()
	{
		if (_view.Phase == DuelPhase.Accepted)
		{
			return $"Connecting to {_view.Rival}...";
		}

		return $"Waiting for {_view.Rival} to answer...";
	}

	private void DrawCancel(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Cross, "Cancel Duel", Color.Style.Action.Stop))
		{
			return;
		}

		Act(duel.Cancel);
	}

	private void DrawChallenge(ImGui gui)
	{
		gui.Separator("DUEL".AsSpan());
		UiText.Paragraph(gui, $"{_view.Rival} challenges you!", Color.Style.Text.Strong);
		DrawRules(gui, _view.Rules);
		UiText.Paragraph(gui, "Same levels, each of you in a lobby of your own.", Color.Style.Text.Muted);
		UiText.Paragraph(gui, "You can also type /ath duel accept in the chat.", Color.Style.Text.Muted);
		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect row = UiMetrics.ButtonRow(gui);
		bool declined = UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Cross, "Decline",
			Color.Style.Action.Stop);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Check, "Accept", Color.Style.Action.Resume))
		{
			Act(duel.Accept);
			return;
		}

		if (!declined)
		{
			return;
		}

		Act(duel.Decline);
	}

	/// <summary>How the duel went and what happens when the time is up, with a button against it and one for right now.</summary>
	private void DrawAfter(ImGui gui, string next, string stay, string go)
	{
		gui.Separator("DUEL OVER".AsSpan());
		UiText.Paragraph(gui, _view.Outcome, Color.Style.Text.Strong);

		foreach (string rival in _view.Gone)
		{
			UiText.Paragraph(gui, $"{rival} is out of the duel.", Color.Style.Text.Muted);
		}

		UiText.Paragraph(gui, next, Color.Style.Status.Warning);
		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect row = UiMetrics.ButtonRow(gui);
		bool goes = UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Exit, go, Color.Style.Action.Skip);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), _view.PlaysOn ? UiIcon.Play : UiIcon.Cross, stay,
			    _view.PlaysOn ? Color.Style.Action.Resume : Color.Style.Action.Stop))
		{
			Act(duel.Stay);
			return;
		}

		if (!goes)
		{
			return;
		}

		Act(duel.CloseNow);
	}

	/// <summary>How the controller gets to this window, or from it to the pause menu.</summary>
	private void DrawControllerHint(ImGui gui)
	{
		if (!UiFocus.PadInUse)
		{
			return;
		}

		UiText.Paragraph(gui, OwnsController ? "B: to the pause menu" : "Pause the game to use this window.",
			Color.Style.Text.Muted);
	}

	private static void DrawRules(ImGui gui, RunSettings rules)
	{
		UiWidgets.BeginLines(gui);
		UiWidgets.Line(gui, "Target", rules.GoalName, Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Ends After", EndOf(rules), Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Time", rules.Timed ? GamemodeRules.Span(rules.DurationMs) : "No Limit", Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Lives", rules.LifeCount > 0 ? rules.LifeCount.ToString() : "-", Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Time per Level", rules.LevelLimitMinutes > 0 ? $"{rules.LevelLimitMinutes} min" : "No Limit",
			Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Cards", rules.DealsCards ? "Yes" : "No", Color.Style.Text.Strong);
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
