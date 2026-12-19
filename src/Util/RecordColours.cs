using UnityEngine;

namespace AuthorTimeHunting.Util;

/// <summary>Colors as the RRGGBBAA text the match history stores them in.</summary>
public static class RecordColours
{
	public static string ToHex(Color32 colour)
	{
		return ColorUtility.ToHtmlStringRGBA(colour);
	}

	/// <returns>The stored color, or <paramref name="fallback" /> when there is none or it cannot be read.</returns>
	public static Color32 FromHex(string hex, Color32 fallback)
	{
		if (string.IsNullOrEmpty(hex) || !ColorUtility.TryParseHtmlString("#" + hex, out Color colour))
		{
			return fallback;
		}

		return colour;
	}
}
