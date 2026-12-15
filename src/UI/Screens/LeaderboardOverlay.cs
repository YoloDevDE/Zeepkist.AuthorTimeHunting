using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     ATH's own leaderboard, with the author and gold times standing in it as if they were two
///     more players in the lobby.
/// </summary>
public class LeaderboardOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "Leaderboard";

	private const string _authorLabel = "AT";
	private const string _goldLabel = "GOLD";

	private const float _widthFraction = 0.25f;
	private const float _minWidth = 330f;
	private const float _maxWidth = 480f;

	private const int _maxRows = 8;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	private const float _refreshInterval = 0.1f;

	/// <summary>The rank column's share of the table; name and time split the rest.</summary>
	private const float _rankShare = 0.1f;

	private static readonly Comparison<LeaderboardEntry> _byTime = (left, right) => left.Time.CompareTo(right.Time);

	private readonly List<LeaderboardEntry> _entries = [];

	private Level _builtLevel;

	private float _builtYourTime;

	private float _contentHeight;
	private bool _mouseOverWindow;

	private float _nextRefresh;

	public AthController ActiveRun { get; set; }

	public bool Visible { get; set; } = true;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		AthController run = ActiveRun;

		if (!Visible || run?.Ctx.CurrentLevel == null || !Plugin.Instance.MyConfig.LeaderboardMedals.Value)
		{
			return;
		}

		try
		{
			Draw(gui, run.Ctx);
		}
		catch (Exception e)
		{
			Logger.LogError($"LeaderboardOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	private void Draw(ImGui gui, AthCtx ctx)
	{
		Refresh(ctx);

		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);

		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, Height(gui),
			ImWindowAnchor.MiddleRight);

		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags))
		{
			return;
		}

		try
		{
			DrawTable(gui);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private void DrawTable(ImGui gui)
	{
		int first = FirstVisible();
		int last = Mathf.Min(first + _maxRows, _entries.Count);

		gui.BeginTable(3);
		gui.TableSetColumnWidth(0, gui.GetLayoutWidth() * _rankShare);

		for (int i = first; i < last; i++)
		{
			DrawRow(gui, _entries[i], i + 1);
		}

		gui.EndTable();
	}

	private static void DrawRow(ImGui gui, LeaderboardEntry entry, int rank)
	{
		ImTextSettings right = new(gui.Style.Layout.TextSize, 1f);
		Color32 rankColour = entry.IsLocal ? UiText.Default(gui) : UiText.Muted(gui);

		gui.TableNextRow();
		gui.TableNextColumn();
		gui.Text(UiNumbers.Text(rank).AsSpan(), rankColour);
		gui.TableNextColumn();
		gui.Text(entry.Name.AsSpan(), entry.Colour);
		gui.TableNextColumn();
		gui.Text(entry.Text.AsSpan(), in right, entry.Colour);
	}

	private static float YourTime(AthCtx ctx)
	{
		float round = ZeepkistNetwork.LocalPlayer?.CurrentResult?.Time ?? -1f;

		if (round > 0f)
		{
			return round;
		}

		return ctx.CurrentLevel.PersonalBestTime > 0f ? ctx.CurrentLevel.PersonalBestTime : -1f;
	}

	private void Refresh(AthCtx ctx)
	{
		float yourTime = YourTime(ctx);
		Level level = ctx.CurrentLevel;

		if (ReferenceEquals(level, _builtLevel)
		    && Mathf.Approximately(yourTime, _builtYourTime)
		    && Time.unscaledTime < _nextRefresh)
		{
			return;
		}

		_builtLevel = level;
		_builtYourTime = yourTime;
		_nextRefresh = Time.unscaledTime + _refreshInterval;

		Build(ctx, yourTime);
	}

	private void Build(AthCtx ctx, float yourTime)
	{
		Level level = ctx.CurrentLevel;

		_entries.Clear();
		_entries.Add(Medal(_authorLabel, (float)level.AuthorTime, Color.Zeepkist.Medal.AuthorText, yourTime));
		_entries.Add(Medal(_goldLabel, (float)level.GoldTime, Color.Zeepkist.Medal.Gold, yourTime));

		AddPlayers(yourTime);

		_entries.Sort(_byTime);
	}

	private void AddPlayers(float yourTime)
	{
		List<ZeepkistNetworkPlayer> players = ZeepkistNetwork.PlayerList;

		if (players == null)
		{
			return;
		}

		foreach (ZeepkistNetworkPlayer player in players)
		{
			if (player == null)
			{
				continue;
			}

			bool local = player == ZeepkistNetwork.LocalPlayer;
			float time = local ? yourTime : player.CurrentResult?.Time ?? -1f;

			if (time <= 0f)
			{
				continue;
			}

			_entries.Add(new LeaderboardEntry(player.Username, time,
				local ? Color.Style.Text.Strong : Color.Style.Text.Default, local,
				TimeFormatter.FormatTime(time)));
		}
	}

	private static LeaderboardEntry Medal(string name, float time, Color32 colour, float yourTime)
	{
		string text = yourTime > 0f ? TimeFormatter.FormatDelta(yourTime - time) : TimeFormatter.FormatTime(time);

		return new LeaderboardEntry(name, time, colour, false, text);
	}

	private int FirstVisible()
	{
		if (_entries.Count <= _maxRows)
		{
			return 0;
		}

		int local = _entries.FindIndex(entry => entry.IsLocal);

		if (local < 0)
		{
			return 0;
		}

		return Mathf.Clamp(local - _maxRows / 2, 0, _entries.Count - _maxRows);
	}

	private float Height(ImGui gui)
	{
		return UiMetrics.WindowHeight(gui, _contentHeight, 4f);
	}
}
