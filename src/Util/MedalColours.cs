using AuthorTimeHunting.Gamemodes;
using UnityEngine;

namespace AuthorTimeHunting.Util;

/// <summary>The color each medal's name and time are written in.</summary>
public static class MedalColours
{
	public static Color32 Of(HuntMedal medal)
	{
		return Of(medal, Color.Zeepkist);
	}

	/// <summary>The same for text straight over the race, whatever the theme.</summary>
	public static Color32 OverRace(HuntMedal medal)
	{
		return Of(medal, Color.HudZeepkist);
	}

	/// <summary>Gold, silver and bronze for the first three places, counted from 1, and muted for everyone else.</summary>
	public static Color32 OfPlace(int place)
	{
		return place switch
		{
			1 => Color.Zeepkist.Medal.Gold,
			2 => Color.Zeepkist.Medal.Silver,
			3 => Color.Zeepkist.Medal.Bronze,
			_ => Color.Style.Text.Muted
		};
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
			_ => colors.Medal.Gold
		};
	}
}
