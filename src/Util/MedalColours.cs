using AuthorTimeHunting.Gamemodes;
using UnityEngine;

namespace AuthorTimeHunting.Util;

/// <summary>The color each medal's name and time are written in.</summary>
public static class MedalColours
{
	public static Color32 Of(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => Color.Zeepkist.Medal.WorldRecord,
			HuntMedal.Apex => Color.Zeepkist.Medal.Apex,
			HuntMedal.Expert => Color.Zeepkist.Medal.Expert,
			HuntMedal.Author => Color.Zeepkist.Medal.AuthorText,
			HuntMedal.Silver => Color.Zeepkist.Medal.Silver,
			HuntMedal.Bronze => Color.Zeepkist.Medal.Bronze,
			_ => Color.Zeepkist.Medal.Gold
		};
	}
}
