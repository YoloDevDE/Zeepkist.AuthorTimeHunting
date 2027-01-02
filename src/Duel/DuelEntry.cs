using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>One player on the Duel Progress, and what it says about them.</summary>
public class DuelEntry(string name, Color32 color, DuelScore score, bool own, bool gone)
{
	private const int _leastLeadMs = 1000;

	public string Name { get; } = name;

	public DuelScore Score { get; } = score;

	/// <summary>How much less time they have used than the next best player, 0 for who is not ahead.</summary>
	public int LeadMs { get; set; }

	/// <summary>1 for who wins if everyone stopped now, 2 for the next one, or 0 in a tie.</summary>
	public int Rank { get; set; }

	/// <summary>Whether they host the duel.</summary>
	public bool IsHost { get; set; }

	/// <summary>The life they are just losing, or null.</summary>
	public DuelLifeLoss Loss { get; set; }

	/// <summary>Whether it is the player on this PC.</summary>
	public bool Own { get; } = own;

	/// <summary>Their chat color.</summary>
	public Color32 NameColor { get; } = UiTheme.Readable(new Color32(color.r, color.g, color.b, byte.MaxValue));

	/// <summary>"#1", or nothing in a tie.</summary>
	public string RankText => Rank == 0 ? "" : $"#{Rank}";

	public Color32 RankColor => Rank == 1 ? Color.Zeepkist.Medal.Gold : Color.Zeepkist.Medal.Silver;

	/// <summary>The checkmark on a medal they have: the opponent's are bad news.</summary>
	public Color32 CheckColor => Own ? Color.Style.Status.Positive : Color.Style.Status.Bad;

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
				_ => "Loading",
			};
		}
	}

	public UiIcon ActivityIcon
	{
		get
		{
			if (gone)
			{
				return UiIcon.Exit;
			}

			return Score.Activity switch
			{
				DuelActivity.Driving => UiIcon.Wheel,
				DuelActivity.Finished => UiIcon.Flag,
				DuelActivity.InMenu => UiIcon.Gear,
				DuelActivity.Paused => UiIcon.Pause,
				DuelActivity.Done => UiIcon.Check,
				_ => UiIcon.Hourglass,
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
				DuelActivity.InMenu or DuelActivity.Paused => Color.Style.Clock.Paused,
				_ => Color.Style.Text.Muted,
			};
		}
	}

	/// <summary>"4. Skyline".</summary>
	public string LevelName => Score.LevelName == null ? "No level yet" : $"{Score.Level}. {Score.LevelName}";

	public string Attempt => $"Attempt {Score.Attempt}";

	/// <summary>The best time on the level: "Best 23.456".</summary>
	public string Best => Score.BestSeconds > 0f ? $"Best {TimeFormatter.FormatTime(Score.BestSeconds)}" : "No finish yet";

	/// <summary>The same without words: "23.456", or "-".</summary>
	public string BestTime => Score.BestSeconds > 0f ? TimeFormatter.FormatTime(Score.BestSeconds) : "-";

	public string LevelTime => $"{TimeFormatter.FormatDuration(Score.LevelMs)} on it";

	public string Clock => $"{TimeFormatter.FormatDuration(Score.SpentMs)} played";

	/// <summary>What the player has left to lose.</summary>
	public string Lives =>
		Score.Lives switch
		{
			null => "Skips are free",
			0 => "No lives left",
			1 => "Last life",
			_ => $"{Score.Lives} lives left",
		};

	public List<HuntCard> Cards => (Score.Cards ?? "").Split(' ').Select(HuntCards.Of).Where(card => card != null).ToList();

	/// <summary>"3 / 5", or "3" when no number of medals ends the duel.</summary>
	public string CountOf(RunSettings rules)
	{
		return rules.EndTargets > 0 ? $"{Score.Targets} / {rules.EndTargets}" : UiNumbers.Text(Score.Targets);
	}

	/// <summary>How much more time they have left, "+00:24", or how much less they have used without a clock. Empty for no lead.</summary>
	public string LeadOn(RunSettings rules)
	{
		if (LeadMs < _leastLeadMs)
		{
			return "";
		}

		return $"{(rules.Timed ? "+" : "-")}{Clocked(LeadMs)}";
	}

	/// <summary>The time left, or the time played without a clock.</summary>
	public string TimeOn(RunSettings rules)
	{
		return Clocked(rules.Timed ? Mathf.Max(0, rules.DurationMs - Score.SpentMs) : Score.SpentMs);
	}

	/// <summary>
	///     Their clock so far, like on the Hunt Bar: one stretch for every level in the color of how it went, the one being
	///     played last. <paramref name="budgetMs" /> is the whole bar.
	/// </summary>
	public IReadOnlyList<TimelineSegment> TimelineOf(RunSettings rules, int budgetMs)
	{
		List<TimelineSegment> segments = Score.Past.Zip(Score.PastMs, (kind, ms) => Segment(ms, budgetMs, ColorOf(kind, rules)))
			.ToList();

		segments.Add(Segment(Score.SpentMs - Score.PastMs.Sum(), budgetMs, Color.Style.Text.Default));

		return segments;
	}

	/// <summary>Whole seconds, "08:48": the other player's clock only comes in once a second.</summary>
	private static string Clocked(int milliseconds)
	{
		int seconds = milliseconds / 1000;

		return $"{seconds / 60:D2}:{seconds % 60:D2}";
	}

	private static Color32 ColorOf(SkipKind kind, RunSettings rules)
	{
		return kind switch
		{
			SkipKind.Author => MedalColours.Filled(rules.Goal),
			SkipKind.Gold => MedalColours.Filled(rules.SkipMedal),
			SkipKind.FreeSkip => Color.Style.Skip.Free,
			SkipKind.Life or SkipKind.Penalty => Color.Style.Skip.Penalty,
			_ => Color.Style.Text.Muted,
		};
	}

	private static TimelineSegment Segment(int milliseconds, int budgetMs, Color32 color)
	{
		return new TimelineSegment(Mathf.Clamp01((float)milliseconds / budgetMs), color);
	}
}
