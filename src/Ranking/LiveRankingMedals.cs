using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Ranking;

/// <summary>
///     The Level Card's medals as rows of the game's live ranking: its picture where a player's place goes - a check
///     once your best beats it - its name and its time, sorted in among the players by time. Your own row shows the
///     best medal you have instead of your place, your name in your chat color, and a blank time until you have one.
///     Only this screen shows them - the lobby, its leaderboard and the server never hear of them. Live Ranking picks
///     the medals, leaves the ranking alone, or turns it off for the hunt.
/// </summary>
public static class LiveRankingMedals
{
	/// <summary>A second letter for a one-letter name, drawn see-through so every name is two letters wide.</summary>
	private const string _hiddenLetter = "<color=#00000000>M</color>";

	/// <summary>Your time before you have one.</summary>
	private const string _noTime = "--:--.---";

	/// <summary>How see-through a medal the hunt does not need is, as the alpha of its gray.</summary>
	private const string _unneededAlpha = "B0";

	/// <summary>How long the Animation Test shows a new medal.</summary>
	private const float _previewSeconds = 3.5f;

	private static readonly string _checkColour = Color.ToHex(Color.HudStyle.Status.Positive);

	/// <summary>The ranking the game drew last, so it can be drawn again once the medals change.</summary>
	private static OnlineGameplayUI _ui;

	private static List<GUI_OnlineLeaderboardPosition> _rows;

	private static GUI_OnlineLeaderboardPosition _yours;

	/// <summary>The medals the ranking shows, as <see cref="Key" /> writes them.</summary>
	private static string _merged = "";

	/// <summary>Whether Turn Off took the rows away, so they come back once it no longer does.</summary>
	private static bool _hidden;

	/// <summary>The dark boxes behind the rows, gone with them.</summary>
	private static readonly RankingBoxes _boxes = new();

	/// <summary>Until when the Animation Test shows your medal as a new one.</summary>
	private static float _previewUntil;

	private static bool Previewing => Time.unscaledTime < _previewUntil;

	/// <summary>Whether Live Ranking is on Turn Off while a hunt is on the HUD.</summary>
	private static bool TurnedOff => !UiSwitch.Hidden && Plugin.Instance.Services?.RunOverlay.ActiveRun != null
	                                                  && Plugin.Instance.MyConfig.LiveRanking.Value == LiveRankingMode.TurnOff;

	/// <summary>Rewrites the rows the game has just filled, the medals merged in. A player pushed past the last row goes.</summary>
	public static void Merge(OnlineGameplayUI ui, List<GUI_OnlineLeaderboardPosition> rows,
		GUI_OnlineLeaderboardPosition yours)
	{
		RunHudView view = View();
		List<(HuntMedal Medal, double Time)> medals = Medals(view);

		_ui = ui;
		_rows = rows;
		_yours = yours;
		_merged = Key(medals);

		if (TurnedOff)
		{
			HideRows();
			return;
		}

		if (medals.Count == 0)
		{
			RankingMotion.Stop();
			return;
		}

		Level level = Level();
		bool checks = rows.All(row => Plugin.Instance.Services.RaceTime.Medals.Install(row.position));
		List<RankingRow> merged = Players(rows, Best(view, level))
			.Concat(medals.Select(medal => MedalRow(medal, view.Goal, checks && MedalLadder.Beaten(level, medal.Time))))
			.OrderBy(row => row.Sort).ToList();
		List<RankingRow> shown = rows.Select((_, i) => i < merged.Count ? merged[i] : RankingRow.Empty).ToList();

		for (int i = 0; i < rows.Count; i++)
		{
			shown[i].WriteTo(rows[i]);
		}

		RankingMotion.Moved(rows, shown);
	}

	/// <summary>
	///     Draws the ranking again when its medals are out of date. The game only draws it when a player's time
	///     comes in, so a level loading or a new best of your own would otherwise wait for the next one.
	/// </summary>
	public static void Refresh()
	{
		if (TurnedOff)
		{
			HideRows();
			return;
		}

		ShowRows();

		if (_ui == null || !_ui.isActiveAndEnabled || Key(Medals(View())) == _merged)
		{
			return;
		}

		_ui.DrawSmallLeaderboard(_rows, _yours);
	}

	/// <summary>Has every row slide into its place, to look at.</summary>
	public static void Replay()
	{
		if (_ui == null || !_ui.isActiveAndEnabled)
		{
			return;
		}

		RankingMotion.Mirror();
		_ui.DrawSmallLeaderboard(_rows, _yours);
	}

	/// <summary>Has your medal sparkle like a new one in multiplayer, to look at.</summary>
	public static void PreviewNewMedal()
	{
		_previewUntil = Time.unscaledTime + _previewSeconds;
	}

	/// <summary>The ranking's rows while it shows, for the HUD Editor's frame; none while it is off or not drawn.</summary>
	public static IEnumerable<RectTransform> ShownRows()
	{
		if (_rows == null || _hidden || _ui == null || !_ui.isActiveAndEnabled)
		{
			return [];
		}

		return _rows.Where(row => row != null && row.gameObject.activeInHierarchy)
			.Select(row => (RectTransform)row.transform);
	}

	/// <summary>Takes every row away, yours too, which the game brings back each time it draws.</summary>
	private static void HideRows()
	{
		if (_rows == null)
		{
			return;
		}

		foreach (GUI_OnlineLeaderboardPosition row in _rows.Where(row => row != null))
		{
			row.gameObject.SetActive(false);
		}

		if (_yours != null)
		{
			_yours.gameObject.SetActive(false);
		}

		_boxes.Hide(_ui, [.. _rows, _yours]);
		_hidden = true;
	}

	/// <summary>Brings the rows Turn Off took away back, and has the game draw them anew.</summary>
	private static void ShowRows()
	{
		if (!_hidden || _rows == null)
		{
			return;
		}

		_hidden = false;
		_boxes.Show();

		foreach (GUI_OnlineLeaderboardPosition row in _rows.Where(row => row != null))
		{
			row.gameObject.SetActive(true);
		}

		if (_ui == null)
		{
			return;
		}

		_ui.DrawSmallLeaderboard(_rows, _yours);
	}

	/// <summary>What the Level Card shows this frame, or null while no hunt runs, points are ranked or ATH's UI is hidden.</summary>
	private static RunHudView View()
	{
		IHuntRun run = Plugin.Instance.Services?.RunOverlay.ActiveRun;

		if (run == null || UiSwitch.Hidden || ZeepkistNetwork.sortSmallLeaderboardByChampionship)
		{
			return null;
		}

		return RunHudView.ForFrame(run);
	}

	/// <summary>The medals Live Ranking picks, or none without a view or while it leaves the ranking alone.</summary>
	private static List<(HuntMedal Medal, double Time)> Medals(RunHudView view)
	{
		MedalListMode mode = ListMode(Plugin.Instance.MyConfig.LiveRanking.Value);

		if (view == null || mode == MedalListMode.None)
		{
			return [];
		}

		return MedalLadder.Listed(Level(), view, mode);
	}

	private static MedalListMode ListMode(LiveRankingMode mode)
	{
		return mode switch
		{
			LiveRankingMode.FromMinimum => MedalListMode.FromMinimum,
			LiveRankingMode.Relevant => MedalListMode.Relevant,
			LiveRankingMode.Next => MedalListMode.Next,
			LiveRankingMode.Adjacent => MedalListMode.Adjacent,
			LiveRankingMode.All => MedalListMode.All,
			_ => MedalListMode.None
		};
	}

	private static Level Level()
	{
		return Plugin.Instance.Services.RunOverlay.ActiveRun.Ctx.CurrentLevel;
	}

	/// <summary>The best medal your best run has, out of all the level has; null for none.</summary>
	private static HuntMedal? Best(RunHudView view, Level level)
	{
		List<(HuntMedal Medal, double Time)> beaten = MedalLadder.Listed(level, view, MedalListMode.All)
			.Where(medal => MedalLadder.Beaten(level, medal.Time)).ToList();

		return beaten.Count == 0 ? null : beaten[0].Medal;
	}

	/// <summary>
	///     The medals, which of them your best beats, and how their names are written, so a change to any of it
	///     draws the ranking again.
	/// </summary>
	private static string Key(List<(HuntMedal Medal, double Time)> medals)
	{
		bool shortNames = Plugin.Instance.MyConfig.ShortRankingMedalNames.Value;
		Level level = medals.Count == 0 ? null : Level();

		return shortNames + ";" + Previewing + ";" + string.Join(";",
			medals.Select(medal => $"{medal.Medal}={medal.Time}={MedalLadder.Beaten(level, medal.Time)}"));
	}

	/// <summary>The players as the game drew them, each with its time to sort by; an empty row is left out.</summary>
	private static List<RankingRow> Players(List<GUI_OnlineLeaderboardPosition> rows, HuntMedal? best)
	{
		List<LeaderboardItem> board = ZeepkistNetwork.Leaderboard ?? [];

		return rows.Select((row, index) => RankingRow.Of(row, index < board.Count ? board[index].Time : double.MaxValue))
			.Where(row => !row.IsEmpty).Select(row => Yours(row, best)).ToList();
	}

	/// <summary>
	///     Your row with your best medal where your place would be, sparkling while the host says it is new, your name in
	///     your chat color and your time blank until you have one; anyone else's as it is.
	/// </summary>
	private static RankingRow Yours(RankingRow row, HuntMedal? best)
	{
		ZeepkistNetworkPlayer you = ZeepkistNetwork.LocalPlayer;

		if (you == null || row.SteamId != you.SteamID)
		{
			return row;
		}

		string name = $"<color={Color.ToHex(you.chatColor)}>{row.Name}</color>";
		string time = string.IsNullOrEmpty(row.Time) ? _noTime : row.Time;
		string medal = best == null ? "" : CommunityMessage.MedalSprite(best.Value);

		if (best != null && (Previewing || row.Position?.Contains(CommunityMessage.Sparkle) == true))
		{
			medal += CommunityMessage.Sparkle;
		}

		return new RankingRow(row.SteamId, name, time, medal, Color.white, best != null, row.Sort);
	}

	/// <summary>
	///     A medal in its color, or gray and see-through when it is faster than the hunt needs. Once your best beats
	///     it, a check stands in for its picture, so the medal you have shows only on your own row.
	/// </summary>
	private static RankingRow MedalRow((HuntMedal Medal, double Time) medal, HuntMedal goal, bool beaten)
	{
		bool needed = RunSettings.LadderIndex(medal.Medal) >= RunSettings.LadderIndex(goal);
		string gray = Color.ToHex(Color.HudStyle.Text.Muted) + _unneededAlpha;
		string nameColour = needed ? Color.ToHex(MedalColours.Of(medal.Medal)) : gray;
		string timeColour = needed ? Color.ToHex(Color.white) : gray;
		string name = $"<nobr><color={nameColour}>{Name(medal.Medal)}</color></nobr>";
		string time = $"<color={timeColour}>{((float)medal.Time).GetFormattedTime()}</color>";

		return new RankingRow(0UL, name, time, Picture(medal.Medal, beaten), Color.white, true, medal.Time);
	}

	private static string Picture(HuntMedal medal, bool beaten)
	{
		if (beaten)
		{
			return MedalSpriteAsset.Tag(MedalSpriteAsset.Check, _checkColour);
		}

		return CommunityMessage.MedalSprite(medal);
	}

	private static string Name(HuntMedal medal)
	{
		return Plugin.Instance.MyConfig.ShortRankingMedalNames.Value ? ShortName(medal) : RunSettings.NameOf(medal);
	}

	/// <summary>Two letters for each medal; a one-letter name gets a hidden second one.</summary>
	private static string ShortName(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "WR",
			HuntMedal.Apex => "AP",
			HuntMedal.Expert => "EX",
			HuntMedal.Author => "AT",
			HuntMedal.Gold => "G" + _hiddenLetter,
			HuntMedal.Silver => "S" + _hiddenLetter,
			HuntMedal.Bronze => "B" + _hiddenLetter,
			_ => "--"
		};
	}
}
