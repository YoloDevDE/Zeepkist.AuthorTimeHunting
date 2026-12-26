using AuthorTimeHunting.Gamemodes;
using UnityEngine;

namespace AuthorTimeHunting.UI.Views;

/// <summary>
///     One level of a run: the five list columns and the detail behind them. A class because
///     null doubles as "no level selected".
/// </summary>
public class LevelRow
{
	public LevelRow(int index, string uid, string name, string author, string status, Color32 statusColour,
		string attempts, string duration, string targetTime, string skipTime, string personalBest,
		string authorDelta, string crashes, string wheelsLost, HuntMedal? medal)
	{
		Index = index;
		Uid = uid;
		Name = name;
		Author = author;
		Status = status;
		StatusColour = statusColour;
		Attempts = attempts;
		Duration = duration;
		TargetTime = targetTime;
		SkipTime = skipTime;
		Crashes = crashes;
		WheelsLost = wheelsLost;
		Medal = medal;
		Title = $"{name}  ({author})";
		ByAuthor = $"by {author}";
		StatusUpper = status?.ToUpperInvariant();
		PersonalBest = personalBest;
		TargetDelta = authorDelta;
	}

	public int Index { get; private set; }

	public string Title { get; }

	public string ByAuthor { get; }

	public string StatusUpper { get; }

	/// <summary>The best run, and how far it was from the target, "-0.451"; both null when never finished.</summary>
	public string PersonalBest { get; }

	public string TargetDelta { get; }

	public string Uid { get; }

	public string Name { get; }

	public string Author { get; }
	public string Status { get; }
	public Color32 StatusColour { get; }
	public string Attempts { get; }
	public string Duration { get; }

	public string TargetTime { get; }
	public string SkipTime { get; }

	public string Crashes { get; }
	public string WheelsLost { get; }

	/// <summary>The best medal the personal best earned, or null for none.</summary>
	public HuntMedal? Medal { get; }

	public LevelRow Renumbered(int index)
	{
		Index = index;

		return this;
	}
}
