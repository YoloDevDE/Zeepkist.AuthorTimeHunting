using System;
using System.Collections.Generic;
using UnityEngine;

namespace AuthorTimeHunting.Service;

/// <summary>The cats walking around on the level, the only animals the game has.</summary>
public static class GameCats
{
	private static readonly List<AnimalController> _cats = [];

	/// <summary>The soapbox drove into a cat. Several times for one cat it keeps touching.</summary>
	public static event Action Hit;

	/// <summary>A cat that came into the level. A respawn replaces them all, so the ones gone are forgotten here.</summary>
	public static void Add(AnimalController cat)
	{
		_cats.RemoveAll(known => known == null);
		_cats.Add(cat);
	}

	/// <summary>How far the nearest cat is, infinity without one.</summary>
	public static double NearestMeters(Vector3 position)
	{
		double nearest = double.PositiveInfinity;

		foreach (AnimalController cat in _cats)
		{
			if (cat == null || !cat.isActiveAndEnabled)
			{
				continue;
			}

			nearest = Math.Min(nearest, Vector3.Distance(cat.front.position, position));
		}

		return nearest;
	}

	public static void ReportHit()
	{
		Hit?.Invoke();
	}
}
