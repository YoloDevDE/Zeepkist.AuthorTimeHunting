using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     How everyone in a duel is doing: a progress bar each, the leader on top. It stands where a multiplayer hunt has its
///     Team Panel, at the size that one is set to, as there is never both.
/// </summary>
public class DuelBar(DuelService duel, MedalArt medals) : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Duel Progress";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoCloseButton | ImWindowFlag.NoTitleBar | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.2f;

	private const float _minWidth = 300f;

	private const float _maxWidth = 460f;

	/// <summary>What the panel is taken to need before it has been drawn once.</summary>
	private const float _fallbackRows = 6f;

	private const float _nameRows = 1.2f;

	private const float _barRows = 0.5f;

	private const float _noteRows = 1f;

	private const float _noteSize = 0.85f;

	/// <summary>The room between two players, in rows.</summary>
	private const float _gapRows = 0.6f;

	/// <summary>How much of the name's row the count has.</summary>
	private const float _countShare = 0.35f;

	private float _contentHeight;

	private bool _mouseOverWindow;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!duel.IsOnScreen)
		{
			return;
		}

		try
		{
			DrawSized(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelBar: Draw failed: {e.Message}\n{e.StackTrace}");
		}
	}

	private void DrawSized(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImStyleSheet previous = gui.Style;
		float scale = UiScale.Factor(config.TeamPanelScale.Value);

		UiScale.Push(gui, scale, UiScale.Factor(config.TeamPanelFont.Value));
		UiScale.Stretch(gui, UiScale.Factor(config.TeamPanelHeight.Value));

		try
		{
			DrawWindow(gui, scale * UiScale.Factor(config.TeamPanelWidth.Value));
		}
		finally
		{
			gui.Style = previous;
		}
	}

	private void DrawWindow(ImGui gui, float widthScale)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth) * widthScale;
		float height = UiMetrics.WindowHeight(gui, _contentHeight, _fallbackRows);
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
			DrawPlayers(gui);
			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private static ImRect Place(ImGui gui, float width, float height)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImRect screen = gui.Canvas.SafeScreenRect;

		return new ImRect(screen.Left + UiMetrics.Margin(gui) + config.TeamPanelOffsetX.Value,
			screen.Bottom + (screen.H - height) * 0.5f - config.TeamPanelOffsetY.Value, width, height);
	}

	private void DrawPlayers(ImGui gui)
	{
		string player = ZeepkistNetwork.LocalPlayer?.GetTaggedUsername() ?? "You";
		List<(string Name, DuelScore Score, string Note)> rows = duel.Rivals
			.Select(rival => (rival.Name, rival.Score, NoteOf(rival.Score, rival.Gone))).ToList();

		rows.Insert(0, (player, duel.Score, NoteOf(duel.Score, false)));

		int full = duel.Rules.EndTargets > 0 ? duel.Rules.EndTargets : Mathf.Max(1, rows.Max(row => row.Score.Targets));
		List<(string Name, DuelScore Score, string Note)> ranked = rows.OrderByDescending(row => row.Score.Targets)
			.ThenBy(row => row.Score.LastTargetMs).ToList();

		for (int i = 0; i < ranked.Count; i++)
		{
			gui.AddSpacing(i == 0 ? 0f : gui.GetRowHeight() * _gapRows);
			DrawPlayer(gui, ranked[i].Name, ranked[i].Score, ranked[i].Note, full);
		}
	}

	/// <summary>The name and the medals, the bar under them, and under that where on the hunt the player is.</summary>
	private void DrawPlayer(ImGui gui, string name, DuelScore score, string note, int full)
	{
		bool own = ReferenceEquals(score, duel.Score);
		float size = gui.Style.Layout.TextSize;
		ImRect head = UiMetrics.Row(gui, _nameRows);
		ImRect bar = UiMetrics.Row(gui, _barRows);
		ImRect foot = UiMetrics.Row(gui, _noteRows);
		ImRect count = new(head.Right - head.W * _countShare, head.Y, head.W * _countShare, head.H);
		ImRect medal = new(count.Right - head.H, head.Y, head.H, head.H);
		Color32 color = own ? Color.Style.Text.Yours : Color.Style.Status.Overtime;

		UiText.Left(gui, name, color, new ImRect(head.X, head.Y, head.W - count.W, head.H));
		UiText.Right(gui, CountOf(score), Color.Style.Text.Strong,
			new ImRect(count.X, count.Y, count.W - medal.W - gui.Style.Layout.InnerSpacing, count.H), size);
		UiWidgets.Medal(gui, medal, medals.Of(duel.Rules.Goal), Color.Style.Text.Default);

		gui.Canvas.Rect(bar, Color.Style.Surface.TileHovered, bar.H * 0.5f);
		DrawFill(gui, bar, Mathf.Clamp01((float)score.Targets / full), color);
		UiText.Draw(gui, note, Color.Style.Text.Muted, foot, size * _noteSize, 0f);
	}

	private static void DrawFill(ImGui gui, ImRect bar, float share, Color32 color)
	{
		if (share <= 0f)
		{
			return;
		}

		gui.Canvas.Rect(new ImRect(bar.X, bar.Y, Mathf.Max(bar.H, bar.W * share), bar.H), color, bar.H * 0.5f);
	}

	private string CountOf(DuelScore score)
	{
		return duel.Rules.EndTargets > 0 ? $"{score.Targets} / {duel.Rules.EndTargets}" : UiNumbers.Text(score.Targets);
	}

	/// <summary>"Level 7 - 23:10 played", or why nothing more comes from them.</summary>
	private static string NoteOf(DuelScore score, bool gone)
	{
		if (gone)
		{
			return "Out of the duel";
		}

		string time = TimeFormatter.FormatDuration(score.SpentMs);

		if (score.Over)
		{
			return $"Done after {time}";
		}

		return score.Level == 0 ? "Getting ready" : $"Level {score.Level} - {time} played";
	}
}
