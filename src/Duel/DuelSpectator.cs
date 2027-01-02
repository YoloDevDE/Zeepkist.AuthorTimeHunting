using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     Watching the opponent after the player's own hunt: in the opponent's lobby, held in photo mode and invisible, so
///     nobody can drive there or get in the way.
/// </summary>
public class DuelSpectator(ModServices services)
{
	/// <summary>The game's own setting for an invisible spectator, as the player had it.</summary>
	private bool _invisibleBefore;

	/// <summary>Whether the way to the lobby is over, however it ended.</summary>
	private bool _settled;

	private ulong _watched;

	/// <summary>The lobby to watch in, or null while the player does not watch.</summary>
	public string LobbyId { get; private set; }

	public bool IsOn => LobbyId != null;

	public bool IsTravelling => IsOn && !_settled;

	/// <summary>The player did not get in, or is out of the lobby again.</summary>
	public bool IsLost => IsOn && _settled && GameStateObserver.LobbyId != LobbyId;

	/// <summary>ATH is done moving the player around.</summary>
	public void Settle()
	{
		_settled = true;
	}

	public void Start(DuelRival rival)
	{
		if (!IsOn)
		{
			_invisibleBefore = PlayerManager.Instance.instellingen.Settings.online_spectate_invisible;
		}

		LobbyId = rival.Score.LobbyId;
		_watched = rival.SteamId;
		_settled = false;
		PlayerManager.Instance.instellingen.Settings.online_spectate_invisible = true;
		Logger.LogInfo($"DuelSpectator: Off to the lobby of {rival.SteamId}.");
		AthRequests.SpectateDuel();
	}

	public void Stop()
	{
		if (!IsOn)
		{
			return;
		}

		LobbyId = null;
		PlayerManager.Instance.instellingen.Settings.online_spectate_invisible = _invisibleBefore;
		services.PhotoLock.Release();
	}

	/// <summary>Every level starts outside photo mode, so it is taken up again on each of them.</summary>
	public void Tick()
	{
		if (IsLost)
		{
			services.PhotoLock.Release();
			return;
		}

		if (!IsOn || IsTravelling || !GameStateObserver.IsRacing)
		{
			return;
		}

		services.PhotoLock.Watch(_watched);
	}
}
