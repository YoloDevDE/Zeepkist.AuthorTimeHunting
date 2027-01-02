using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The screen of a duel lobby. Its host sees everyone in it, picks who is ready and starts; an invited player reads what a
///     duel is and by which rules, and joins or leaves. Closed, it leaves the lobby as it is.
/// </summary>
public class DuelLobbyOverlay(DuelService duel) : IZeepGUIDrawer
{
	private const string _sameLevels = "You both hunt the same levels, each in a lobby of your own.";

	private const string _howItGoes = "Take the medal and the next level comes by itself. The clock runs on at the finish.";

	private const string _otherVersion = "The two versions may mean other rules by the same code.";

	/// <summary>Sizes of the panel's rows, in rows of the theme.</summary>
	private const float _titleRows = 1.6f;

	private const float _ruleRows = 0.6f;

	private const float _gapRows = 0.8f;

	private const float _headlineRows = 1.4f;

	private const float _lineRows = 1f;

	/// <summary>How tall the host's list of players is, with a line for those who do not fit.</summary>
	private const float _guestsRows = 10.8f;

	private const float _buttonRows = 1.6f;

	/// <summary>How many plain lines the panel has: gamemode and code, two on what a duel is, the status and the problem.</summary>
	private const int _lines = 5;

	private const int _gaps = 4;

	private const float _panelWidth = 0.72f;

	private const float _padding = 2f;

	private const float _headlineSize = 1.3f;

	/// <summary>How tall a rule's tile is at the most, in rows.</summary>
	private const float _tileRows = 2.2f;

	private const int _hostTiles = 2;

	private const int _guestTiles = 3;

	/// <summary>The most players the host's list shows.</summary>
	private const int _shownGuests = 8;

	/// <summary>How much of a row its check takes.</summary>
	private const float _checkShare = 0.7f;

	/// <summary>The check of the picked one, name, state.</summary>
	private static readonly float[] _guestColumns = [0.08f, 0.54f, 0.38f];

	private static readonly string _title = UiScreen.Spaced("DUEL LOBBY");

	private readonly DuelScreen _screen = new("ATH Duel Lobby");

	/// <summary>The player the host picked, or the only one ready. Who is not ready any more does not count.</summary>
	private DuelLobbyGuest _picked;

	/// <summary>What the screen showed last, so the focus starts anew on another one.</summary>
	private DuelPhase _shown;

	private float _shownAt;

	/// <summary>A made-up lobby, or null. Its buttons only close it.</summary>
	public DuelLobbyView Preview { get; set; }

	/// <summary>It makes room for the ATH Menu and is back once that is closed.</summary>
	public bool Visible => Preview != null || (duel.IsBefore && !duel.IsLobbyHidden && !Plugin.Instance.Services.Menu.Visible);

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			_shown = DuelPhase.Idle;
			return;
		}

		StartAnew();

		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Act(Hide);
			return;
		}

		try
		{
			DuelLobbyView view = Preview ?? DuelLobbyView.Of(duel);

			_screen.Draw(gui, Color.Style.Surface.Shade, screen => DrawPanel(gui, screen, view));
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelLobbyOverlay: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Act(Hide);
		}
	}

	/// <summary>How tall the rules are, or the list of players beside them.</summary>
	private static float BodyRows(DuelLobbyView view)
	{
		int rules = view.Rules == null ? 0 : RuleRows.Shown(view.Rules).Count;
		float tiles = RuleTiles.Rows(rules, view.IsHost ? _hostTiles : _guestTiles) * _tileRows;

		return view.IsHost ? Mathf.Max(tiles, _guestsRows) : tiles;
	}

	private static Color32 ColorOf(DuelGuestState state)
	{
		return state switch
		{
			DuelGuestState.Ready => Color.Style.Status.Positive,
			DuelGuestState.Reading => Color.Style.Text.Default,
			DuelGuestState.Busy or DuelGuestState.OtherVersion => Color.Style.Status.Warning,
			_ => Color.Style.Text.Muted,
		};
	}

	private static void CopyRoomId()
	{
		GUIUtility.systemCopyBuffer = GameStateObserver.LobbyId;
		FrogNotification.Success("Room ID copied");
	}

	private static void DrawLine(ImGui gui, ImRect row, string text, Color32 color, float size)
	{
		UiText.Centre(gui, text, color, row, UiText.Fit(gui, text, size, row.W));
	}

	/// <summary>"Test Duel - TestDuel", or just the code of rules without a name.</summary>
	private static string GamemodeOf(DuelLobbyView view)
	{
		string name = view.Rules == null ? null : Plugin.Instance.Services.Gamemodes.Recognize(view.Rules)?.DisplayName;

		return name == null ? $"Rule Code: {view.RuleCode}" : $"{name}  -  Rule Code: {view.RuleCode}";
	}

	private static string WordsOf(DuelGuestState state)
	{
		return state switch
		{
			DuelGuestState.Reading => "Reading",
			DuelGuestState.Ready => "Ready",
			DuelGuestState.Busy => "Busy",
			DuelGuestState.OtherVersion => "Other version",
			DuelGuestState.NoAth => "No ATH",
			_ => "Connecting...",
		};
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

	/// <summary>The rules, and for the host the players beside them.</summary>
	private void DrawBody(ImGui gui, ImRect body, DuelLobbyView view)
	{
		if (!view.IsHost)
		{
			DrawRules(gui, body, view.Rules, _guestTiles);
			return;
		}

		KeepPick(view);
		DrawRules(gui, UiWidgets.CardColumn(gui, body, 0, 2), view.Rules, _hostTiles);
		DrawGuests(gui, UiWidgets.CardColumn(gui, body, 1, 2), view);
	}

	private void DrawButtons(ImGui gui, ImRect row, DuelLobbyView view)
	{
		if (view.IsStarting)
		{
			DrawCancel(gui, row);
			return;
		}

		if (view.IsHost)
		{
			DrawCancel(gui, UiWidgets.Column(gui, row, 0, 3));
			DrawCopy(gui, UiWidgets.Column(gui, row, 1, 3));
			DrawStart(gui, UiWidgets.Column(gui, row, 2, 3));
			return;
		}

		DrawGuestButtons(gui, row, view);
	}

	private void DrawCancel(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Cross, "Cancel Duel", Color.Style.Action.Stop))
		{
			return;
		}

		Act(duel.Cancel);
	}

	/// <summary>The ID itself stays off the screen, as a stream would show it to everyone.</summary>
	private void DrawCopy(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.IconButton(gui, rect, UiIcon.Copy, "Copy Room ID", Color.Style.Action.Skip))
		{
			return;
		}

		Act(CopyRoomId);
	}

	/// <summary>A player and what they do. The whole row of who is ready can be pressed to pick them.</summary>
	private void DrawGuest(ImGui gui, ImRect row, DuelLobbyGuest guest, bool starting)
	{
		float size = gui.Style.Layout.TextSize;
		DuelGuestState state = guest.State;
		bool picked = guest == _picked;
		ImRect check = UiWidgets.Cell(row, _guestColumns, 0);
		ImRect name = UiWidgets.Cell(row, _guestColumns, 1);
		ImRect says = UiWidgets.Cell(row, _guestColumns, 2);

		if (state == DuelGuestState.Ready && !starting &&
		    UiWidgets.MenuRow(gui, row, "", Color.Style.Action.Resume, picked, false) == CardState.Pressed)
		{
			_picked = guest;
		}

		if (picked)
		{
			float side = Mathf.Min(check.W, check.H) * _checkShare;

			UiIcons.Draw(gui, RunBarBand.Centered(check, side, side), UiIcon.Check, Color.Style.Status.Positive);
		}

		UiText.Draw(gui, guest.Line.Name, guest.Line.Color, name, UiText.Fit(gui, guest.Line.Name, size, name.W * 0.95f), 0f);
		UiText.Draw(gui, WordsOf(state), ColorOf(state), says, UiText.Fit(gui, WordsOf(state), size, says.W * 0.95f), 0f);
	}

	private void DrawGuestButtons(ImGui gui, ImRect row, DuelLobbyView view)
	{
		bool leaves = UiWidgets.IconButton(
			gui,
			UiWidgets.Column(gui, row, 0, 3),
			UiIcon.Exit,
			"Leave Lobby",
			Color.Style.Action.Stop
		);

		UiWidgets.IconButton(
			gui,
			UiWidgets.Column(gui, row, 1, 3),
			UiIcon.Eye,
			"Spectate - Coming Soon",
			Color.Style.Action.Skip,
			false
		);

		if (UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, row, 2, 3),
			    view.Joined ? UiIcon.Undo : UiIcon.Check,
			    view.Joined ? "Not Ready" : "Join Duel",
			    view.Joined ? Color.Style.Action.Skip : Color.Style.Action.Resume,
			    view.Problem == null
		    ))
		{
			Act(duel.ToggleJoin);
			return;
		}

		if (!leaves)
		{
			return;
		}

		Act(duel.LeaveLobby);
	}

	private void DrawGuests(ImGui gui, ImRect area, DuelLobbyView view)
	{
		int shown = Mathf.Min(view.Guests.Count, _shownGuests);
		UiColumn column = new(area, area.H / (_shownGuests + 1));

		for (int i = 0; i < shown; i++)
		{
			DrawGuest(gui, column.Row(1f), view.Guests[i], view.IsStarting);
		}

		if (view.Guests.Count == shown)
		{
			return;
		}

		UiText.Left(gui, $"and {view.Guests.Count - shown} more", Color.Style.Text.Muted, column.Row(1f));
	}

	private void DrawPanel(ImGui gui, ImRect screen, DuelLobbyView view)
	{
		if (UiFocus.Cancelled)
		{
			Act(Hide);
			return;
		}

		float margin = UiMetrics.Margin(gui);
		float row = gui.GetRowHeight();
		float text = gui.Style.Layout.TextSize;
		float pad = margin * _padding;
		float width = UiScreen.Wide(screen) * _panelWidth;
		float body = BodyRows(view);
		float rows = _titleRows + _ruleRows + _headlineRows + _lineRows * _lines + body + _buttonRows + _gapRows * _gaps;
		float height = row * rows + pad * 2f;
		ImRect panel = new(screen.Center.x - width * 0.5f, screen.Center.y - height * 0.5f, width, height);
		UiColumn column = new(panel.WithPadding(pad), row);

		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, margin * 0.5f);
		gui.Canvas.RectOutline(panel, Color.Style.Surface.Outline, 1f, margin * 0.5f);

		UiText.Centre(gui, _title, Color.Zeepkist.Medal.AuthorText, column.Row(_titleRows), text * _titleRows);
		UiScreen.Rule(gui, column.Row(_ruleRows), Color.Zeepkist.Medal.Author);
		DrawLine(gui, column.Row(_headlineRows), view.Headline, Color.Style.Text.Strong, text * _headlineSize);
		DrawLine(gui, column.Row(_lineRows), GamemodeOf(view), Color.Style.Text.Section, text);
		DrawLine(gui, column.Row(_lineRows), view.Rules == null ? _otherVersion : _sameLevels, Color.Style.Text.Default, text);
		DrawLine(gui, column.Row(_lineRows), view.Rules == null ? "" : _howItGoes, Color.Style.Text.Default, text);
		column.Space(_gapRows);
		DrawBody(gui, column.Row(body), view);
		column.Space(_gapRows);
		DrawLine(gui, column.Row(_lineRows), view.Problem ?? "", Color.Style.Status.Warning, text);
		DrawLine(gui, column.Row(_lineRows), view.Status, Color.Style.Text.Strong, text);
		column.Space(_gapRows);
		DrawButtons(gui, column.Row(_buttonRows), view);
		ButtonHints.Draw(gui, screen, null, "Close");
	}

	private void DrawRules(ImGui gui, ImRect area, RunSettings settings, int columns)
	{
		if (settings == null)
		{
			return;
		}

		List<ReportRow> rules = RuleRows.Shown(settings);
		float height = Mathf.Min(area.H, RuleTiles.Rows(rules.Count, columns) * _tileRows * gui.GetRowHeight());

		RuleTiles.DrawAll(gui, new ImRect(area.X, area.Top - height, area.W, height), rules, settings, columns, _shownAt);
	}

	/// <summary>Starts with the picked player, whose name is on it.</summary>
	private void DrawStart(ImGui gui, ImRect rect)
	{
		if (_picked == null)
		{
			UiWidgets.IconButton(gui, rect, UiIcon.Play, "Start Duel", Color.Style.Action.Resume, false);
			return;
		}

		string label = $"Start Duel with {_picked.Line.Name}";

		if (!UiHold.Button(
			    gui,
			    rect,
			    "Hold Start Duel to start it",
			    UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, rect, UiIcon.Play, label, Color.Style.Action.Resume)
		    ))
		{
			return;
		}

		DuelLobbyGuest opponent = _picked;

		Act(() => duel.StartWith(opponent));
	}

	private void Hide()
	{
		duel.IsLobbyHidden = true;
	}

	/// <summary>The only one ready is picked already. A pick holds until that player is not ready any more or gone.</summary>
	private void KeepPick(DuelLobbyView view)
	{
		List<DuelLobbyGuest> ready = view.Guests.Where(guest => guest.State == DuelGuestState.Ready).ToList();

		if (ready.Contains(_picked))
		{
			return;
		}

		_picked = ready.Count == 1 ? ready[0] : null;
	}

	private void StartAnew()
	{
		DuelPhase phase = Preview == null ? duel.Phase : DuelPhase.Hosting;

		if (_shown == phase)
		{
			return;
		}

		_shown = phase;
		_shownAt = Time.unscaledTime;
		UiFocus.Reset();
	}
}
