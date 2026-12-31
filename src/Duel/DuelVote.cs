using System.Collections.Generic;
using AuthorTimeHunting.Entities;

namespace AuthorTimeHunting.Duel;

/// <summary>A question that waits for an answer: the player's own, or one of their opponent's.</summary>
public class DuelVote(DuelAsk ask, bool own)
{
	public DuelAsk Ask { get; } = ask;

	/// <summary>Whether the player asked, so the opponent has to answer.</summary>
	public bool Own { get; } = own;

	/// <summary>When the question lapses, which is a no.</summary>
	public float Until { get; set; }

	/// <summary>The level the player asked on, for writing it off.</summary>
	public Level AskedOn { get; set; }

	/// <summary>The level the opponent asks to write off, or null.</summary>
	public string LevelUid { get; set; }

	/// <summary>The levels of the new duel, for a restart.</summary>
	public List<LevelItem> Levels { get; set; }
}
