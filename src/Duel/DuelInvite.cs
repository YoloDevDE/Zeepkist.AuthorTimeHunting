using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using ZeepkistClient;

namespace AuthorTimeHunting.Duel;

/// <summary>The invitation of the lobby's host to a duel, on the side of a player in that lobby.</summary>
public class DuelInvite(DuelRival host, string lobbyId, DuelMessage invitation, RunSettings rules)
{
	/// <summary>What the host was told last.</summary>
	private DuelGuestState _told;

	public DuelRival Host { get; } = host;

	/// <summary>The host's ATH.</summary>
	public string Version => invitation.Version;

	public string RuleCode => invitation.RuleCode;

	/// <summary>The duel's rules, or null when the host's ATH does not fit this one.</summary>
	public RunSettings Rules { get; } = rules;

	/// <summary>Whether the player wants to play.</summary>
	public bool Joined { get; set; }

	/// <summary>Whether the player is in another lobby than the one they were invited in.</summary>
	public bool IsLeft => GameStateObserver.LobbyId != lobbyId;

	/// <summary>Whether the lobby has another host, or its host is gone.</summary>
	public bool HasLostHost => ZeepkistNetwork.PlayerList.All(player => player.SteamID != Host.SteamId)
	                           || ZeepkistNetwork.PlayerList.Any(player => player.isHost && player.SteamID != Host.SteamId);

	public DuelGuestState StateFor(bool busy)
	{
		if (Rules == null)
		{
			return DuelGuestState.OtherVersion;
		}

		if (busy)
		{
			return DuelGuestState.Busy;
		}

		return Joined ? DuelGuestState.Ready : DuelGuestState.Reading;
	}

	/// <summary>Keeps the line up and tells the host once something is new.</summary>
	public void Tick(int port, bool busy)
	{
		DuelGuestState state = StateFor(busy);

		Host.Tick(port);

		if (state == _told)
		{
			return;
		}

		_told = state;
		Host.Say(port, new DuelMessage { Kind = DuelMessageKind.InviteAnswer, State = state });
	}

	/// <summary>The host asks again, so they have not heard the answer.</summary>
	public void Repeat()
	{
		_told = DuelGuestState.Connecting;
	}
}
