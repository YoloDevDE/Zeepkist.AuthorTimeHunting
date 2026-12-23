using System;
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

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     A small window on the lobby the player is in: its name, how many players are in it and whether it is public.
///     Read every frame from what the server last sent, so a change shows the moment it arrives.
/// </summary>
public class LobbyMonitor : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Lobby Monitor";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private const float _widthFraction = 0.2f;

	private const float _minWidth = 320f;

	private const float _maxWidth = 440f;

	/// <summary>The rows the window is tall before it has measured what it holds.</summary>
	private const float _fallbackRows = 5f;

	private float _contentHeight;

	private bool _mouseOverWindow;

	public bool Visible { get; set; }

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
			Logger.LogError($"LobbyMonitor: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	private static void DrawLobby(ImGui gui)
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;

		gui.Separator("LOBBY".AsSpan());

		if (!GameStateObserver.IsInOnlineLobby || lobby == null)
		{
			gui.Text("Not in an online lobby.".AsSpan(), UiText.Muted(gui));
			return;
		}

		int players = ZeepkistNetwork.PlayerList?.Count ?? 0;

		UiWidgets.BeginLines(gui);
		UiWidgets.Line(gui, "Name", lobby.Name ?? "", Color.Style.Text.LevelName);
		UiWidgets.Line(gui, "Players", $"{players} / {lobby.MaxPlayerCount}", Color.Style.Text.Default);
		UiWidgets.Line(gui, "Visibility", lobby.IsPublic ? "Public" : "Private", VisibilityColor(lobby.IsPublic));
		gui.EndTable();
	}

	private static Color32 VisibilityColor(bool isPublic)
	{
		return isPublic ? Color.Style.Status.Good : Color.Style.Status.Warning;
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height,
			ImWindowAnchor.TopCenter);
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
			DrawLobby(gui);
			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}

		if (!open)
		{
			Visible = false;
		}
	}
}
