using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Developer;

/// <summary>Made-up finishes for the Animation Test, to look at the finish panel without driving.</summary>
public static class SampleFinish
{
	private const double _author = 42.345d;

	private const double _gold = 45.1d;

	private const double _best = 46.001d;

	public static FinishView Author()
	{
		FinishView view = View(UiMedal.Author, "AUTHOR UNLOCKED", "Target reached! Grind it or skip to the next level.", 42.1d);
		view.TitleColor = MedalColours.OverRace(HuntMedal.Author);

		return view;
	}

	public static FinishView Gold()
	{
		FinishView view = View(UiMedal.Gold, "GOLD UNLOCKED", "You can skip for free now.", 43.579d);
		view.TitleColor = MedalColours.OverRace(HuntMedal.Gold);

		return view;
	}

	public static FinishView MissedCheckpoints()
	{
		return new FinishView
		{
			Picture = UiMedal.OhNo,
			Title = "2 CHECKPOINTS MISSED",
			TitleColor = Color.HudStyle.Status.Bad,
			Line = "This finish does not count.",
			Attempt = 3,
			AttemptLimit = 5,
			Rows = [new FinishRow(FinishRowKind.Yours, 38.2d, 0d)],
		};
	}

	public static FinishView NoMedal()
	{
		FinishView view = View(UiMedal.OhNo, "NO MEDAL", null, 46.002d);
		view.TitleColor = Color.HudStyle.Status.Bad;

		return view;
	}

	private static List<FinishRow> Rows(double yours)
	{
		return
		[
			new FinishRow(FinishRowKind.Medal, _author, yours - _author)
			{
				Medal = HuntMedal.Author, Reached = yours <= _author,
			},
			new FinishRow(FinishRowKind.Medal, _gold, yours - _gold) { Medal = HuntMedal.Gold, Reached = yours <= _gold },
			new FinishRow(FinishRowKind.Best, _best, yours - _best), new FinishRow(FinishRowKind.Yours, yours, 0d),
		];
	}

	private static FinishView View(UiMedal picture, string title, string line, double yours)
	{
		return new FinishView
		{
			Picture = picture,
			Title = title,
			Line = line,
			Attempt = 3,
			AttemptLimit = 5,
			Rows = Rows(yours).OrderBy(row => row.Time).ToList(),
		};
	}
}
