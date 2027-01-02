using AuthorTimeHunting.Gamemodes;
using UnityEngine;

namespace AuthorTimeHunting.Util;

/// <summary>The color each medal's name and time are written in.</summary>
public static class MedalColours
{
	/// <summary>The same for a surface with white on it or a piece of a bar, where the author purple does not have to be read.</summary>
	public static Color32 Filled(HuntMedal medal)
	{
		return medal == HuntMedal.Author ? Color.Zeepkist.Medal.Author : Of(medal);
	}

	public static Color32 Of(HuntMedal medal)
	{
		return Of(medal, Color.Zeepkist);
	}

	/// <summary>Gold, silver and bronze for the first three places, counted from 1, and muted for everyone else.</summary>
	public static Color32 OfPlace(int place)
	{
		return place switch
		{
			1 => Color.Zeepkist.Medal.Gold,
			2 => Color.Zeepkist.Medal.Silver,
			3 => Color.Zeepkist.Medal.Bronze,
			_ => Color.Style.Text.Muted,
		};
	}

	/// <summary>The same for text straight over the race, whatever the theme.</summary>
	public static Color32 OverRace(HuntMedal medal)
	{
		return Of(medal, Color.HudZeepkist);
	}

	private static Color32 Of(HuntMedal medal, ColorExtensions.ZeepkistColors colors)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => colors.Medal.WorldRecord,
			HuntMedal.Apex => colors.Medal.Apex,
			HuntMedal.Expert => colors.Medal.Expert,
			HuntMedal.Author => colors.Medal.AuthorText,
			HuntMedal.Silver => colors.Medal.Silver,
			HuntMedal.Bronze => colors.Medal.Bronze,
			_ => colors.Medal.Gold,
		};
	}
}
