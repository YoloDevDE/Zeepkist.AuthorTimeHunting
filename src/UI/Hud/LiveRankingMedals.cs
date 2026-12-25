using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Community;
using AuthorTimeHunting.UI.Views;
using UnityEngine;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>
///     The Level Card's medals as rows of the game's live ranking, while the Level Card is hidden: each with its
///     picture and time, sorted in among the players by time. Only this screen shows them - the lobby, its
///     leaderboard and the server never hear of them.
/// </summary>
public static class LiveRankingMedals
{
	/// <summary>Rewrites the rows the game has just filled, the medals merged in. A player pushed past the last row goes.</summary>
	public static void Merge(List<GUI_OnlineLeaderboardPosition> rows)
	{
		List<(HuntMedal Medal, double Time)> medals = Medals();

		if (medals.Count == 0 || ZeepkistNetwork.sortSmallLeaderboardByChampionship)
		{
			return;
		}

		List<RankingRow> merged = Players(rows).Concat(medals.Select(MedalRow)).OrderBy(row => row.Sort).ToList();

		for (int i = 0; i < rows.Count; i++)
		{
			(i < merged.Count ? merged[i] : RankingRow.Empty).WriteTo(rows[i]);
		}
	}

	/// <summary>The medals the Level Card would list, or none while it is up or no hunt runs.</summary>
	private static List<(HuntMedal Medal, double Time)> Medals()
	{
		IHuntRun run = Plugin.Instance.Services?.RunOverlay.ActiveRun;

		if (run == null || Plugin.Instance.Services.LevelCard.Visible)
		{
			return [];
		}

		RunHudView view = RunHudView.ForFrame(run);

		if (view == null)
		{
			return [];
		}

		return MedalLadder.Listed(run.Ctx.CurrentLevel, view, Plugin.Instance.MyConfig.LevelCardMedals.Value);
	}

	/// <summary>The players as the game drew them, each with its time to sort by; an empty row is left out.</summary>
	private static List<RankingRow> Players(List<GUI_OnlineLeaderboardPosition> rows)
	{
		List<LeaderboardItem> board = ZeepkistNetwork.Leaderboard ?? [];

		return rows.Select((row, index) => RankingRow.Of(row, index < board.Count ? board[index].Time : double.MaxValue))
			.Where(row => !row.IsEmpty).ToList();
	}

	private static RankingRow MedalRow((HuntMedal Medal, double Time) medal)
	{
		string name = $"{CommunityMessage.MedalSprite(medal.Medal)} {RunSettings.NameOf(medal.Medal)}";

		return new RankingRow(0UL, name, ((float)medal.Time).GetFormattedTime(), "", Color.white, false, medal.Time);
	}
}
