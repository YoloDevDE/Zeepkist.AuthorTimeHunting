using System.Collections.Generic;
using System.Linq;

namespace AuthorTimeHunting.Duel;

/// <summary>Decides a duel as soon as nothing can change it any more.</summary>
public static class DuelJudge
{
	/// <summary>
	///     How the duel stands against everyone still in it: <paramref name="rivals" /> leaves out who gave up.
	///     <paramref name="endTargets" /> is how many targets end the hunt, 0 for no such number.
	/// </summary>
	public static DuelResult Of(DuelScore mine, IReadOnlyList<DuelScore> rivals, int endTargets)
	{
		if (rivals.Any(rival => IsOutOfReach(mine, rival, endTargets)))
		{
			return DuelResult.Lost;
		}

		// The same question from the other side, so both know at once, also while the loser still drives.
		if (rivals.All(rival => IsOutOfReach(rival, mine, endTargets)))
		{
			return DuelResult.Won;
		}

		if (rivals.Any(rival => !rival.Over))
		{
			return DuelResult.Open;
		}

		return mine.Over ? DuelResult.Draw : DuelResult.Open;
	}

	/// <summary>
	///     The rival is ahead for good: the player's own hunt is over, or its clock has passed the moment the rival took
	///     the last target the duel needs.
	/// </summary>
	private static bool IsOutOfReach(DuelScore mine, DuelScore rival, int endTargets)
	{
		if (!rival.Beats(mine))
		{
			return false;
		}

		return mine.Over || (endTargets > 0 && rival.Targets >= endTargets && mine.SpentMs >= rival.LastTargetMs);
	}
}
