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
///     the lobby - each player's best time on the level, whether they took it, the attempt they are on right now, and
///     their medals in the hunt, or in a hunt for points their team's or their own. The HUD Editor shows it made up.
/// </summary>
public class CommunityOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "Team Panel";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoCloseButton | ImWindowFlag.NoTitleBar | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.27f;
	private const float _minWidth = 400f;
	private const float _maxWidth = 590f;

	/// <summary>How many players the panel lists before it only adds the player's own row.</summary>
	private const int _maxRows = 8;

	/// <summary>The columns' shares of the panel's width. The medal is as wide as a row is high, the name takes the rest.</summary>
	private const float _rankShare = 0.045f;

	private const float _timeShare = 0.18f;

	private const float _medalsShare = 0.12f;

	/// <summary>How big the column titles are, as a multiple of the theme's text.</summary>
	private const float _titleSize = 0.8f;

	/// <summary>What the panel is taken to need before it has been drawn once.</summary>
	private const float _fallbackRows = 12f;

	/// <summary>The medals the made-up hunt's lobby and the player have.</summary>
	private const int _sampleTeamScore = 7;

	private const int _sampleScore = 3;

	/// <summary>How wide the symbol's column is, in row heights, so the symbol stands closer to the time it belongs to.</summary>
	private const float _stateRows = 1.4f;

	/// <summary>How much room a symbol has around it, as a share of its row.</summary>
	private const float _symbolPad = 0.14f;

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

			return !services.HudPanel.Edits(HudTarget.DuelProgress);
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

	/// <summary>Where the panel stands: at the middle of the left edge, moved by its offsets, but never off the screen.</summary>
	private static ImRect Place(ImGui gui, float width, float height)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImRect screen = gui.Canvas.SafeScreenRect;

		float x = screen.Left + UiMetrics.Margin(gui) + config.TeamPanelOffsetX.Value;
		float y = screen.Bottom + (screen.H - height) * 0.5f - config.TeamPanelOffsetY.Value;

		return new ImRect(Mathf.Clamp(x, screen.Left, Mathf.Max(screen.Left, screen.Right - width)),
			Mathf.Clamp(y, Mathf.Min(screen.Bottom, screen.Top - height), screen.Top - height), width, height);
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
			Running = RunningOf(player),
			Finished = GameStateObserver.IsRacing && _finishes.HasFinished(player)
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
			return GameStateObserver.IsDrivingAttempt ? (float)GameStateObserver.RunTime : 0f;
		}

		if (player.Zeepkist == null || player.Zeepkist.isDead || player.Zeepkist.isPhotoMode)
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
	///     The panel's columns in <paramref name="row" />: rank, name, the goal medal, best time on the level, what the
	///     player does, the time of the attempt they are on, and medals or points in the hunt.
	/// </summary>
	private static ImRect[] Columns(ImGui gui, ImRect row)
	{
		float gap = gui.Style.Layout.InnerSpacing;
		float time = row.W * _timeShare;
		float[] widths = [row.W * _rankShare, 0f, row.H, time, row.H * _stateRows, time, row.W * _medalsShare];

		widths[1] = row.W - widths.Sum() - gap * (widths.Length - 1);

		ImRect[] columns = new ImRect[widths.Length];
		float x = row.X;

		for (int i = 0; i < widths.Length; i++)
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
	private static void DrawTitles(ImGui gui, CommunityMessage message)
	{
		ImRect[] columns = Columns(gui, Row(gui));
		float size = gui.Style.Layout.TextSize * _titleSize;
		Color32 dim = Color.Style.Text.Muted;

		UiText.Right(gui, message.HasTeams ? "T" : "#", dim, columns[0], size);
		UiText.Draw(gui, "PLAYER", dim, columns[1], size, 0f);
		UiText.Right(gui, "THIS LEVEL", dim, columns[3], size);
		UiText.Right(gui, "ATTEMPT", dim, columns[5], size);
		UiText.Right(gui, ScoreTitle(message), dim, columns[6], size);
	}

	/// <summary>
	///     The panel's name and the medals the lobby took, over how many players have the level's and what the next level
	///     waits for.
	/// </summary>
	private void DrawHead(ImGui gui, CommunityMessage message)
	{
		float size = gui.Style.Layout.TextSize;
		string count = $"{message.TeamScore} {CommunityMessage.Plural(message.Goal)}";
		ImRect top = Row(gui);
		ImRect words = top.TakeRight(UiText.Width(gui, count, size) + 1f, gui.Style.Layout.InnerSpacing, out ImRect rest);
		ImRect medal = rest.TakeRight(top.H, gui.Style.Layout.InnerSpacing, out ImRect title);
		ImRect bottom = Row(gui);

		UiWidgets.Heading(gui, title, _windowTitle);
		UiWidgets.Medal(gui, medal, _medals.Of(message.Goal), Color.Style.Text.Default);
		UiText.Right(gui, count, Color.Style.Text.Strong, words, size);
		UiText.Left(gui, message.IsOver ? message.Result : HaveIt(message), Color.Style.Text.Muted, bottom);
		DrawStatus(gui, message, bottom);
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

		return MedalColours.OfPlace(rank);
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
			UiText.Right(gui, "Paused", Color.Style.Clock.Paused, row, size);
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
	private void DrawPlayers(ImGui gui, CommunityMessage message)
	{
		List<TeamRow> players = Rows().OrderByDescending(row => ScoreOf(message, row)).ThenBy(row => TeamOf(message, row))
			.ThenBy(BestOrLast).ToList();
		int localRank = players.FindIndex(row => row.IsLocal);

		for (int i = 0; i < Mathf.Min(_maxRows, players.Count); i++)
		{
			DrawPlayer(gui, message, players[i], i + 1);
		}

		if (localRank < _maxRows)
		{
			return;
		}

		UiWidgets.Rule(gui);
		DrawPlayer(gui, message, players[localRank], localRank + 1);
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
	private void DrawPlayer(ImGui gui, CommunityMessage message, TeamRow player, int rank)
	{
		ImRect row = Row(gui);
		ImRect[] columns = Columns(gui, row);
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
		UiText.Digits(gui, TimeText(player.Best), player.Best > 0f ? time : Color.Style.Text.Muted, columns[3], size, true);
		DrawState(gui, player, columns[4]);
		UiText.Digits(gui, TimeText(player.Running), Color.Style.Text.Muted, columns[5], size, true);
		UiText.Right(gui, UiNumbers.Text(score), score == 0 ? Color.Style.Text.Muted : colour, columns[6], size);
	}

	/// <summary>A wheel for who is on an attempt, a flag for who is in the finish, nothing for everyone else.</summary>
	private static void DrawState(ImGui gui, TeamRow player, ImRect cell)
	{
		ImRect symbol = cell.TakeRight(cell.H).WithPadding(cell.H * _symbolPad);

		if (player.Finished)
		{
			UiIcons.Draw(gui, symbol, UiIcon.Flag, Color.Style.Status.Good);
			return;
		}

		if (player.Running <= 0f)
		{
			return;
		}

		UiIcons.Draw(gui, symbol, UiIcon.Wheel, Color.Style.Status.Positive);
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
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows) - ImWindow.GetTitleBarHeight(gui);
		ImRect rect = Place(gui, width, height);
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
			DrawTitles(gui, message);
			DrawPlayers(gui, message);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}
}
