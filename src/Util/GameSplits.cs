using UnityEngine;

namespace AuthorTimeHunting.Util;

/// <summary>The colors the game writes a split ahead and one behind in: the player's own, or the game's.</summary>
public static class GameSplits
{
	/// <summary>The game's own, as last seen on a race. Until then, close to them.</summary>
	private static Color32 _good = new(80, 228, 81, 255);

	private static Color32 _bad = new(255, 90, 90, 255);

	public static Color32 Good
	{
		get
		{
			GameSettingsScriptableObject settings = Custom();

			if (settings != null)
			{
				return Color.HSVToRGB(settings.SPLITS_goodColorH, settings.SPLITS_goodColorS, settings.SPLITS_goodColorV);
			}

			Look();

			return _good;
		}
	}

	public static Color32 Bad
	{
		get
		{
			GameSettingsScriptableObject settings = Custom();

			if (settings != null)
			{
				return Color.HSVToRGB(settings.SPLITS_badColorH, settings.SPLITS_badColorS, settings.SPLITS_badColorV);
			}

			Look();

			return _bad;
		}
	}

	/// <summary>The game's settings while the player uses split colors of their own, else null.</summary>
	private static GameSettingsScriptableObject Custom()
	{
		if (PlayerManager.Instance == null || PlayerManager.Instance.instellingen == null)
		{
			return null;
		}

		GameSettingsScriptableObject settings = PlayerManager.Instance.instellingen.Settings;

		return settings != null && settings.SPLITS_useCustomColor ? settings : null;
	}

	/// <summary>Only a race has them, so they are kept for the screens after it.</summary>
	private static void Look()
	{
		GameMaster master = PlayerManager.Instance == null ? null : PlayerManager.Instance.currentMaster;

		if (master == null || master.PlayersReady == null || master.PlayersReady.Count == 0)
		{
			return;
		}

		ReadyToReset player = master.PlayersReady[0];

		if (player == null || player.screenPointer == null)
		{
			return;
		}

		_good = Opaque(player.screenPointer.splitTimeColor_Good);
		_bad = Opaque(player.screenPointer.splitTimeColor_Bad);
	}

	private static Color32 Opaque(Color32 color)
	{
		return new Color32(color.r, color.g, color.b, byte.MaxValue);
	}
}
