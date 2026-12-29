using System;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Holds the game's replay save back while a hunt runs. The game rewrites its whole Replays.json on every
///     personal best, in the frame the finish line is crossed, which is a second of lag on a big file. The replays
///     stay in memory, so nothing in the game misses them; the file is written once the level is over.
/// </summary>
public class ReplaySaveDeferral
{
	/// <summary>The one save <see cref="Flush" /> lets through.</summary>
	private bool _flushing;

	/// <summary>A save was held back and the file is behind what the game has in memory.</summary>
	private bool _pending;

	/// <returns>True when the save is held back, which skips the game's own.</returns>
	public bool Defer()
	{
		if (_flushing || !StateMasterHunting.IsActive)
		{
			return false;
		}

		_pending = true;

		return true;
	}

	/// <summary>Writes the file if a save was held back. Called where a moment of work is not felt.</summary>
	public void Flush()
	{
		if (!_pending || ReplayManager.Instance == null)
		{
			return;
		}

		_pending = false;
		_flushing = true;

		try
		{
			ReplayManager.Instance.SaveReplays();
			Logger.LogDebug("ReplaySaveDeferral: Wrote the replays the game held back during the level.");
		}
		catch (Exception e)
		{
			Logger.LogError($"ReplaySaveDeferral: Could not write the replays: {e.Message}");
		}
		finally
		{
			_flushing = false;
		}
	}
}
