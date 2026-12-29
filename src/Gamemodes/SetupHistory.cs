using System.Collections.Generic;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>The changes to the setup since it was opened, to undo and redo them.</summary>
public class SetupHistory
{
	private const int _mostSteps = 100;

	private readonly GamemodeRegistry _registry;

	private readonly List<SetupStep> _steps = [];

	/// <summary>Which step the setup stands on. The ones after it can be redone.</summary>
	private int _current;

	/// <summary>The next change is the page fitting a value to the rules, not the player, so it is no step.</summary>
	private bool _settling = true;

	public SetupHistory(GamemodeRegistry registry)
	{
		_registry = registry;
		_steps.Add(Now());
	}

	public bool CanUndo => _current > 0;

	public bool CanRedo => _current < _steps.Count - 1;

	/// <summary>Another tab opens: what it changes by itself on the way in is no step.</summary>
	public void Settle()
	{
		Follow();
		_settling = true;
	}

	/// <summary>Takes a changed setup as the newest step, which ends what could be redone.</summary>
	public void Follow()
	{
		SetupStep now = Now();
		bool settling = _settling;

		_settling = false;

		if (now.Same(_steps[_current]))
		{
			return;
		}

		if (settling)
		{
			_steps[_current] = now;
			return;
		}

		_steps.RemoveRange(_current + 1, _steps.Count - _current - 1);
		_steps.Add(now);

		if (_steps.Count > _mostSteps)
		{
			_steps.RemoveAt(0);
		}

		_current = _steps.Count - 1;
	}

	public void Undo()
	{
		if (!CanUndo)
		{
			return;
		}

		GoTo(_current - 1);
	}

	public void Redo()
	{
		if (!CanRedo)
		{
			return;
		}

		GoTo(_current + 1);
	}

	private void GoTo(int step)
	{
		_current = step;
		_settling = true;
		_registry.Restore(_steps[step]);
		Logger.LogDebug($"SetupHistory: On step {step + 1} of {_steps.Count}.");
	}

	private SetupStep Now()
	{
		return new SetupStep(_registry.Selected, _registry.Setup.Copy());
	}
}
