using System;

namespace AuthorTimeHunting.Commands;

/// <summary>
///     What the UI asks the run to do: start, resume, stop, restart, write the level off as broken, or
///     adjust the UI.
///     The master state machine listens, since only it knows whether a run exists.
/// </summary>
public static class AthRequests
{
	public static event Action StartRequested;

	/// <summary>Set up a Community Medal Hunt, or on the Lobby Setup panel start it.</summary>
	public static event Action CommunityStartRequested;

	/// <summary>Leave the lobby someone else hosts and open a new one for a Community Medal Hunt.</summary>
	public static event Action CommunityLobbyRequested;

	/// <summary>Carry on with the run a quit or a lost connection left behind.</summary>
	public static event Action ResumeRequested;

	public static event Action StopRequested;

	public static event Action RestartRequested;

	public static event Action SkipBrokenRequested;

	/// <summary>Open Adjust UI: over the hunt there is, or in a lobby of its own.</summary>
	public static event Action AdjustUiRequested;

	public static void Start()
	{
		StartRequested?.Invoke();
	}

	public static void StartCommunity()
	{
		CommunityStartRequested?.Invoke();
	}

	public static void OpenCommunityLobby()
	{
		CommunityLobbyRequested?.Invoke();
	}

	public static void Resume()
	{
		ResumeRequested?.Invoke();
	}

	public static void Stop()
	{
		StopRequested?.Invoke();
	}

	public static void Restart()
	{
		RestartRequested?.Invoke();
	}

	public static void SkipBroken()
	{
		SkipBrokenRequested?.Invoke();
	}

	public static void AdjustUi()
	{
		AdjustUiRequested?.Invoke();
	}
}
