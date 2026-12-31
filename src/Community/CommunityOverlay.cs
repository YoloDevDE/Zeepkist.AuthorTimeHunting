using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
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
///     The Team Panel of a Community Medal Hunt, for every player with the mod: what the next level waits for, and
///     the lobby - each player's best time on the level, whether they took it, and their medals in the hunt, or in a
///     hunt for points their team's or their own. The HUD Editor shows it made up.
/// </summary>
public class CommunityOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "Team Panel";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.24f;
	private const float _minWidth = 360f;
	private const float _maxWidth = 540f;

	/// <summary>How many players the panel lists before it only adds the player's own row.</summary>
	private const int _maxRows = 8;

	/// <summary>How tall the head with the lobby's medals is, in rows, and how big its count is.</summary>
	private const float _headRows = 1.7f;

	private const float _countSize = 2f;

	/// <summary>The columns' shares of the panel's width; the medal column is one row high and the name takes the rest.</summary>
	private const float _rankShare = 0.08f;

	private const float _timeShare = 0.2f;

	private const float _medalsShare = 0.12f;

	/// <summary>How big the column titles are, as a multiple of the theme's text.</summary>
	private const float _titleSize = 0.8f;

	/// <summary>What the panel is taken to need before it has been drawn once.</summary>
	private const float _fallbackRows = 12f;

	/// <summary>The medals the made-up hunt's lobby and the player have.</summary>
	private const int _sampleTeamScore = 7;

	private const int _sampleScore = 3;

	/// <summary>What a time column says for a player without one.</summary>
	private const string _noTime = "-";

	private readonly FinishWatch _finishes;

	private readonly MedalArt _medals;

	private readonly SnipeLog _snipes;

	private readonly CommunityWatch _watch;

	private float _contentHeight;

	private bool _mouseOverWindow;

	/// <summary>Whether the panel was drawn made up last frame.</summary>
	private bool _sampled;

	public CommunityOverlay(CommunityWatch watch, FinishWatch finishes, SnipeLog snipes, MedalArt medals)
	{
		_watch = watch;
		_finishes = finishes;
		_snipes = snipes;
		_medals = medals;
	}

	public bool Visible { get; set; } = true;

	/// <summary>Whether the made-up panel shows: in the HUD Editor unless the Duel Progress has its place, or in the Animation Test.</summary>
	private static bool Samples
	{
		get
		{
			ModServices services = Plugin.Instance.Services;

			if (services.AdjustUi.Testing)
			{
				return services.AnimationTest.Deck.ShowsTeamPanel;
			}

			return !services.QuickEdit.Edits(HudTarget.DuelProgress);
		}
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		CommunityMessage message = Plugin.Instance.MyConfig.ShowTeamPanel.Value ? _watch.Message ?? Sample() : null;

		KeepUnderEditor(message != null && _watch.Message == null);

		if (!Visible || message == null)
		{
			return;
		}

		try
		{
			DrawSized(gui, message);
		}
		catch (Exception e)
		{
			Logger.LogError($"CommunityOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	/// <summary>A made-up hunt while the HUD Editor is open, or null.</summary>
	private static CommunityMessage Sample()
	{
		AdjustUiRun sample = Plugin.Instance.Services.AdjustUi.Visible ? Plugin.Instance.Services.AdjustUi.Sample : null;

		if (sample == null || ZeepkistNetwork.LocalPlayer == null || !Samples)
		{
			return null;
		}

		ulong player = ZeepkistNetwork.LocalPlayer.SteamID;

		return new CommunityMessage
		{
			Goal = sample.Ctx.Settings.Goal,
			TeamScore = _sampleTeamScore,
			LevelMedalists = [player],
			Medals = new Dictionary<ulong, int> { [player] = _sampleScore }
		};
	}

	/// <summary>Where the panel stands: at the middle of the left edge, moved by its offsets.</summary>
	private static ImRect Place(ImGui gui, float width, float height)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImRect screen = gui.Canvas.SafeScreenRect;

		return new ImRect(screen.Left + UiMetrics.Margin(gui) + config.TeamPanelOffsetX.Value,
			screen.Bottom + (screen.H - height) * 0.5f - config.TeamPanelOffsetY.Value, width, height);
	}

	/// <summary>What the hunt counts for the player: the points in a hunt for them, their medals otherwise.</summary>
	private static int ScoreOf(CommunityMessage message, TeamRow row)
	{
		Dictionary<ulong, int> counts = message.ScoresPoints ? message.Points : message.Medals;

		return counts.TryGetValue(row.SteamId, out int count) ? count : 0;
	}

	/// <summary>The last column's title: "POINTS" in a hunt for them, the medals otherwise, like "ATS".</summary>
	private static string ScoreTitle(CommunityMessage message)
	{
		return message.ScoresPoints ? "POINTS" : CommunityMessage.Plural(message.Goal).ToUpperInvariant();
	}

	private TeamRow RowOf(ZeepkistNetworkPlayer player)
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

	/// <summary>How long the player has been driving the attempt they are on, or 0 while not driving and in the finish.</summary>
	private float RunningOf(ZeepkistNetworkPlayer player)
	{
		if (_finishes.HasFinished(player))
		{
			return 0f;
		}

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

		UiText.Right(gui, message.HasTeams ? "T" : "#", dim, columns[0], size);
		UiText.Draw(gui, "PLAYER", dim, columns[1], size, 0f);
		UiText.Right(gui, "THIS LEVEL", dim, columns[3], size);

		if (live)
		{
			UiText.Right(gui, "LIVE", dim, columns[4], size);
		}

		UiText.Right(gui, ScoreTitle(message), dim, columns[columns.Length - 1], size);
	}

	/// <summary>
	///     The levels the lobby took, big on the left. On the right what the next level waits for, over how many players
	///     have the level's medal.
	/// </summary>
	private void DrawHead(ImGui gui, CommunityMessage message)
	{
		ImRect head = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight() * _headRows);
		float size = gui.Style.Layout.TextSize;
		float gap = gui.Style.Layout.InnerSpacing;
		float half = head.H * 0.5f;
		string count = UiNumbers.Text(message.TeamScore);
		ImRect medal = new(head.X, head.Y, head.H, head.H);
		ImRect number = new(medal.Right + gap, head.Y, UiText.Width(gui, count, size * _countSize) + 1f, head.H);
		ImRect right = new(head.Center.x, head.Y + half, head.W * 0.5f, half);

		UiWidgets.Medal(gui, medal, _medals.Of(message.Goal), Color.Style.Text.Default);
		UiText.Draw(gui, count, Color.Style.Text.Strong, number, size * _countSize, 0f);
		UiText.Draw(gui, CommunityMessage.Plural(message.Goal), Color.Style.Text.Muted,
			new ImRect(number.Right + gap, head.Y, right.X - number.Right - gap, head.H), size, 0f);
		DrawStatus(gui, message, right);
		UiText.Right(gui, message.IsOver ? message.Result : HaveIt(message), Color.Style.Text.Muted,
			new ImRect(right.X, head.Y, right.W, half), size * _titleSize);
	}

	/// <summary>"3 of 10 have it": who in the lobby has the medal of the level being raced.</summary>
	private static string HaveIt(CommunityMessage message)
	{
		int taken = ZeepkistNetwork.PlayerList.Count(player => message.LevelMedalists.Contains(player.SteamID));

		return $"{taken} of {ZeepkistNetwork.PlayerList.Count} have it";
	}

	/// <summary>Gold, silver and bronze for the first three with a score, dim for everyone else.</summary>
	private static Color32 RankColour(int rank, int score)
	{
		if (score == 0)
		{
			return Color.Style.Text.Muted;
		}

		return rank switch
		{
			1 => Color.Zeepkist.Medal.Gold,
			2 => Color.Zeepkist.Medal.Silver,
			3 => Color.Zeepkist.Medal.Bronze,
			_ => Color.Style.Text.Muted
		};
	}

	/// <summary>The end, a pause, the snipe window in red, or the time to the next level; nothing when none of them runs.</summary>
	private void DrawStatus(ImGui gui, CommunityMessage message, ImRect row)
	{
		float size = gui.Style.Layout.TextSize;

		if (message.IsOver)
		{
			UiText.Right(gui, "Hunt over", Color.Style.Text.Strong, row, size);
			return;
		}

		if (message.Paused)
		{
			UiText.Right(gui, "Paused", Color.Style.Status.Warning, row, size);
			return;
		}

		if (_watch.Message == null)
		{
			return;
		}

		if (_watch.Snipe != null)
		{
			UiText.Right(gui, $"Snipe {CommunityMessage.Short(_watch.Snipe.Value)}", Color.Style.Status.Alert, row, size);
			return;
		}

		if (_watch.NextLevel == null)
		{
			return;
		}

		UiText.Right(gui, $"Next level {CommunityMessage.Short(_watch.NextLevel.Value)}", Color.Style.Text.Muted, row, size);
	}

	/// <summary>
	///     The players with the most medals or points, the faster on a tie, and the player's own row under a rule when it is
	///     not among them.
	/// </summary>
	private void DrawPlayers(ImGui gui, CommunityMessage message, bool live)
	{
		List<TeamRow> players = Rows().OrderByDescending(row => ScoreOf(message, row)).ThenBy(row => TeamOf(message, row))
			.ThenBy(BestOrLast).ToList();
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

	/// <summary>The lobby's players.</summary>
	private IEnumerable<TeamRow> Rows()
	{
		return ZeepkistNetwork.PlayerList.Select(RowOf);
	}

	/// <summary>
	///     One player's row; the player's own sits on a lighter band, and a time that took the level is green. The name of
	///     who just sniped it flashes red.
	/// </summary>
	private void DrawPlayer(ImGui gui, CommunityMessage message, TeamRow player, int rank, bool live)
	{
		ImRect row = Row(gui);
		ImRect[] columns = Columns(gui, row, live);
		float size = gui.Style.Layout.TextSize;
		int score = ScoreOf(message, player);
		Color32 colour = player.IsLocal ? Color.Style.Text.Yours : Color.Style.Text.Default;
		Color32 time = message.LevelMedalists.Contains(player.SteamId) ? Color.Style.Status.Positive : colour;

		if (player.IsLocal)
		{
			gui.Canvas.Rect(row, Color.Style.Surface.TileHovered, row.H * 0.2f);
		}

		DrawRank(gui, message, player, rank, columns[0]);
		UiText.Left(gui, player.Name, Color32.Lerp(UiTheme.Readable(player.NameColor), Color.Style.Status.Alert,
			_snipes.GlowOf(player.SteamId)), columns[1]);
		DrawTaken(gui, message, player, columns[2]);
		UiText.Right(gui, TimeText(player.Best), player.Best > 0f ? time : Color.Style.Text.Muted, columns[3], size);

		if (live)
		{
			UiText.Right(gui, TimeText(player.Running), Color.Style.Text.Muted, columns[4], size);
		}

		UiText.Right(gui, UiNumbers.Text(score), score == 0 ? Color.Style.Text.Muted : colour, columns[columns.Length - 1], size);
	}

	/// <summary>The player's team in its color, or without teams their rank.</summary>
	private static void DrawRank(ImGui gui, CommunityMessage message, TeamRow player, int rank, ImRect cell)
	{
		float size = gui.Style.Layout.TextSize;
		int team = TeamOf(message, player);

		if (team > 0)
		{
			UiText.Right(gui, UiNumbers.Text(team), UiTheme.Readable(TeamColors.Of(team)), cell, size);
			return;
		}

		UiText.Right(gui, UiNumbers.Text(rank), RankColour(rank, ScoreOf(message, player)), cell, size);
	}

	/// <summary>The player's team, or 0 for none.</summary>
	private static int TeamOf(CommunityMessage message, TeamRow row)
	{
		return message.Teams.TryGetValue(row.SteamId, out int team) ? team : 0;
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

	/// <summary>Imui puts a window that appears on top, which would cover the HUD Editor.</summary>
	private void KeepUnderEditor(bool sampled)
	{
		if (sampled && !_sampled)
		{
			Plugin.Instance.Services.AdjustUi.Raise();
		}

		_sampled = sampled;
	}

	/// <summary>The panel as big as its Scale and Font say, stretched as its Width and Height do.</summary>
	private void DrawSized(ImGui gui, CommunityMessage message)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImStyleSheet previous = gui.Style;
		float scale = UiScale.Factor(config.TeamPanelScale.Value);

		UiScale.Push(gui, scale, UiScale.Factor(config.TeamPanelFont.Value));
		UiScale.Stretch(gui, UiScale.Factor(config.TeamPanelHeight.Value));

		try
		{
			DrawWindow(gui, message, scale * UiScale.Factor(config.TeamPanelWidth.Value));
		}
		finally
		{
			gui.Style = previous;
		}
	}

	private void DrawWindow(ImGui gui, CommunityMessage message, float widthScale)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth) * widthScale;
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
		ImRect rect = Place(gui, width, height);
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
			QuickEditFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius, HudTarget.TeamPanel);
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
