using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Util;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using DevTools = AuthorTimeHunting.Developer.Developer;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     Keeps the game's playlist menu from changing a random hunt's levels: nothing is added, moved or skipped to
///     while one runs. A hunt on a playlist leaves it alone, and so does Devmode.
/// </summary>
public class PlaylistLock
{
	/// <summary>The Browse levels button GTR puts next to Add Level, which adds levels too.</summary>
	private const string _gtrButton = "GTR_BrowseLevels";

	private bool _locked;

	/// <summary>Every frame the menu is open: the game switches some of its buttons back on by itself.</summary>
	public void Update(PlaylistMenu menu)
	{
		bool locked = IsLocked();

		if (locked != _locked)
		{
			_locked = locked;
			Logger.LogDebug($"PlaylistLock: The playlist menu is {(locked ? "locked for a random hunt" : "free again")}.");
			SetListButtons(menu, locked);
			menu.RefreshPlaylist();
		}

		if (!locked)
		{
			return;
		}

		SetListButtons(menu, true);
		LockRows(menu);
	}

	public static bool IsLocked()
	{
		return !DevTools.On && (IsRandomHunt(Plugin.Instance.Services?.SoloRun?.Ctx)
		                        || IsRandomHunt(Plugin.Instance.Services?.CommunityRun.Ctx));
	}

	private static bool IsRandomHunt(AthCtx ctx)
	{
		return ctx != null && !ctx.IsOver && ctx.Settings.RandomPlaylist;
	}

	private static void SetListButtons(PlaylistMenu menu, bool disabled)
	{
		menu.addNewLevelButton.disabled = disabled;
		menu.loadplaylistButton.disabled = disabled;
		ShowGtrButton(menu, !disabled);
	}

	/// <summary>Hidden rather than disabled: GTR switches its button back on every frame.</summary>
	private static void ShowGtrButton(PlaylistMenu menu, bool shown)
	{
		Transform button = menu.addNewLevelButton.transform.parent.Find(_gtrButton);

		if (button == null)
		{
			return;
		}

		button.gameObject.SetActive(shown);
	}

	private static void LockRows(PlaylistMenu menu)
	{
		menu.resetShuffleButton.disabled = true;

		foreach (PlaylistListItem row in menu.theVisualRepresentationOfThePlaylist)
		{
			row.button_trash.disabled = true;
			row.button_up.disabled = true;
			row.button_down.disabled = true;
			row.button_play.disabled = true;
			row.button_playnext.disabled = true;
		}
	}
}
