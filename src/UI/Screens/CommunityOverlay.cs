using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Community;
using AuthorTimeHunting.UI.Hud;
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
///     The Community Medal Hunt's HUD, for every player with the mod, the host included: the medal and its time, the
///     team score, the clock and the countdown to the next level, and the lobby's medals under it. The host also gets
///     the singleplayer controls at the bottom.
/// </summary>
public class CommunityOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "Community Medal Hunt";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	private const float _widthFraction = 0.22f;
	private const float _minWidth = 320f;
	private const float _maxWidth = 480f;

	/// <summary>How big the clock is, as a multiple of the theme's text.</summary>
	private const float _clockSize = 1.4f;

	/// <summary>How many players the scoreboard lists before it only adds the player's own row.</summary>
	private const int _maxRows = 5;

	/// <summary>The rank column's share of the scoreboard; name and medals split the rest.</summary>
	private const float _rankShare = 0.12f;

	/// <summary>What the overlay is taken to need before it has been drawn once.</summary>
	private const float _fallbackRows = 9f;

	/// <summary>How tall the host's control tiles are, as a multiple of a normal button.</summary>
	private const float _controlsSize = 1.3f;

	private readonly MedalArt _medals;

	private readonly CommunityWatch _watch;

	private float _contentHeight;

	private bool _mouseOverWindow;

	public CommunityOverlay(CommunityWatch watch, MedalArt medals)
	{
		_watch = watch;
		_medals = medals;
	}

	public bool Visible { get; set; } = true;

	/// <summary>The hunt this player hosts, or null when they only race in it.</summary>
	public CommunityController Hunt { get; set; }

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible || _watch.Message == null)
		{
			return;
		}

		try
		{
			DrawWindow(gui, _watch.Message);
		}
		catch (Exception e)
		{
			Logger.LogError($"CommunityOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	/// <summary>A time left as the race clock shows one: 23:07.</summary>
	private static string Clock(TimeSpan time)
	{
		return $"{(int)time.TotalMinutes}:{time.Seconds:D2}";
	}

	private static void DrawOver(ImGui gui, CommunityMessage message)
	{
		UiText.Paragraph(gui, $"Hunt over - {message.Result}", Color.Style.Text.Default);
		UiText.Left(gui, $"Team {message.TeamScore}", Color.Style.Text.Muted, gui.AddLayoutRectWithSpacing(
			gui.GetLayoutWidth(), gui.GetRowHeight()));
	}

	/// <summary>The team score on the left; on the right what the next level waits for, the snipe window in red.</summary>
	private void DrawCountdown(ImGui gui, CommunityMessage message)
	{
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize;

		UiText.Left(gui, $"Team {message.TeamScore}", Color.Style.Text.Default, row);

		if (message.Paused)
		{
			UiText.Right(gui, "Paused", Color.Style.Status.Warning, row, size);
			return;
		}

		if (_watch.Snipe != null)
		{
			UiText.Right(gui, $"Snipe {Clock(_watch.Snipe.Value)}", Color.Style.Status.Alert, row, size);
			return;
		}

		if (_watch.NextLevel == null)
		{
			return;
		}

		UiText.Right(gui, $"Next level {Clock(_watch.NextLevel.Value)}", Color.Style.Text.Muted, row, size);
	}

	/// <summary>The players with the most medals, and the player's own row under them when it is not among them.</summary>
	private static void DrawScoreboard(ImGui gui)
	{
		List<ZeepkistNetworkPlayer> players = ZeepkistNetwork.PlayerList.OrderByDescending(p => p.ChampionshipPoints.x)
			.ToList();
		ulong local = ZeepkistNetwork.LocalPlayer == null ? 0 : ZeepkistNetwork.LocalPlayer.SteamID;
		int localRank = players.FindIndex(player => player.SteamID == local);

		UiWidgets.Rule(gui);
		gui.BeginTable(3);
		gui.TableSetColumnWidth(0, gui.GetLayoutWidth() * _rankShare);

		for (int i = 0; i < Mathf.Min(_maxRows, players.Count); i++)
		{
			DrawPlayer(gui, players[i], i + 1, players[i].SteamID == local);
		}

		if (localRank >= _maxRows)
		{
			DrawPlayer(gui, players[localRank], localRank + 1, true);
		}

		gui.EndTable();
	}

	private static void DrawPlayer(ImGui gui, ZeepkistNetworkPlayer player, int rank, bool isLocal)
	{
		ImTextSettings right = new(gui.Style.Layout.TextSize, 1f);
		Color32 colour = isLocal ? Color.Style.Text.Yours : Color.Style.Text.Default;

		gui.TableNextRow();
		gui.TableNextColumn();
		gui.Text(UiNumbers.Text(rank).AsSpan(), Color.Style.Text.Muted);
		gui.TableNextColumn();
		gui.Text(player.GetTaggedUsername().AsSpan(), colour);
		gui.TableNextColumn();
		gui.Text(UiNumbers.Text(player.ChampionshipPoints.x).AsSpan(), in right, colour);
	}

	private void DrawWindow(ImGui gui, CommunityMessage message)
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
			DrawHunt(gui, message);
			DrawScoreboard(gui);
			DrawControls(gui);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>Skip, Broken, Pause, Restart and Stop, for the host only, working on the whole lobby's hunt.</summary>
	private void DrawControls(ImGui gui)
	{
		CommunityController hunt = Hunt;

		if (hunt == null)
		{
			return;
		}

		bool racing = hunt.Racing;
		bool paused = hunt.Ctx.Paused;
		float height = UiMetrics.ButtonHeight(gui) * _controlsSize;

		UiWidgets.Rule(gui);
		ImRect strip = ControlPanel.Centred(gui, gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), height), height);

		if (UiWidgets.IconTile(gui, ControlPanel.Tile(gui, strip, 0), UiIcon.Skip, "Skip", Color.Style.Action.Skip,
			    racing))
		{
			hunt.SkipLevel();
		}

		if (UiWidgets.IconTile(gui, ControlPanel.Tile(gui, strip, 1), UiIcon.Warning, "Broken",
			    Color.Style.Action.Broken, racing))
		{
			hunt.SkipBroken();
		}

		if (UiWidgets.IconTile(gui, ControlPanel.Tile(gui, strip, 2), paused ? UiIcon.Play : UiIcon.Pause,
			    paused ? "Resume" : "Pause", paused ? Color.Style.Action.Resume : Color.Style.Action.Pause,
			    racing || paused))
		{
			hunt.TogglePause();
		}

		if (UiWidgets.IconTile(gui, ControlPanel.Tile(gui, strip, 3), UiIcon.Restart, "Restart",
			    Color.Style.Action.Restart, true))
		{
			AthRequests.Restart();
		}

		if (UiWidgets.IconTile(gui, ControlPanel.Tile(gui, strip, 4), UiIcon.Stop, "Stop", Color.Style.Action.Stop,
			    true))
		{
			AthRequests.Stop();
		}
	}

	private void DrawHunt(ImGui gui, CommunityMessage message)
	{
		if (message.IsOver)
		{
			DrawOver(gui, message);
			return;
		}

		DrawTarget(gui, message);
		DrawCountdown(gui, message);
	}

	/// <summary>The medal and its time on the left, the hunt's clock big on the right.</summary>
	private void DrawTarget(ImGui gui, CommunityMessage message)
	{
		float height = gui.GetRowHeight() * _clockSize;
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), height);
		ImRect medal = row.TakeLeft(height, gui.Style.Layout.Spacing, out ImRect rest);
		string target = $"{RunSettings.LabelOf(message.Goal)} {TimeFormatter.FormatTime(message.TargetTime)}";

		UiWidgets.Medal(gui, medal, _medals.Of(message.Goal), Color.Style.Text.Default);
		UiText.Left(gui, target, Color.Style.Text.Default, rest);
		UiText.Right(gui, Clock(_watch.Clock), Color.Style.Text.Default, rest, gui.Style.Layout.TextSize * _clockSize);
	}
}
