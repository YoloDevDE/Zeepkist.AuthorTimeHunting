using UnityEngine;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>The game's chat emoji ATH borrows, as sprites the mod can draw.</summary>
public static class EmojiSprites
{
	/// <summary>The faces, coins and medals.</summary>
	private static readonly EmojiSheet _zeepkist2 = new("Zeepkist2");

	/// <summary>The lobby's own symbols, the host's star among them.</summary>
	private static readonly EmojiSheet _zeepkistU = new("zeepkistU");

	/// <summary>The face this mode makes when a run misses the author time.</summary>
	public static Sprite OhNo => _zeepkist2.Glyph("OhNo");

	/// <summary>The coin a free skip is paid with.</summary>
	public static Sprite Supercoin => _zeepkist2.Glyph("Supercoin");

	public static Sprite ExpertMedal => _zeepkist2.Glyph("ExpertMedal");

	public static Sprite ApexMedal => _zeepkist2.Glyph("ApexMedal");

	/// <summary>The star the game gives a lobby's host. GTR marks world records with it.</summary>
	public static Sprite HostStar => _zeepkistU.Glyph("Host");
}
