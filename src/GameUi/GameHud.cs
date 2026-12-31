using AuthorTimeHunting.Service;

namespace AuthorTimeHunting.GameUi;

/// <summary>The game's own round timer and level name, which make room for ATH's HUD during a hunt.</summary>
public static class GameHud
{
	/// <summary>
	///     Takes the round timer away, and the level name too unless Show Game Level Name is on. Both stay while ATH's UI is
	///     hidden.
	/// </summary>
	public static void MakeRoom()
	{
		Show(UiSwitch.Hidden, UiSwitch.Hidden || Plugin.Instance.MyConfig.ShowGameLevelName.Value);
	}

	public static void Restore()
	{
		Show(true, true);
	}

	/// <summary>Does nothing while the game has no HUD up, as between two levels.</summary>
	private static void Show(bool timer, bool levelName)
	{
		PlayerManager manager = PlayerManager.Instance;

		if (manager == null || manager.currentMaster == null || manager.currentMaster.OnlineGameplayUI == null)
		{
			return;
		}

		manager.currentMaster.OnlineGameplayUI.TimeLeftText.enabled = timer;
		manager.currentMaster.OnlineGameplayUI.GameLevelText.enabled = levelName;
	}
}
