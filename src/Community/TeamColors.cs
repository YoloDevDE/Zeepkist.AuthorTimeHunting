using UnityEngine;

namespace AuthorTimeHunting.Community;

/// <summary>The color of each team, light enough for the dark HUD and the chat. After the last one they start over.</summary>
public static class TeamColors
{
	private static readonly Color32[] _colors =
	[
		new(255, 107, 107, 255), new(92, 173, 255, 255), new(110, 220, 120, 255), new(255, 200, 70, 255),
		new(200, 140, 255, 255), new(80, 220, 215, 255), new(255, 150, 80, 255), new(255, 140, 200, 255),
	];

	/// <summary><paramref name="team" /> counts from 1.</summary>
	public static Color32 Of(int team)
	{
		return _colors[(team - 1) % _colors.Length];
	}
}
