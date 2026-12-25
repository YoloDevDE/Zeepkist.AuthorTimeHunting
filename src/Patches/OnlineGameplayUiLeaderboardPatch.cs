using System;
using System.Collections.Generic;
using AuthorTimeHunting.UI.Hud;
using HarmonyLib;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Patches;

/// <summary>Merges the Level Card's medals into the game's live ranking, after the game has drawn its players.</summary>
[HarmonyPatch(typeof(OnlineGameplayUI), nameof(OnlineGameplayUI.DrawSmallLeaderboard))]
public class OnlineGameplayUiLeaderboardPatch
{
	private static void Postfix(List<GUI_OnlineLeaderboardPosition> leaderboardPositions)
	{
		try
		{
			LiveRankingMedals.Merge(leaderboardPositions);
		}
		catch (Exception e)
		{
			Logger.LogError($"OnlineGameplayUiLeaderboardPatch: Could not merge the medals: {e.Message}");
		}
	}
}
