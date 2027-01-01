using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Util;
using UnityEngine;
using UnityEngine.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Ranking;

/// <summary>The dark boxes the game draws behind its live ranking and "Your Time", made see-through while the ranking is off.</summary>
public class RankingBoxes
{
	private readonly List<CanvasGroup> _hidden = [];

	/// <summary>Hides the box around each of <paramref name="rows" /> with everything in it. Done once until <see cref="Show" />.</summary>
	public void Hide(OnlineGameplayUI ui, IEnumerable<GUI_OnlineLeaderboardPosition> rows)
	{
		if (ui == null || _hidden.Any(group => group != null))
		{
			return;
		}

		_hidden.Clear();

		foreach (Transform box in rows.Where(row => row != null).Select(row => BoxOf(ui, row.transform)).Distinct())
		{
			Hide(box);
		}
	}

	public void Show()
	{
		foreach (CanvasGroup group in _hidden.Where(group => group != null))
		{
			group.alpha = 1f;
		}

		_hidden.Clear();
	}

	private void Hide(Transform box)
	{
		if (box == null)
		{
			Logger.LogWarning("RankingBoxes: Found no box behind a row of the live ranking.");
			return;
		}

		CanvasGroup group = box.GetComponent<CanvasGroup>();

		if (group == null)
		{
			group = box.gameObject.AddComponent<CanvasGroup>();
		}

		group.alpha = 0f;
		_hidden.Add(group);
		Logger.LogDebug($"RankingBoxes: Hid '{box.name}' in '{box.parent.name}'.");
	}

	/// <summary>The closest parent of a row with a picture of its own or right inside it, or null before the whole UI is reached.</summary>
	private static Transform BoxOf(OnlineGameplayUI ui, Transform row)
	{
		for (Transform box = row.parent; box != null && box != ui.transform; box = box.parent)
		{
			if (ui.RoundOverText != null && ui.RoundOverText.transform.IsChildOf(box))
			{
				return null;
			}

			if (HasPicture(box))
			{
				return box;
			}
		}

		return null;
	}

	private static bool HasPicture(Transform box)
	{
		return box.GetComponent<Image>() != null || box.Cast<Transform>().Any(IsBackground);
	}

	/// <summary>A picture beside the rows, not one of them.</summary>
	private static bool IsBackground(Transform child)
	{
		return child.GetComponent<Image>() != null && child.GetComponent<GUI_OnlineLeaderboardPosition>() == null;
	}
}
