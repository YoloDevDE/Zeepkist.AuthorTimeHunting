using System;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Commands;

/// <summary>
///     What the UI asks the run to do: start, resume, stop, restart, write the level off as broken, or
///     adjust the UI.
///     The master state machine listens, since only it knows whether a run exists.
/// </summary>
public static class AthRequests
{
	/// <summary>Start a singleplayer hunt with the rules on the Play page, in a lobby of its own.</summary>
	public static event Action StartRequested;

	/// <summary>Start the player's own hunt of the duel both players said yes to.</summary>
	public static event Action DuelStartRequested;

	/// <summary>Open a private lobby to wait for an opponent in.</summary>
	public static event Action DuelLobbyRequested;

	/// <summary>Go back to the lobby of the multiplayer hunt the player is out of.</summary>
	public static event Action ReconnectRequested;

	/// <summary>Go back to the lobby the last duel began in.</summary>
	public static event Action DuelReturnRequested;

	/// <summary>Go and watch the opponent of the duel in their lobby.</summary>
	public static event Action DuelSpectateRequested;

	/// <summary>Set up a Community Medal Hunt, or on the Lobby Setup panel start it.</summary>
	public static event Action CommunityStartRequested;

	/// <summary>Leave the lobby someone else hosts and open a new one for a Community Medal Hunt.</summary>
	public static event Action CommunityLobbyRequested;

	/// <summary>Run the lobby's hunt on: its host is gone, and the player is the host now.</summary>
	public static event Action CommunityTakeOverRequested;

	/// <summary>Carry on with the run a quit or a lost connection left behind.</summary>
	public static event Action ResumeRequested;

	/// <summary>End what runs: a hunt, a Community Medal Hunt, or the Lobby Setup before one.</summary>
	public static event Action StopRequested;

	/// <summary>End the running hunt and start a new one, in the same lobby if it is still there.</summary>
	public static event Action RestartRequested;

	/// <summary>Write the level off as broken: the next one comes, and the time spent goes back on the clock.</summary>
	public static event Action SkipBrokenRequested;

	/// <summary>Open Adjust UI: over the hunt there is, or in a lobby of its own.</summary>
	public static event Action AdjustUiRequested;

	public static void AdjustUi()
	{
		Plugin.Instance.Services.AdjustUi.Testing = false;
		Ask(AdjustUiRequested, nameof(AdjustUiRequested));
	}

	/// <summary>The HUD Editor folded down to its buttons, to drag the HUD around at once.</summary>
	public static void MoveHud()
	{
		AdjustUi();
		Plugin.Instance.Services.AdjustUi.Fold();
	}

	public static void OpenCommunityLobby()
	{
		Ask(CommunityLobbyRequested, nameof(CommunityLobbyRequested));
	}

	public static void OpenDuelLobby()
	{
		Ask(DuelLobbyRequested, nameof(DuelLobbyRequested));
	}

	public static void Reconnect()
	{
		Ask(ReconnectRequested, nameof(ReconnectRequested));
	}

	public static void Restart()
	{
		Ask(RestartRequested, nameof(RestartRequested));
	}

	public static void Resume()
	{
		Ask(ResumeRequested, nameof(ResumeRequested));
	}

	public static void ReturnToDuelLobby()
	{
		Ask(DuelReturnRequested, nameof(DuelReturnRequested));
	}

	public static void SkipBroken()
	{
		Ask(SkipBrokenRequested, nameof(SkipBrokenRequested));
	}

	public static void SpectateDuel()
	{
		Ask(DuelSpectateRequested, nameof(DuelSpectateRequested));
	}

	public static void Start()
	{
		Ask(StartRequested, nameof(StartRequested));
	}

	public static void StartCommunity()
	{
		Ask(CommunityStartRequested, nameof(CommunityStartRequested));
	}

	public static void StartDuel()
	{
		Ask(DuelStartRequested, nameof(DuelStartRequested));
	}

	public static void Stop()
	{
		Ask(StopRequested, nameof(StopRequested));
	}

	public static void TakeOverCommunity()
	{
		Ask(CommunityTakeOverRequested, nameof(CommunityTakeOverRequested));
	}

	/// <summary>Opens Devmode's Animation Test, which takes the HUD Editor's way to a level and its made-up hunt.</summary>
	public static void TestAnimations()
	{
		Plugin.Instance.Services.AdjustUi.Testing = true;
		Ask(AdjustUiRequested, nameof(AdjustUiRequested));
	}

	private static void Ask(Action request, string name)
	{
		Logger.LogInfo($"AthRequests: {name}.");
		request?.Invoke();
	}
}
