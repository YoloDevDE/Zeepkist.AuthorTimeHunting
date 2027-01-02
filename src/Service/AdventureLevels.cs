using System.Collections.Generic;
using System.Linq;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The game's own adventure levels. The server plays them by their UID with the workshop id 0; the copies on the
///     workshop carry the same UIDs, but load as another level without medal times.
/// </summary>
public static class AdventureLevels
{
	/// <summary>Whether the game has its adventure levels ready.</summary>
	public static bool AreLoaded => PlayerManager.Instance != null && PlayerManager.Instance.allAdventureLevelsSO != null;

	/// <summary>The adventure level with this UID, or null when there is none.</summary>
	public static LevelScriptableObject Find(string levelUid)
	{
		if (!AreLoaded)
		{
			return null;
		}

		List<LevelScriptableObject> levels = PlayerManager.Instance.allAdventureLevelsSO.Levels;

		return levels.FirstOrDefault(level => level != null && level.UID == levelUid);
	}

	/// <summary>Whether the level is a workshop copy of an adventure level.</summary>
	public static bool IsCopy(string levelUid, ulong workshopId)
	{
		return workshopId != 0 && Find(levelUid) != null;
	}

	/// <summary>Whether the server can play the level: it is on the workshop or an adventure level.</summary>
	public static bool IsPlayable(string levelUid, ulong workshopId)
	{
		return workshopId != 0 || Find(levelUid) != null;
	}

	/// <summary>The UID of every adventure level, none while the game does not have them ready.</summary>
	public static List<string> Uids()
	{
		if (!AreLoaded)
		{
			return [];
		}

		return PlayerManager.Instance.allAdventureLevelsSO.Levels.Where(level => level != null)
			.Select(level => level.UID)
			.ToList();
	}

	/// <summary>The workshop id the server needs for the level.</summary>
	public static ulong WorkshopIdFor(string levelUid, ulong workshopId)
	{
		return IsCopy(levelUid, workshopId) ? 0 : workshopId;
	}
}
