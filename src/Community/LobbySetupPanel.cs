using System;
using System.Collections.Generic;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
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
///     The host's window before a Community Medal Hunt, movable and out of the way of the lobby: the players
///     gathering, live, to put on teams, kick or ban, and Start hunt. In a lobby someone else hosts it asks instead whether to open
///     a new lobby.
/// </summary>
public class LobbySetupPanel : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Lobby Setup";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoCloseButton;

	private const float _widthFraction = 0.29f;

	private const float _minWidth = 420f;

	private const float _maxWidth = 600f;

	/// <summary>The rows the window is tall before it has measured what it holds.</summary>
	private const float _fallbackRows = 10f;

	/// <summary>Name, team, Kick, Ban.</summary>
	private static readonly float[] _playerColumns = [0.42f, 0.22f, 0.18f, 0.18f];

	private float _contentHeight;

	private bool _mouseOverWindow;

	/// <summary>Whether the question about a new lobby is up, instead of the setup.</summary>
	private bool _offeringNewLobby;

	private bool _settingUp;

	public bool Visible => _settingUp || _offeringNewLobby;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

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
		}
	}

	/// <summary>Shows the setup, for as long as the lobby is being set up.</summary>
	public void Open()
	{
		_settingUp = true;
		_offeringNewLobby = false;
	}

	/// <summary>Asks whether to leave the lobby someone else hosts for a new one.</summary>
	public void OfferNewLobby()
	{
		_offeringNewLobby = true;
	}

	public void Hide()
	{
		_settingUp = false;
		_offeringNewLobby = false;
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

	/// <summary>A count on top, then one row a player: the name, and Kick and Ban for everyone but the host.</summary>
	private static void DrawPlayers(ImGui gui)
	{
		List<ZeepkistNetworkPlayer> players = ZeepkistNetwork.PlayerList ?? [];
		RunSettings rules = Plugin.Instance.Services.Gamemodes.Setup;

		Plugin.Instance.Services.Roster.Use(rules);

		gui.Separator($"PLAYERS ({players.Count})".AsSpan());

		foreach (ZeepkistNetworkPlayer player in players)
		{
			DrawPlayer(gui, UiMetrics.ButtonRow(gui), player);
		}

		if (rules.HasTeams && UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Restart, "Shuffle Teams",
			    Color.Style.Action.Skip))
		{
			Plugin.Instance.Services.Roster.Shuffle();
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

	private static void DrawSetupChoices(ImGui gui)
	{
		gui.Separator(ReadOnlySpan<char>.Empty);
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect start = UiWidgets.Column(gui, row, 0, 2);

		if (UiHold.Button(gui, start, "Hold Start hunt to start it", UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, start, UiIcon.Play, "Start hunt", Color.Style.Action.Resume)))
		{
			AthRequests.StartCommunity();
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Stop, "Cancel", Color.Style.Action.Stop))
		{
			AthRequests.Stop();
		}
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height,
			ImWindowAnchor.MiddleRight);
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
			DrawContent(gui);
			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private void DrawContent(ImGui gui)
	{
		if (_offeringNewLobby)
		{
			DrawNewLobbyQuestion(gui);
			return;
		}

		DrawPlayers(gui);
		DrawSetupChoices(gui);
	}

	private void DrawNewLobbyQuestion(ImGui gui)
	{
		gui.Text("Someone else hosts this lobby, so ATH cannot run a Community Medal Hunt in it.".AsSpan(),
			UiText.Default(gui), true);
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect lobby = UiWidgets.Column(gui, row, 0, 2);

		if (UiHold.Button(gui, lobby, "Hold New lobby to open it", UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, lobby, UiIcon.People, "New lobby", Color.Style.Action.Resume)))
		{
			_offeringNewLobby = false;
			AthRequests.OpenCommunityLobby();
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Back, "Cancel", Color.Style.Action.Skip))
		{
			_offeringNewLobby = false;
		}
	}
}
