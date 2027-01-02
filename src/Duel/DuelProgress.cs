using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using Imui.Core;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The Duel Progress on the HUD: how far everyone in a duel is and what they do right now, the player first. While its
///     settings show in the HUD Editor it is made up.
/// </summary>
public class DuelProgress(DuelService duel) : HudBlock("ATH Duel Progress", HudTarget.DuelProgress)
{
	private const float _widthFraction = 0.17f;

	private const float _minWidth = 280f;

	private const float _maxWidth = 390f;

	private readonly DuelLifeWatch _lives = new();

	/// <summary>Everyone in the duel this frame, the player first.</summary>
	private List<DuelEntry> _entries;

	public override HudWindow Window => Plugin.Instance.MyConfig.DuelProgressWindow;

	/// <summary>It has nothing to tuck away.</summary>
	protected override LevelCardLayout Layout => LevelCardLayout.Full;

	/// <summary>Whether the HUD Editor or the Animation Test shows this element and no duel is there to show it on.</summary>
	private bool Samples
	{
		get
		{
			ModServices services = Plugin.Instance.Services;

			return !duel.ShowsScores && services.AdjustUi.Visible && (services.HudPanel.Edits(HudTarget.DuelProgress) ||
			                                                          services.AnimationTest.Deck.ShowsDuelProgress);
		}
	}

	public override void Rest()
	{
		_lives.Forget();
	}

	public override bool Shows(RunHudView view)
	{
		return Plugin.Instance.MyConfig.ShowDuelProgress.Value && (duel.ShowsScores || Samples);
	}

	/// <summary>A lost life floods all of it, under the rows.</summary>
	protected override void DrawContent(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		_entries = Samples ? Plugin.Instance.Services.AnimationTest.Deck.Duel.Entries() : Entries();
		Rank(_entries);
		_lives.Follow(_entries);
		_lives.DrawWaves(gui, rect);
		base.DrawContent(gui, rect, view, ctx);
	}

	protected override void DrawRows(ImGui gui, RunHudView view, AthCtx ctx)
	{
		RunSettings rules = Samples ? SampleDuel.Rules : duel.Rules;
		int budget = rules.Timed ? rules.DurationMs : Mathf.Max(1, _entries.Max(entry => entry.Score.SpentMs));

		if (Plugin.Instance.MyConfig.DuelProgressLayout.Value == DuelLayout.Vertical)
		{
			DuelColumns.Draw(gui, _entries, rules, budget);
			return;
		}

		DuelRows.Draw(gui, _entries, rules, budget);
	}

	protected override float RowsWidth(ImGui gui)
	{
		return ScreenShare(gui, Window, _widthFraction, _minWidth, _maxWidth) - Pad(gui) * 2f;
	}

	private static string PlayerName()
	{
		return ZeepkistNetwork.LocalPlayer?.GetTaggedUsername() ?? "You";
	}

	private static void Rank(List<DuelEntry> entries)
	{
		foreach (DuelEntry entry in entries)
		{
			List<DuelScore> others = entries.Where(other => other != entry).Select(other => other.Score).ToList();

			entry.LeadMs = others.Select(other => other.SpentMs - entry.Score.SpentMs).DefaultIfEmpty(0).Min();
			entry.Rank = RankOf(entry.Score, others);
		}
	}

	/// <summary>One more than the players who beat the score, or 0 if it is tied with one of them.</summary>
	private static int RankOf(DuelScore score, List<DuelScore> others)
	{
		int better = others.Count(other => other.Beats(score));
		int worse = others.Count(score.Beats);

		return others.Count == 0 || better + worse < others.Count ? 0 : better + 1;
	}

	private List<DuelEntry> Entries()
	{
		DuelEntry own =
			new(PlayerName(), PlayerManager.Instance.GetChatColor(), duel.Score, true, false) { IsHost = duel.IsOpener };

		return duel.Rivals.Select(EntryOf).Prepend(own).ToList();
	}

	private DuelEntry EntryOf(DuelRival rival)
	{
		return new DuelEntry(rival.Name, rival.Color, rival.Score, false, rival.Gone)
		{
			IsHost = !duel.IsOpener && rival == duel.Opponent,
		};
	}
}
