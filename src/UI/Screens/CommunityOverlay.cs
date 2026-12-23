using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Community;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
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
///     The Team Panel of a Community Medal Hunt, for every player with the mod: what the next level waits for, and
///     the lobby - each player's best time on the level, whether they took it, and their medals in the hunt, or in a
///     Free4All their points.
/// </summary>
public class CommunityOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "Team Panel";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	private const float _widthFraction = 0.22f;
	private const float _minWidth = 320f;
	private const float _maxWidth = 480f;

	/// <summary>How many players the panel lists before it only adds the player's own row.</summary>
	private const int _maxRows = 5;

	/// <summary>The columns' shares of the panel's width; the medal column is one row high and the name takes the rest.</summary>
	private const float _rankShare = 0.08f;

	private const float _timeShare = 0.24f;

	private const float _medalsShare = 0.12f;

	/// <summary>How big the column titles are, as a multiple of the theme's text.</summary>
	private const float _titleSize = 0.8f;

	/// <summary>What the panel is taken to need before it has been drawn once.</summary>
	private const float _fallbackRows = 8f;

	/// <summary>What a time column says for a player without one.</summary>
	private const string _noTime = "-";

	private readonly FakePlayers _fakes;

	private readonly MedalArt _medals;

	private readonly CommunityWatch _watch;

	private float _contentHeight;

	private bool _mouseOverWindow;

	public CommunityOverlay(CommunityWatch watch, MedalArt medals, FakePlayers fakes)
	{
		_watch = watch;
		_medals = medals;
		_fakes = fakes;
	}

	public bool Visible { get; set; } = true;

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

	/// <summary>What the hunt counts for the player: their points in a Free4All, their medals otherwise.</summary>
	private static int ScoreOf(CommunityMessage message, TeamRow row)
	{
		Dictionary<ulong, int> counts = message.Free4All ? message.Points : message.Medals;

		return counts.TryGetValue(row.SteamId, out int count) ? count : 0;
	}

	/// <summary>The last column's title: "POINTS" in a Free4All, the medals otherwise, like "ATS".</summary>
	private static string ScoreTitle(CommunityMessage message)
	{
		return message.Free4All ? "POINTS" : CommunityMessage.Plural(message.Goal).ToUpperInvariant();
	}

	private static TeamRow RowOf(ZeepkistNetworkPlayer player)
	{
		return new TeamRow
		{
			SteamId = player.SteamID,
			Name = player.GetTaggedUsername(),
			NameColor = player.IsLocal ? PlayerManager.Instance.GetChatColor() : player.chatColor,
			IsLocal = player.IsLocal,
			Best = BestOf(player),
			Running = RunningOf(player)
		};
	}

	/// <summary>The player's best time on the level being raced, or 0 for none.</summary>
	private static float BestOf(ZeepkistNetworkPlayer player)
	{
		float time = player.CurrentResult?.Time ?? 0f;

		return time > 0f ? time : 0f;
	}

	/// <summary>Sorts a player without a time after every player with one.</summary>
	private static float BestOrLast(TeamRow row)
	{
		return row.Best > 0f ? row.Best : float.MaxValue;
	}

	/// <summary>How long the player has been driving the attempt they are on, or 0 while they are not driving.</summary>
	private static float RunningOf(ZeepkistNetworkPlayer player)
	{
		if (player.IsLocal)
		{
			return GameStateObserver.IsRacing ? (float)GameStateObserver.RunTime : 0f;
		}

		if (player.Zeepkist == null || player.Zeepkist.isDead)
		{
			return 0f;
		}

		return player.Zeepkist.displayRuntime;
	}

	private static string TimeText(float time)
	{
		return time > 0f ? TimeFormatter.FormatTime(time) : _noTime;
	}

	/// <summary>
	///     The panel's columns in <paramref name="row" />: rank, name, the goal medal, best time on the level, the
	///     running time if shown, and medals or points in the hunt.
	/// </summary>
	private static ImRect[] Columns(ImGui gui, ImRect row, bool live)
	{
		float gap = gui.Style.Layout.InnerSpacing;
		List<float> widths = [row.W * _rankShare, 0f, row.H, row.W * _timeShare];

		if (live)
		{
			widths.Add(row.W * _timeShare);
		}

		widths.Add(row.W * _medalsShare);
		widths[1] = row.W - widths.Sum() - gap * (widths.Count - 1);

		ImRect[] columns = new ImRect[widths.Count];
		float x = row.X;

		for (int i = 0; i < widths.Count; i++)
		{
			columns[i] = new ImRect(x, row.Y, widths[i], row.H);
			x += widths[i] + gap;
		}

		return columns;
	}

	private static ImRect Row(ImGui gui)
	{
		return gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight());
	}

	/// <summary>The column titles, small and dim: what each column of the rows under them holds.</summary>
	private static void DrawTitles(ImGui gui, CommunityMessage message, bool live)
	{
		ImRect[] columns = Columns(gui, Row(gui), live);
		float size = gui.Style.Layout.TextSize * _titleSize;
		Color32 dim = Color.Style.Text.Muted;

		UiText.Right(gui, "#", dim, columns[0], size);
		UiText.Wrapped(gui, "PLAYER", dim, columns[1], size);
		UiText.Right(gui, "THIS LEVEL", dim, columns[3], size);

		if (live)
		{
			UiText.Right(gui, "LIVE", dim, columns[4], size);
		}

		UiText.Right(gui, ScoreTitle(message), dim, columns[columns.Length - 1], size);
	}

	/// <summary>The levels the lobby took on the left; on the right what the next level waits for. Once it is over, the result.</summary>
	private void DrawHead(ImGui gui, CommunityMessage message)
	{
		ImRect row = Row(gui);

		if (message.IsOver)
		{
			UiText.Left(gui, $"Hunt over - {message.Result}", Color.Style.Text.Strong, row);
			return;
		}

		string lobby = message.Free4All ? "LOBBY" : "TEAM";

		UiText.Left(gui, $"{lobby}  {message.TeamScore} {CommunityMessage.Plural(message.Goal)}", Color.Style.Text.Strong,
			row);
		DrawCountdown(gui, message, row);
	}

	/// <summary>Paused, the snipe window in red, or the time to the next level; nothing when none of them runs.</summary>
	private void DrawCountdown(ImGui gui, CommunityMessage message, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;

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

	/// <summary>
	///     The players with the most medals or points, the faster on a tie, and the player's own row under a rule when it is
	///     not among them.
	/// </summary>
	private void DrawPlayers(ImGui gui, CommunityMessage message, bool live)
	{
		List<TeamRow> players = Rows().OrderByDescending(row => ScoreOf(message, row)).ThenBy(BestOrLast).ToList();
		int localRank = players.FindIndex(row => row.IsLocal);

		for (int i = 0; i < Mathf.Min(_maxRows, players.Count); i++)
		{
			DrawPlayer(gui, message, players[i], i + 1, live);
		}

		if (localRank < _maxRows)
		{
			return;
		}

		UiWidgets.Rule(gui);
		DrawPlayer(gui, message, players[localRank], localRank + 1, live);
	}

	/// <summary>The lobby's players, and the Debug Panel's fake players.</summary>
	private IEnumerable<TeamRow> Rows()
	{
		IEnumerable<TeamRow> fakes = _fakes.Players.Select(fake => new TeamRow
		{
			SteamId = fake.SteamID, Name = fake.Username, NameColor = _fakes.ColorOf(fake.SteamID), Best = fake.Time
		});

		return ZeepkistNetwork.PlayerList.Select(RowOf).Concat(fakes);
	}

	/// <summary>One player's row; the player's own sits on a lighter band.</summary>
	private void DrawPlayer(ImGui gui, CommunityMessage message, TeamRow player, int rank, bool live)
	{
		ImRect row = Row(gui);
		ImRect[] columns = Columns(gui, row, live);
		float size = gui.Style.Layout.TextSize;
		Color32 colour = player.IsLocal ? Color.Style.Text.Yours : Color.Style.Text.Default;

		if (player.IsLocal)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.Tile);
		}

		UiText.Right(gui, UiNumbers.Text(rank), Color.Style.Text.Muted, columns[0], size);
		UiText.Left(gui, player.Name, player.NameColor, columns[1]);
		DrawTaken(gui, message, player, columns[2]);
		UiText.Right(gui, TimeText(player.Best), colour, columns[3], size);

		if (live)
		{
			UiText.Right(gui, TimeText(player.Running), Color.Style.Text.Muted, columns[4], size);
		}

		UiText.Right(gui, UiNumbers.Text(ScoreOf(message, player)), colour, columns[columns.Length - 1], size);
	}

	/// <summary>The goal medal, for a player who took the level being raced.</summary>
	private void DrawTaken(ImGui gui, CommunityMessage message, TeamRow player, ImRect cell)
	{
		if (!message.LevelMedalists.Contains(player.SteamId))
		{
			return;
		}

		UiWidgets.Medal(gui, cell, _medals.Of(message.Goal), Color.Style.Text.Default);
	}

	private void DrawWindow(ImGui gui, CommunityMessage message)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, height,
			ImWindowAnchor.MiddleLeft);
		bool live = Plugin.Instance.MyConfig.LiveTimes.Value;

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
			DrawHead(gui, message);
			UiWidgets.Rule(gui);
			DrawTitles(gui, message, live);
			DrawPlayers(gui, message, live);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}
}
