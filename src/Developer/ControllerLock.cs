using System;
using System.Collections.Generic;
using AuthorTimeHunting.Util;
using Rewired;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     Lock Controls, for a second PC that gets the same controller as the first: the game hears no controller while it is on,
///     one plugged in later included. Keyboard and mouse go on. Only in test builds.
/// </summary>
public class ControllerLock : IDisposable
{
	private readonly TickBehaviour _behaviour;

	private readonly List<Joystick> _locked = [];

	public ControllerLock()
	{
		_behaviour = TickBehaviour.Create(nameof(ControllerLock), Tick);
	}

	public void Dispose()
	{
		Unlock();

		if (_behaviour == null)
		{
			return;
		}

		Object.Destroy(_behaviour.gameObject);
	}

	private void Tick()
	{
		if (!Developer.LockControls)
		{
			Unlock();
			return;
		}

		if (!ReInput.isReady)
		{
			return;
		}

		foreach (Joystick joystick in ReInput.controllers.Joysticks)
		{
			Lock(joystick);
		}
	}

	private void Lock(Joystick joystick)
	{
		if (!joystick.enabled)
		{
			return;
		}

		joystick.enabled = false;
		_locked.Add(joystick);
		Logger.LogInfo($"ControllerLock: The game no longer hears '{joystick.name}'.");
	}

	private void Unlock()
	{
		if (_locked.Count == 0 || !ReInput.isReady)
		{
			return;
		}

		_locked.ForEach(joystick => joystick.enabled = true);
		_locked.Clear();
		Logger.LogInfo("ControllerLock: The game hears every controller again.");
	}
}
