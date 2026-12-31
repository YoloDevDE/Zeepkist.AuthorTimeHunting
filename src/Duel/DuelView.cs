using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.Duel;

/// <summary>What the <see cref="DuelPanel" /> shows: how the duel stands right now, or a made-up one.</summary>
public class DuelView
{
	public DuelPhase Phase { get; set; }

	/// <summary>The question that waits for an answer, or null.</summary>
	public DuelVote Vote { get; set; }

	public int VoteLeft { get; set; }

	public bool IsPausing { get; set; }

	public int PauseLeft { get; set; }

	/// <summary>The opponent's name, empty before there is one.</summary>
	public string Rival { get; set; } = "";

	/// <summary>Who is out of the duel already.</summary>
	public List<string> Gone { get; set; } = [];

	public string Outcome { get; set; }

	/// <summary>Whether the player lost, but still has the level they are on.</summary>
	public bool PlaysOn { get; set; }

	/// <summary>Why nothing came of the last challenge, or null.</summary>
	public string Note { get; set; }

	/// <summary>The seconds until the hunt ends or the player goes back, or null while nothing is about to happen.</summary>
	public int? ClosesIn { get; set; }

	public RunSettings Rules { get; set; }

	public bool IsBefore => Phase is DuelPhase.Choosing or DuelPhase.Waiting or DuelPhase.Asked or DuelPhase.Accepted;

	/// <summary>Whether there is a button to press. During a break both agreed on, the pause menu has the only one.</summary>
	public bool Asks => IsBefore || ClosesIn != null || Vote != null;

	public static DuelView Of(DuelService duel)
	{
		return new DuelView
		{
			Phase = duel.Phase,
			Vote = duel.Controls.Vote,
			VoteLeft = duel.Controls.VoteLeft,
			IsPausing = duel.Controls.IsPausing,
			PauseLeft = duel.Controls.PauseLeft,
			Rival = duel.Rivals.Count == 0 ? "" : duel.Rivals[0].Name,
			Gone = duel.Rivals.Where(rival => rival.Gone).Select(rival => rival.Name).ToList(),
			Outcome = duel.Outcome,
			PlaysOn = duel.PlaysOn,
			Note = duel.Note,
			ClosesIn = duel.ClosesIn,
			Rules = duel.Rules
		};
	}
}
