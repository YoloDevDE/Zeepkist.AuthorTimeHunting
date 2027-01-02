using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     The way back into a multiplayer hunt the player is out of, by a lost connection, a crash or on purpose: go back to its
///     lobby, or end the hunt. Escape folds it into a small button.
/// </summary>
public class ReconnectPrompt(CommunityRun run) : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Reconnect";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoCloseButton;

	private const float _widthFraction = 0.29f;

	private const float _minWidth = 420f;

	private const float _maxWidth = 600f;

	/// <summary>The rows the window is tall before it has measured what it holds.</summary>
	private const float _fallbackRows = 8f;

	private readonly UiFoldedWindow _small = new("ATH Reconnect Folded", UiIcon.People, 7f);

	private float _contentHeight;

	private bool _folded;

	private bool _mouseOverWindow;

	/// <summary>Whether the window was up last frame, so the focus starts anew when it comes.</summary>
	private bool _shown;

	/// <summary>Whether the window has the keys and the controller.</summary>
	public bool Open => run.CanReconnect && !_folded;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!run.CanReconnect)
		{
			_folded = _folded && run.LeftLobbyId != null;
			_shown = false;
			return;
		}

		if (_folded)
		{
			_folded = !_small.Clicked(gui, "Reconnect");
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"ReconnectPrompt: Draw failed, folding it: {e.Message}\n{e.StackTrace}");
			_folded = true;
		}
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height, ImWindowAnchor.MiddleRight);
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool open = true;
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		if (!_shown)
		{
			_shown = true;
			UiFocus.Reset();
		}

		UiFocus.Begin(gui);

		try
		{
			DrawContent(gui);
			_contentHeight = UiMetrics.ContentHeight(gui);
			FollowCancel(gui, rect);
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}

	private void DrawContent(ImGui gui)
	{
		gui.Separator("YOU ARE OUT OF THE HUNT".AsSpan());
		UiText.Paragraph(gui, run.LeftText, Color.Style.Text.Strong);
		UiText.Paragraph(
			gui,
			"Your medals, attempts and trophies are saved. Go back and play on, as long as the lobby is there.",
			Color.Style.Text.Muted
		);
		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect end = UiWidgets.Column(gui, row, 0, 2);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Play, "Reconnect", Color.Style.Action.Resume))
		{
			AthRequests.Reconnect();
			return;
		}

		if (!UiHold.Button(
			    gui,
			    end,
			    "Hold End Hunt to save it in your History",
			    () => UiWidgets.IconButton(gui, end, UiIcon.Stop, "End Hunt", Color.Style.Action.Stop)
		    ))
		{
			return;
		}

		run.EndLeft();
	}

	private void FollowCancel(ImGui gui, ImRect rect)
	{
		if (!UiFocus.Cancelled && !UiEscape.Pressed(gui))
		{
			return;
		}

		_folded = true;
		_shown = false;
		_small.TakeCorner(rect);
	}
}
