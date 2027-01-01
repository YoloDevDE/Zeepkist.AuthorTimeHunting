using System.Text.RegularExpressions;

namespace AuthorTimeHunting.Util;

/// <summary>Text with TextMeshPro tags, as the game's chat and messages carry it.</summary>
public static class RichText
{
	private static readonly Regex _tags = new("<[^>]*>");

	/// <summary>The words of <paramref name="text" /> without its tags.</summary>
	public static string Plain(string text)
	{
		return _tags.Replace(text.Replace("<br>", " "), "").Trim();
	}
}
