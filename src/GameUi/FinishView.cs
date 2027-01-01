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

	public Color32 LineColor { get; set; }

	/// <summary>The times, the fastest first.</summary>
	public List<FinishRow> Rows { get; set; } = [];

	/// <summary>What the medal under the target is good for, or null.</summary>
	public string Note { get; set; }

	/// <summary>What to press for what comes next, or null where it is no key.</summary>
	public string Key { get; set; }

	/// <summary>What comes next, behind the key.</summary>
	public string Next { get; set; }
}
