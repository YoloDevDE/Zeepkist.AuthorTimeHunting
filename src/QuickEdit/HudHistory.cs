using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>The changes to the HUD's settings since the HUD Editor opened, to undo and redo them.</summary>
public class HudHistory
{
	private const int _mostSteps = 100;

	private readonly ConfigEntryBase[] _entries = HudWindowEditor.AllEntries();

	/// <summary>The value of every entry at each step.</summary>
	private readonly List<object[]> _steps = [];

	/// <summary>Which step the HUD stands on. The ones after it can be redone.</summary>
	private int _current;

	public HudHistory()
	{
		_steps.Add(Now());
	}

	public bool CanUndo => _current > 0;

	public bool CanRedo => _current < _steps.Count - 1;

	/// <summary>Takes a changed HUD as the newest step, which ends what could be redone.</summary>
	public void Follow()
	{
		object[] now = Now();

		if (now.SequenceEqual(_steps[_current]))
		{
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

		for (int i = 0; i < _entries.Length; i++)
		{
			_entries[i].BoxedValue = _steps[step][i];
		}

		Logger.LogDebug($"HudHistory: On step {step + 1} of {_steps.Count}.");
	}

	private object[] Now()
	{
		return _entries.Select(entry => entry.BoxedValue).ToArray();
	}
}
