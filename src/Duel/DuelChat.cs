using System.Text.RegularExpressions;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepSDK.Chat;

namespace AuthorTimeHunting.Duel;

/// <summary>A chat line from the opponent's lobby, shown in the player's own chat.</summary>
public static class DuelChat
{
	/// <summary>The longest line that is passed on. The game's own chat has less room than that.</summary>
	private const int _mostLetters = 300;

	/// <summary>What the game leaves out of a chat line too, so nobody breaks out of their own text.</summary>
	private static readonly Regex _breakout = new("</?noparse[^>]*>?", RegexOptions.IgnoreCase);

	/// <summary>Whether a typed line is meant for people: commands are for the player's own lobby only.</summary>
	public static bool IsTalk(string typed)
	{
		return !string.IsNullOrWhiteSpace(typed) && !typed.TrimStart().StartsWith("/");
	}

	/// <summary>
	///     "[Duel] Akane: gg" with the name in their chat color, past the same Steam filter as every other line. Nothing for an
	///     empty one.
	/// </summary>
	public static void Show(string name, Color32 color, string line)
	{
		string text = PlayerManager.Instance.steamAchiever.BWF_FilterString(Clean(line), Steam_TheAchiever.FilterPurpose.chat);

		if (text.Length == 0)
		{
			return;
		}

		ChatApi.AddLocalMessage($"<color={Color.ToHex(Color.HudStyle.Text.Muted)}>[Duel]</color> "
		                        + $"<color={Color.ToHex(color)}><noparse>{Clean(name)}</noparse></color>: "
		                        + $"<noparse>{text}</noparse>");
	}

	/// <summary>The line without anything that could end the part shown as plain text, and not too long.</summary>
	public static string Clean(string line)
	{
		string clean = line ?? "";

		while (_breakout.IsMatch(clean))
		{
			clean = _breakout.Replace(clean, "");
		}

		clean = clean.Trim();

		return clean.Length <= _mostLetters ? clean : clean.Substring(0, _mostLetters);
	}
}
