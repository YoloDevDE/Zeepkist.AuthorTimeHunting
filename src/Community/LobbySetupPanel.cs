using System;
using System.Collections.Generic;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Menu;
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

namespace AuthorTimeHunting.Community;

/// <summary>
///     The window before a Community Medal Hunt, movable and out of the way of the lobby: the lobby itself, the players
///     gathering, live, for the host to put on teams, kick or ban, and Start hunt. A guest with the mod sees the lobby,
///     the players and the hunt's rules. The dash and Escape fold it into a small button that counts the players. In a lobby someone
///     else hosts, a start asks whether to open a new lobby.
/// </summary>
public class LobbySetupPanel : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Lobby Setup";

	/// <summary>What a guest's window is called: there is nothing to set up for them.</summary>
	private const string _guestTitle = "ATH Lobby";

	/// <summary>A question only goes away with its answer.</summary>
	private const ImWindowFlag _questionFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoCloseButton;

	private const float _widthFraction = 0.29f;

	private const float _minWidth = 420f;

	private const float _maxWidth = 600f;

	/// <summary>The rows the window is tall before it has measured what it holds.</summary>
	private const float _fallbackRows = 10f;

	/// <summary>Name, team, Kick, Ban.</summary>
	private static readonly float[] _playerColumns = [0.42f, 0.22f, 0.18f, 0.18f];

	/// <summary>Public or private, and the button that changes it.</summary>
	private static readonly float[] _lobbyColumns = [0.64f, 0.36f];

	private readonly UiFoldedWindow _small = new("ATH Lobby Folded", UiIcon.People, 7f);

	private bool _answeredPrivate;

	/// <summary>Whether the question about a private lobby is up, and whether the host has answered it.</summary>
	private bool _askingPublic;

	private float _contentHeight;

	/// <summary>The rule code of the hunt whose window a guest closed.</summary>
	private string _dismissedCode;

	private bool _folded;

	private bool _mouseOverWindow;

	/// <summary>Whether the question about a new lobby is up, instead of the setup.</summary>
	private bool _offeringNewLobby;

	/// <summary>Whether the new lobby is for a duel, not for a multiplayer hunt.</summary>
	private bool _offersDuel;

	/// <summary>Where the window was drawn last, which its small button takes the corner of.</summary>
	private ImRect _rect;

	private bool _settingUp;

	public bool Visible => _settingUp || _offeringNewLobby || IsGuest;

	/// <summary>Whether the player waits for a hunt someone else is setting up, and still wants to see its window.</summary>
	private bool IsGuest
	{
		get
		{
			CommunityWatch watch = Plugin.Instance.Services.Watch;

			return !_settingUp && watch.WaitingCode != null && watch.WaitingCode != _dismissedCode &&
			       GameStateObserver.IsInOnlineLobby && !GameStateObserver.IsLobbyHost;
		}
	}

	public void Hide()
	{
		_settingUp = false;
		_offeringNewLobby = false;
		_askingPublic = false;
	}

	/// <summary>Asks whether to leave the lobby someone else hosts for a new one.</summary>
	public void OfferNewLobby(bool duel)
	{
		_offeringNewLobby = true;
		_offersDuel = duel;
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (Plugin.Instance.Services == null)
		{
			return;
		}

		_dismissedCode = Plugin.Instance.Services.Watch.WaitingCode == null ? null : _dismissedCode;

		if (!Visible)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"LobbySetupPanel: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Hide();
			_dismissedCode = Plugin.Instance.Services.Watch.WaitingCode;
		}
	}

	/// <summary>Shows the setup, for as long as the lobby is being set up.</summary>
	public void Open()
	{
		_settingUp = true;
		_folded = false;
		_offeringNewLobby = false;
		_askingPublic = false;
		_answeredPrivate = false;
	}

	/// <summary>
	///     Asks the host about a private lobby when the rules want a public one, which nobody would find. Says whether
	///     the start has to wait for the answer.
	/// </summary>
	public bool WarnPrivate()
	{
		bool wantsPublic = Plugin.Instance.Services.Gamemodes.Setup.Lobby == LobbyKind.Public;

		_askingPublic = wantsPublic && !_answeredPrivate && !ZeepkistNetwork.CurrentLobby.IsPublic;

		return _askingPublic;
	}

	/// <summary>Kicks the player and puts them on the game's own ban list, as its host menu does.</summary>
	private static void Ban(ZeepkistNetworkPlayer player)
	{
		ZeepkistNetwork.KickPlayer(player);

		List<string> banned = PlayerManager.Instance.instellingen.Settings.online_banned_players;

		banned.RemoveAll(entry => JsonUtility.FromJson<PlayerBanned>(entry).steamID == player.SteamID);
		banned.Add(JsonUtility.ToJson(new PlayerBanned { steamID = player.SteamID, name = player.GetTaggedUsername() }));
		PlayerManager.Instance.instellingen.SaveWaarden();
	}

	/// <summary>How many of the lobby's places are taken, over the players.</summary>
	private static void DrawCount(ImGui gui, int players)
	{
		gui.Separator($"PLAYERS ({players} / {ZeepkistNetwork.CurrentLobby.MaxPlayerCount})".AsSpan());
	}

	/// <summary>The lobby's whole name, and whether it is on the room list, which the host can change here.</summary>
	private static void DrawLobby(ImGui gui, bool host)
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;
		string kind = lobby.IsPublic ? "Public - on the room list" : "Private - join by room ID";
		Color32 color = lobby.IsPublic ? Color.Style.Status.Positive : Color.Style.Status.Warning;

		gui.Separator("LOBBY".AsSpan());
		UiText.Paragraph(gui, lobby.Name, Color.Style.Text.Strong);

		ImRect row = UiMetrics.ButtonRow(gui);

		if (!host)
		{
			UiText.Left(gui, kind, color, row);
			return;
		}

		UiText.Left(gui, kind, color, UiWidgets.Cell(row, _lobbyColumns, 0));

		if (!UiWidgets.Button(gui, UiWidgets.Cell(row, _lobbyColumns, 1), lobby.IsPublic ? "Make Private" : "Make Public"))
		{
			return;
		}

		SetPublic(!lobby.IsPublic);
	}

	/// <summary>The players by name, for a guest.</summary>
	private static void DrawNames(ImGui gui)
	{
		List<ZeepkistNetworkPlayer> players = ZeepkistNetwork.PlayerList ?? [];

		DrawCount(gui, players.Count);

		foreach (ZeepkistNetworkPlayer player in players)
		{
			UiText.Left(gui, player.GetTaggedUsername(), UiText.Default(gui), UiMetrics.Row(gui, 1f));
		}
	}

	private static void DrawPlayer(ImGui gui, ImRect row, ZeepkistNetworkPlayer player)
	{
		UiText.Left(gui, player.GetTaggedUsername(), UiText.Default(gui), UiWidgets.Cell(row, _playerColumns, 0));

		DrawTeam(gui, UiWidgets.Cell(row, _playerColumns, 1), player);

		if (player.IsLocal)
		{
			return;
		}

		if (UiWidgets.Button(gui, UiWidgets.Cell(row, _playerColumns, 2), "Kick"))
		{
			ZeepkistNetwork.KickPlayer(player);
		}

		if (UiWidgets.Button(gui, UiWidgets.Cell(row, _playerColumns, 3), "Ban"))
		{
			Ban(player);
		}
	}

	/// <summary>A count on top, then one row a player: the name, and Kick and Ban for everyone but the host.</summary>
	private static void DrawPlayers(ImGui gui)
	{
		List<ZeepkistNetworkPlayer> players = ZeepkistNetwork.PlayerList ?? [];
		RunSettings rules = Plugin.Instance.Services.Gamemodes.Setup;

		Plugin.Instance.Services.Roster.Use(rules);

		DrawCount(gui, players.Count);

		foreach (ZeepkistNetworkPlayer player in players)
		{
			DrawPlayer(gui, UiMetrics.ButtonRow(gui), player);
		}

		if (rules.HasTeams && UiWidgets.IconButton(
			    gui,
			    UiMetrics.ButtonRow(gui),
			    UiIcon.Restart,
			    "Shuffle Teams",
			    Color.Style.Action.Skip
		    ))
		{
			Plugin.Instance.Services.Roster.Shuffle();
		}
	}

	private static void DrawRuleLines(ImGui gui, RunSettings rules)
	{
		UiWidgets.Line(gui, "Teams", GamemodeRules.Teams(rules), Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Target", RunSettings.NameOf(rules.Goal), Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Time", rules.Timed ? GamemodeRules.Span(rules.DurationMs) : "No Limit", Color.Style.Text.Strong);
		UiWidgets.Line(gui, "Levels", rules.RandomPlaylist ? "Random" : "The host's playlist", Color.Style.Text.Strong);
	}

	/// <summary>The rules of the hunt a guest waits for, in a few lines. Rules of a newer ATH only show their code.</summary>
	private static void DrawRules(ImGui gui)
	{
		string code = Plugin.Instance.Services.Watch.WaitingCode;
		RunSettings rules = Plugin.Instance.Services.Gamemodes.ParseCode(code);

		gui.Separator("STARTING SOON".AsSpan());
		UiWidgets.BeginLines(gui);
		UiWidgets.Line(gui, "Rule Code", code, Color.Style.Text.Strong);

		if (rules != null)
		{
			DrawRuleLines(gui, rules);
		}

		gui.EndTable();
	}

	private static void DrawSetupChoices(ImGui gui)
	{
		gui.Separator(ReadOnlySpan<char>.Empty);
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect start = UiWidgets.Column(gui, row, 0, 2);

		if (UiHold.Button(
			    gui,
			    start,
			    "Hold Start hunt to start it",
			    UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, start, UiIcon.Play, "Start hunt", Color.Style.Action.Resume)
		    ))
		{
			AthRequests.StartCommunity();
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Stop, "Cancel", Color.Style.Action.Stop))
		{
			AthRequests.Stop();
		}
	}

	/// <summary>The player's team as a button that moves them to the next one. Nothing without teams.</summary>
	private static void DrawTeam(ImGui gui, ImRect cell, ZeepkistNetworkPlayer player)
	{
		if (!Plugin.Instance.Services.Gamemodes.Setup.HasTeams)
		{
			return;
		}

		TeamRoster roster = Plugin.Instance.Services.Roster;
		int team = roster.TeamOf(player.SteamID);

		if (!UiWidgets.Button(gui, cell, team > 0 ? $"Team {team}" : "No team"))
		{
			return;
		}

		roster.MoveOn(player.SteamID);
	}

	private static void SetPublic(bool isPublic)
	{
		ZeepkistNetwork.CurrentLobby.UpdateVisibility(isPublic);
		Logger.LogInfo($"LobbySetupPanel: The host made the lobby {(isPublic ? "public" : "private")}.");
	}

	/// <summary>The X sends a guest's window away. The host's only folds: the hunt still has to be started or canceled.</summary>
	private void Close(bool guest, ImRect window)
	{
		if (!guest)
		{
			Fold(window);
			return;
		}

		_dismissedCode = Plugin.Instance.Services.Watch.WaitingCode;
	}

	private void Draw(ImGui gui)
	{
		bool asks = _offeringNewLobby || _askingPublic;

		if ((asks || !_folded) && UiEscape.Pressed(gui))
		{
			StepBack(asks);
			return;
		}

		if (_folded && !asks)
		{
			int players = ZeepkistNetwork.PlayerList?.Count ?? 0;
			_folded = !_small.Clicked(gui, $"Lobby {players} / {ZeepkistNetwork.CurrentLobby.MaxPlayerCount}");
			return;
		}

		DrawOpen(gui, asks);
	}

	private void DrawContent(ImGui gui)
	{
		if (_offeringNewLobby)
		{
			DrawNewLobbyQuestion(gui);
			return;
		}

		if (_askingPublic)
		{
			DrawPublicQuestion(gui);
			return;
		}

		DrawLobby(gui, _settingUp);

		if (!_settingUp)
		{
			DrawRules(gui);
			DrawNames(gui);
			return;
		}

		DrawPlayers(gui);
		DrawSetupChoices(gui);
	}

	/// <summary>What the mouse does, while it is on the window. A guest has nothing to press.</summary>
	private void DrawHints(ImGui gui, bool guest)
	{
		if (guest || !_mouseOverWindow)
		{
			return;
		}

		ButtonHints.DrawMouse(gui);
	}

	private void DrawNewLobbyQuestion(ImGui gui)
	{
		string hunt = _offersDuel ? "start a duel" : "run a Community Medal Hunt";

		gui.Text($"Someone else hosts this lobby, so ATH cannot {hunt} in it.".AsSpan(), UiText.Default(gui), true);
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect lobby = UiWidgets.Column(gui, row, 0, 2);

		if (UiHold.Button(
			    gui,
			    lobby,
			    "Hold New lobby to open it",
			    UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, lobby, UiIcon.People, "New lobby", Color.Style.Action.Resume)
		    ))
		{
			_offeringNewLobby = false;
			OpenNewLobby();
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Back, "Cancel", Color.Style.Action.Skip))
		{
			_offeringNewLobby = false;
		}
	}

	private void DrawOpen(ImGui gui, bool asks)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		bool guest = !_settingUp && !_offeringNewLobby;
		string title = guest ? _guestTitle : _windowTitle;
		ImWindowFlag flags = asks ? _questionFlags : ImWindowFlag.NoResizing;
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, title.AsSpan(), width, height, ImWindowAnchor.MiddleRight);
		bool open = true;

		_rect = rect;
		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(title, ref open, ref _mouseOverWindow, rect, flags);

		gui.Style.Window = style;

		if (!open)
		{
			Close(guest, rect);
		}

		if (!began)
		{
			return;
		}

		try
		{
			if (!asks && UiTitleDash.Clicked(gui, rect))
			{
				Fold(rect);
			}

			DrawContent(gui);
			_contentHeight = UiMetrics.ContentHeight(gui);
			DrawHints(gui, guest);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The rules want a public lobby, and this one is private: the host makes it public, or starts as it is.</summary>
	private void DrawPublicQuestion(ImGui gui)
	{
		gui.Text(
			("This lobby is private, but your gamemode is set to a public one. Nobody can find it on the room list: " +
			 "players only join by room ID.").AsSpan(),
			Color.Style.Status.Warning,
			true
		);
		ImRect open = UiMetrics.ButtonRow(gui);

		if (UiHold.Button(
			    gui,
			    open,
			    "Hold Make Public and Start to start the hunt",
			    UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, open, UiIcon.People, "Make Public and Start", Color.Style.Action.Resume)
		    ))
		{
			SetPublic(true);
			_answeredPrivate = true;
			AthRequests.StartCommunity();
		}

		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect stay = UiWidgets.Column(gui, row, 0, 2);

		if (UiHold.Button(
			    gui,
			    stay,
			    "Hold Start Private to start the hunt",
			    UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, stay, UiIcon.Play, "Start Private", Color.Style.Action.Skip)
		    ))
		{
			_answeredPrivate = true;
			AthRequests.StartCommunity();
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Back, "Back", Color.Style.Action.Skip))
		{
			_askingPublic = false;
		}
	}

	private void Fold(ImRect window)
	{
		_folded = true;
		_small.TakeCorner(window);
	}

	private void OpenNewLobby()
	{
		if (_offersDuel)
		{
			AthRequests.OpenDuelLobby();
			return;
		}

		AthRequests.OpenCommunityLobby();
	}

	/// <summary>Escape says no to a question, and folds the window without one: the lobby stays as it is.</summary>
	private void StepBack(bool asks)
	{
		if (!asks)
		{
			Fold(_rect);
			return;
		}

		_offeringNewLobby = false;
		_askingPublic = false;
	}
}
