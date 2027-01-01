using System.Collections.Generic;
using AuthorTimeHunting.UI.Toolkit;
using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>What the finish panel says of the finish just driven.</summary>
public class FinishView
{
	/// <summary>The big medal beside the title, or null for the finish flag of a hunt that is over.</summary>
	public UiMedal? Picture { get; set; }

	public string Title { get; set; }

	public Color32 TitleColor { get; set; }

	/// <summary>The line under the title, or null for none.</summary>
	public string Line { get; set; }

	/// <summary>Which attempt on the level this is the result of, or 0 to leave it out.</summary>
	public int Attempt { get; set; }

	/// <summary>How many attempts the level gives, or 0 for any number.</summary>
	public int AttemptLimit { get; set; }

	/// <summary>The game's colors for a split ahead and one behind, as the player has set them.</summary>
	public Color32 Ahead { get; set; }

	public Color32 Behind { get; set; }

	/// <summary>The times, the fastest first.</summary>
	public List<FinishRow> Rows { get; set; } = [];
}
