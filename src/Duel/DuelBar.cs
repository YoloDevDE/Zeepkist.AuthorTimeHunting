using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The Duel Progress on the HUD: how far everyone in a duel is and what they do right now, the player first. While its
///     settings show in the HUD Editor it is made up.
/// </summary>
public class DuelBar(DuelService duel) : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Duel Progress";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoCloseButton | ImWindowFlag.NoTitleBar | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.17f;

	private const float _minWidth = 280f;

	private const float _maxWidth = 390f;

	/// <summary>What the panel is taken to need before it has been drawn once.</summary>
	private const float _fallbackRows = 14f;

	private float _contentHeight;

	private bool _mouseOverWindow;

	/// <summary>Whether the panel was drawn made up last frame.</summary>
	private bool _sampled;

	/// <summary>Whether the HUD Editor or the Animation Test shows this element and no duel is there to show it on.</summary>
	private bool Samples
	{
		get
		{
			ModServices services = Plugin.Instance.Services;

			return !duel.ShowsScores && services.AdjustUi.Visible
			                         && (services.QuickEdit.Edits(HudTarget.DuelProgress)
			                             || services.AnimationTest.Deck.ShowsDuelProgress);
		}
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);
		KeepUnderEditor();

		if (!Plugin.Instance.MyConfig.ShowDuelProgress.Value || (!duel.ShowsScores && !_sampled))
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

	/// <summary>A window that turns up over the HUD Editor would cover it.</summary>
	private void KeepUnderEditor()
	{
		bool sampled = Samples;

		if (sampled && !_sampled)
		{
			Plugin.Instance.Services.AdjustUi.Raise();
		}

		_sampled = sampled;
	}

	private void DrawSized(ImGui gui)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImStyleSheet previous = gui.Style;
		float scale = UiScale.Factor(config.DuelProgressScale.Value);

		UiScale.Push(gui, scale, UiScale.Factor(config.DuelProgressFont.Value));
		UiScale.Stretch(gui, UiScale.Factor(config.DuelProgressHeight.Value));

		try
		{
			DrawWindow(gui, scale * UiScale.Factor(config.DuelProgressWidth.Value));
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
			QuickEditFrame.Draw(gui, rect, gui.Style.Window.Box.BorderRadius, HudTarget.DuelProgress);
			DrawPlayers(gui);
			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>At the middle of the left edge, where a multiplayer hunt has its Team Panel, moved by its offsets.</summary>
	private static ImRect Place(ImGui gui, float width, float height)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImRect screen = gui.Canvas.SafeScreenRect;

		return new ImRect(screen.Left + UiMetrics.Margin(gui) + config.DuelProgressOffsetX.Value,
			screen.Bottom + (screen.H - height) * 0.5f - config.DuelProgressOffsetY.Value, width, height);
	}

	private void DrawPlayers(ImGui gui)
	{
		List<DuelEntry> entries = _sampled ? Plugin.Instance.Services.AnimationTest.Deck.Duel.Entries() : Entries();
		RunSettings rules = _sampled ? SampleDuel.Rules : duel.Rules;
		int budget = rules.Timed ? rules.DurationMs : Mathf.Max(1, entries.Max(entry => entry.Score.SpentMs));

		foreach (DuelEntry entry in entries)
		{
			List<DuelScore> others = entries.Where(other => other != entry).Select(other => other.Score).ToList();

			entry.LeadMs = others.Select(other => other.SpentMs - entry.Score.SpentMs).DefaultIfEmpty(0).Min();
			entry.Leads = others.Count > 0 && others.All(other => entry.Score.Beats(other));
		}

		if (Plugin.Instance.MyConfig.DuelProgressLayout.Value == DuelLayout.Vertical)
		{
			DuelColumns.Draw(gui, entries, rules, budget);
			return;
		}

		DuelRows.Draw(gui, entries, rules, budget);
	}

	private List<DuelEntry> Entries()
	{
		return duel.Rivals.Select(rival => new DuelEntry(rival.Name, rival.Color, rival.Score, false, rival.Gone))
			.Prepend(new DuelEntry(PlayerName(), PlayerManager.Instance.GetChatColor(), duel.Score, true, false)).ToList();
	}

	private static string PlayerName()
	{
		return ZeepkistNetwork.LocalPlayer?.GetTaggedUsername() ?? "You";
	}
}
