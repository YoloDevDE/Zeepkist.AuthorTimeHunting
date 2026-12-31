using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>What the <see cref="DuelWaitOverlay" /> shows: how far the opponent is, or a made-up one.</summary>
public class DuelWaitView
{
	public DuelEntry Rival { get; set; }

	/// <summary>"3 / 5", and how much of the bar that fills.</summary>
	public string Count { get; set; }

	public float Share { get; set; }

	/// <summary>How it stands, or how long the wait can still take.</summary>
	public string Status { get; set; }

	public bool CanSpectate { get; set; }

	public static DuelWaitView Of(DuelService duel)
	{
		DuelRival rival = duel.Opponent;
		int end = duel.Rules.EndTargets;
		int targets = rival.Score.Targets;

		return new DuelWaitView
		{
			Rival = new DuelEntry(rival.Name, rival.Score, false, rival.Gone),
			Count = end > 0 ? $"{targets} / {end}" : targets.ToString(),
			Share = Mathf.Clamp01((float)targets / Mathf.Max(1, end > 0 ? end : targets)),
			Status = StatusOf(duel, rival),
			CanSpectate = rival.Score.LobbyId != null && !rival.Score.Over
		};
	}

	private static string StatusOf(DuelService duel, DuelRival rival)
	{
		if (duel.Phase == DuelPhase.Decided)
		{
			return $"{duel.Outcome} Getting the recap...";
		}

		if (!duel.Rules.Timed)
		{
			return $"You have {duel.Score.Targets}. The recap comes once {rival.Name} is done too.";
		}

		int left = Mathf.Max(0, duel.Rules.DurationMs - rival.Score.SpentMs);

		return $"You have {duel.Score.Targets}. {rival.Name} has {TimeFormatter.FormatDuration(left)} left.";
	}
}
