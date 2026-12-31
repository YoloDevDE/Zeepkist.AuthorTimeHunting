using System;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     Keeps the mouse pointer on screen while the ATH Menu is open. The game hides it whenever a race goes on, a level
///     loads or the chat closes, which can all happen under the menu.
/// </summary>
public class MenuPointer : IDisposable
{
	private readonly TickBehaviour _behaviour;

	private readonly AthMenu _menu;

	/// <summary>Whether the pointer was hidden and only shows for the menu.</summary>
	private bool _forced;

	public MenuPointer(AthMenu menu)
	{
		_menu = menu;
		_behaviour = TickBehaviour.Create(nameof(MenuPointer), Tick);
	}

	public void Dispose()
	{
		if (_behaviour == null)
		{
			return;
		}

		Object.Destroy(_behaviour.gameObject);
	}

	private void Tick()
	{
		if (!_menu.Visible)
		{
			Release();
			return;
		}

		if (Cursor.visible && Cursor.lockState == CursorLockMode.None)
		{
			return;
		}

		_forced = true;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
	}

	/// <summary>Back in the race the pointer goes again. In any menu of the game it stays.</summary>
	private void Release()
	{
		if (!_forced)
		{
			return;
		}

		_forced = false;

		if (!GameStateObserver.IsRacing || GameStateObserver.IsGamePaused)
		{
			return;
		}

		PlayerManager.Instance.cursorManager.SetCursorEnabled(false);
	}
}
