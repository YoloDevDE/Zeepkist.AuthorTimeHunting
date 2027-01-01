using System;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     Keeps the mouse pointer on screen while a screen of ATH or the HUD Editor is open. The game hides it whenever a race
///     goes on, a level loads or the chat closes, which can all happen under one. It asks the game for it every frame, as
///     Where Is My Cursor hides a pointer nobody asked for, also one that another mod shows at the moment.
/// </summary>
public class MenuPointer : IDisposable
{
	private readonly TickBehaviour _behaviour;

	private readonly ModServices _services;

	/// <summary>Whether ATH asked for the pointer and has not given it back yet.</summary>
	private bool _asked;

	public MenuPointer(ModServices services)
	{
		_services = services;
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
		if (PlayerManager.Instance == null)
		{
			return;
		}

		if (!_services.KeepsPauseMenuShut && !_services.AdjustUi.Visible)
		{
			Release();
			return;
		}

		_asked = true;
		PlayerManager.Instance.cursorManager.SetCursorEnabled(true);
	}

	/// <summary>Back in the race the pointer goes again. In any menu of the game it stays.</summary>
	private void Release()
	{
		if (!_asked)
		{
			return;
		}

		_asked = false;

		if (!GameStateObserver.IsRacing || GameStateObserver.IsGamePaused)
		{
			return;
		}

		PlayerManager.Instance.cursorManager.SetCursorEnabled(false);
	}
}
