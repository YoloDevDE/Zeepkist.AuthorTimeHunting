using System.Linq;
using TMPro;
using UnityEngine;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>The game's own TMP fonts, found by name among what is loaded.</summary>
public static class GameFonts
{
	/// <summary>The monospaced font the game draws its leaderboard times in.</summary>
	private const string _monoName = "Code New Roman b SDF";

	private static TMP_FontAsset _mono;

	private static bool _tried;

	/// <summary>Null if the game had not loaded it the first time it was asked for.</summary>
	public static TMP_FontAsset Mono
	{
		get
		{
			if (_tried)
			{
				return _mono;
			}

			_tried = true;
			_mono = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(font => font.name == _monoName);

			return _mono;
		}
	}
}
