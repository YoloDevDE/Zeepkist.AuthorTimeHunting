using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>One player on the Duel Progress, and what it says about them.</summary>
public class DuelEntry(string name, DuelScore score, bool own, bool gone)
{
	public string Name { get; } = name;

	public DuelScore Score { get; } = score;

	public Color32 NameColor => own ? Color.Style.Text.Yours : Color.Style.Status.Overtime;

	/// <summary>What they do right now: "Driving", "Paused".</summary>
	public string Activity
	{
		get
		{
			if (gone)
			{
				return "Out of the duel";
			}

			return Score.Activity switch
			{
				DuelActivity.Driving => "Driving",
				DuelActivity.Finished => "In the finish",
				DuelActivity.InMenu => "In a menu",
				DuelActivity.Paused => "Paused",
				DuelActivity.Done => "Done",
				_ => "Loading"
			};
		}
	}

	public Color32 ActivityColor
	{
		get
		{
			if (gone)
			{
				return Color.Style.Text.Muted;
			}

			return Score.Activity switch
			{
				DuelActivity.Driving => Color.Style.Status.Positive,
				DuelActivity.Finished or DuelActivity.Done => Color.Style.Status.Good,
				DuelActivity.InMenu or DuelActivity.Paused => Color.Style.Status.Warning,
				_ => Color.Style.Text.Muted
			};
		}
	}

	public string LevelName => Score.LevelName ?? "No level yet";

	public string Attempt => $"Attempt {Score.Attempt}";

	/// <summary>The best time on the level: "Best 23.456".</summary>
	public string Best => Score.BestSeconds > 0f ? $"Best {TimeFormatter.FormatTime(Score.BestSeconds)}" : "No finish yet";

	public string LevelTime => $"{TimeFormatter.FormatDuration(Score.LevelMs)} on it";

	public string Clock => $"{TimeFormatter.FormatDuration(Score.SpentMs)} played";

	/// <summary>What the player has left to lose: their lives, or in a hunt without any their skips.</summary>
	public string Reserve
	{
		get
		{
			if (Score.Lives > 0)
			{
				return Score.Lives == 1 ? "Last life" : $"{Score.Lives} lives left";
			}

			return $"{Score.FreeSkips} free, {Score.Penalties} paid skips";
		}
	}

	public string Cards => Score.Cards ?? "No cards";
}
