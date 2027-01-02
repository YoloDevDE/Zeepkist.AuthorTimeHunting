using System.Globalization;
using UnityEngine;

namespace AuthorTimeHunting.Ranking;

/// <summary>What one row of the game's live ranking shows, and the time it is sorted by.</summary>
public class RankingRow
{
	public RankingRow(ulong steamId, string name, string time, string position, Color colour, bool ranked, double sort)
	{
		SteamId = steamId;
		Name = name;
		Time = time;
		Position = position;
		Colour = colour;
		Ranked = ranked;
		Sort = sort;
	}

	public static RankingRow Empty => new(0UL, "", "", "", Color.white, false, double.MaxValue);

	public ulong SteamId { get; }

	public string Name { get; }

	public string Time { get; }

	public string Position { get; }

	public Color Colour { get; }

	/// <summary>Whether the row shows its position: a player's place or medal, a medal its picture or check.</summary>
	public bool Ranked { get; }

	public double Sort { get; }

	public bool IsEmpty => SteamId == 0UL && Name == "";

	/// <summary>Who the row is, wherever it stands: a player by Steam id, a medal by its name.</summary>
	public string Id => SteamId != 0UL ? SteamId.ToString(CultureInfo.InvariantCulture) : Name;

	/// <summary>The row as the game drew it, sorted by <paramref name="sort" />.</summary>
	public static RankingRow Of(GUI_OnlineLeaderboardPosition row, double sort)
	{
		return new RankingRow(
			row.GetSteamID(),
			row.GetPlayerName(),
			row.time.text,
			row.position.text,
			row.position.color,
			row.position.gameObject.activeSelf,
			sort
		);
	}

	public void WriteTo(GUI_OnlineLeaderboardPosition row)
	{
		row.DrawLeaderboard(SteamId, Name);
		row.time.text = Time;
		row.position.text = Position;
		row.position.color = Colour;
		row.position.gameObject.SetActive(Ranked);
	}
}
