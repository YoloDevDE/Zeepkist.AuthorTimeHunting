using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>The recap of both players of a duel, as the <see cref="DuelRecapOverlay" /> shows it.</summary>
public class DuelRecapView
{
	private readonly DuelResult _result;

	/// <summary><paramref name="standing" /> is "You 5 - Akane 3".</summary>
	public DuelRecapView(DuelResult result, string standing, RunRecord own, RunRecord rival)
	{
		_result = result;
		Standing = standing;
		Own = HistoryPage.Report(own);
		Rival = HistoryPage.Report(rival);
		Levels = LevelsOf(own).Concat(LevelsOf(rival)).Select(level => level.Uid).Distinct()
			.Select(uid => new DuelLevelRow(uid, Own, Rival, TimeOf(own, uid), TimeOf(rival, uid))).ToList();
	}

	public string Standing { get; }

	public RunReportView Own { get; }

	public RunReportView Rival { get; }

	/// <summary>Every level one of them got to, in the order both had them.</summary>
	public IReadOnlyList<DuelLevelRow> Levels { get; }

	public bool OwnWon => _result == DuelResult.Won;

	public bool RivalWon => _result == DuelResult.Lost;

	public string Title => _result switch
	{
		DuelResult.Won => "YOU WON THE DUEL",
		DuelResult.Lost => "YOU LOST THE DUEL",
		_ => "THE DUEL IS A DRAW"
	};

	public Color32 TitleColor => _result switch
	{
		DuelResult.Won => Color.Zeepkist.Medal.Gold,
		DuelResult.Lost => Color.Style.Status.Bad,
		_ => Color.Style.Text.Strong
	};

	private static List<RunLevelRecord> LevelsOf(RunRecord record)
	{
		return record.Levels ?? [];
	}

	private static double TimeOf(RunRecord record, string uid)
	{
		return LevelsOf(record).FirstOrDefault(level => level.Uid == uid)?.PersonalBest ?? -1d;
	}
}
