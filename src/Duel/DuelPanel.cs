using System;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The window around a duel: it leads back to the duel lobby's screen while that is closed, holds what the players ask each
///     other, and counts down to what happens after the duel. Escape folds it into a small button until it has something new.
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

	private readonly UiFoldedWindow _small = new("ATH Duel Folded", UiIcon.Lightning, 6f);

	private float _contentHeight;

	private bool _folded;

	private bool _mouseOverWindow;

	/// <summary>Where the window was drawn last, which its small button takes the corner of.</summary>
	private ImRect _rect;

	/// <summary>The player pressed B, so the controller is back with the pause menu until the game is paused again.</summary>
	private bool _released;

	/// <summary>The frame B was pressed in. It must not close the pause menu as well.</summary>
	private int _releasedFrame = -1;

	/// <summary>What the window showed last frame, so the focus starts anew on another question.</summary>
	private DuelPhase _shown;

	/// <summary>What the window was about last frame, so something new unfolds it.</summary>
	private (DuelPhase Phase, DuelVote Vote, bool Closes) _topic;

	private DuelView _view = new();

	/// <summary>A made-up state to show in place of the duel's, or null. Its buttons only close it.</summary>
	public DuelView Preview { get; set; }

	public bool Visible => _view.Asks || _view.IsPausing;

	/// <summary>
	///     The window never takes the controls of a race. With the controller it can be used while the game is paused, until
	///     B gives the pause menu back; the mouse always works on both.
	/// </summary>
	public bool OwnsController =>
		(_view.Asks && !_folded && GameStateObserver.IsGamePaused && UiFocus.PadInUse && !_released &&
		 !Plugin.Instance.Services.Recap.Visible) || Time.frameCount == _releasedFrame;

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
			_topic = default;
			return;
		}

		FollowEscape(gui);

		try
		{
			if (_folded)
			{
				_folded = !_small.Clicked(gui, _view.ClosesIn == null ? "Duel" : $"Duel {_view.ClosesIn}s");
				return;
			}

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

		if (duel.IsBefore)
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

		_rect = rect;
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
		ImRect leave = UiWidgets.Column(gui, row, 1, 2);
		bool goes = DrawGo(gui, leave, go);

		if (UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, row, 0, 2),
			    _view.PlaysOn ? UiIcon.Play : UiIcon.Cross,
			    stay,
			    _view.PlaysOn ? Color.Style.Action.Resume : Color.Style.Action.Stop
		    ))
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
			case DuelPhase.Hosting or DuelPhase.Invited or DuelPhase.Waiting or DuelPhase.Accepted:
				DrawLobby(gui);
				break;
			case DuelPhase.Decided when _view.PlaysOn:
				DrawAfter(
					gui,
					$"You can still take this level's medal. In {_view.ClosesIn}s your attempt becomes the last one.",
					"Continue Level",
					"Back to Lobby"
				);
				break;
			case DuelPhase.Decided:
				DrawAfter(gui, $"Your hunt ends in {_view.ClosesIn}s.", "Keep Hunting", "End Hunt");
				break;
			case DuelPhase.Returning:
				DrawAfter(gui, $"Back to the duel lobby in {_view.ClosesIn}s.", "Stay Here", "Go Now");
				break;
		}

		DrawControllerHint(gui);
	}

	/// <summary>How the controller gets to this window, or from it to the pause menu.</summary>
	private void DrawControllerHint(ImGui gui)
	{
		if (!UiFocus.PadInUse)
		{
			return;
		}

		if (OwnsController)
		{
			ButtonHints.Draw(gui, UiScreen.Full(gui), "Pause Menu", null);
			return;
		}

		UiText.Paragraph(gui, "Pause the game to use this window.", Color.Style.Text.Muted);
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

	/// <summary>The way on right now. Held while it would end the player's hunt.</summary>
	private bool DrawGo(ImGui gui, ImRect rect, string label)
	{
		if (_view.Phase != DuelPhase.Decided)
		{
			return UiWidgets.IconButton(gui, rect, UiIcon.Exit, label, Color.Style.Action.Skip);
		}

		return UiHold.Button(
			gui,
			rect,
			$"Hold {label} to end your hunt",
			() => UiWidgets.IconButton(gui, rect, UiIcon.Exit, label, Color.Style.Action.Skip)
		);
	}

	/// <summary>The duel lobby's screen is closed, so the player can drive meanwhile. This leads back to it.</summary>
	private void DrawLobby(ImGui gui)
	{
		gui.Separator("DUEL LOBBY".AsSpan());
		UiText.Paragraph(gui, _view.LobbyStatus, Color.Style.Text.Strong);
		gui.AddSpacing(UiMetrics.Gap(gui));

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.People, "Open", Color.Style.Action.Resume))
		{
			return;
		}

		Act(() => duel.IsLobbyHidden = false);
	}

	/// <summary>Waiting for the answer. Who wants to end the duel can also give it up without one.</summary>
	private void DrawOwnVote(ImGui gui, DuelVote vote)
	{
		UiText.Paragraph(
			gui,
			$"You ask {_view.Rival} {DuelControls.Words(vote.Ask).Replace("their", "your")}.",
			Color.Style.Text.Strong
		);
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

		ImRect giveUp = UiWidgets.Column(gui, row, 1, 2);

		if (!ends || !UiHold.Button(
			    gui,
			    giveUp,
			    "Hold Give Up Duel to end it, your opponent wins",
			    () => UiWidgets.IconButton(gui, giveUp, UiIcon.Stop, "Give Up Duel", Color.Style.Action.Stop)
		    ))
		{
			return;
		}

		Act(duel.Controls.GiveUp);
	}

	private void DrawPause(ImGui gui)
	{
		gui.Separator("PAUSE".AsSpan());
		UiText.Paragraph(gui, $"You both take a break, {_view.PauseLeft}s left.", Color.Style.Text.Strong);
		UiText.Paragraph(
			gui,
			"It ends for both of you when one of you goes on. This is all the pause the duel has.",
			Color.Style.Text.Muted
		);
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
		UiText.Paragraph(gui, $"No answer in {_view.VoteLeft}s is a no. /ath duel accept says yes too.", Color.Style.Text.Muted);
		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect row = UiMetrics.ButtonRow(gui);
		bool declined = UiWidgets.IconButton(
			gui,
			UiWidgets.Column(gui, row, 0, 2),
			UiIcon.Cross,
			"Decline",
			Color.Style.Action.Stop
		);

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

	/// <summary>
	///     Escape folds the window and answers nothing. Not in the frame it comes up in, as that press may have closed the duel
	///     lobby's screen, and not in a break, which Escape ends.
	/// </summary>
	private void FollowEscape(ImGui gui)
	{
		(DuelPhase Phase, DuelVote Vote, bool Closes) topic = (_view.Phase, _view.Vote, _view.ClosesIn != null);

		if (topic != _topic)
		{
			_topic = topic;
			_folded = false;
			return;
		}

		if (_folded || !_view.Asks || !UiEscape.Pressed(gui))
		{
			return;
		}

		_folded = true;
		_small.TakeCorner(_rect);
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
}
