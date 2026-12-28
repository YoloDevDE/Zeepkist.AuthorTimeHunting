using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>The game's chat emoji ATH borrows, as sprites the mod can draw.</summary>
public static class EmojiSprites
{
	/// <summary>The first faces, the skull among them.</summary>
	private static readonly EmojiSheet _zeepkist = new("Zeepkist");

	/// <summary>The faces, coins and medals.</summary>
	private static readonly EmojiSheet _zeepkist2 = new("Zeepkist2");

	/// <summary>The skull a penalty is shown with.</summary>
	public static Sprite Skull => _zeepkist.Glyph("Skull");

	/// <summary>The staring face Sightreading, the hunt with one attempt per level, is shown with.</summary>
	public static Sprite YannicEyes => _zeepkist.Glyph("YannicEyes");

	/// <summary>The face this mode makes when a run misses the author time.</summary>
	public static Sprite OhNo => _zeepkist2.Glyph("OhNo");

	/// <summary>The coin a free skip is paid with.</summary>
	public static Sprite Supercoin => _zeepkist2.Glyph("Supercoin");

	/// <summary>The coin Uncharted, the hunt on levels without a record, is shown with.</summary>
	public static Sprite Coin => _zeepkist2.Glyph("Coin2");

	/// <summary>The coin Casual, the hunt on a playlist of the player's own, is shown with.</summary>
	public static Sprite Coin1 => _zeepkist2.Glyph("Coin1");

	public static Sprite ExpertMedal => _zeepkist2.Glyph("ExpertMedal");

	public static Sprite ApexMedal => _zeepkist2.Glyph("ApexMedal");
}
