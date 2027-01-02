using System.Collections.Generic;
using System.Linq;
using ZeepkistClient;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     The lobby a duel is hosted in, on the host's side: every player in it gets the invitation, and their answers come
///     together here until the host picks an opponent.
/// </summary>
public class DuelLobby(DuelMessage invitation)
{
	private readonly List<DuelLobbyGuest> _guests = [];

	/// <summary>The opponent the host picked, who has the duel's own line from then on. 0 for nobody.</summary>
	private ulong _picked;

	public IReadOnlyList<DuelLobbyGuest> Guests => _guests;

	public string RuleCode => invitation.RuleCode;

	/// <summary>Tells everyone left that the invitation is over: the duel is on without them, or it was called off.</summary>
	public void Close(bool started)
	{
		foreach (DuelLobbyGuest guest in _guests)
		{
			guest.Line.Send(new DuelMessage { Kind = DuelMessageKind.InviteOver, Agrees = started });
			guest.Line.HangUp(DuelEnd.Finished);
		}

		_guests.Clear();
	}

	/// <summary>The host starts with this player, whose line is the duel's now.</summary>
	public DuelRival Pick(DuelLobbyGuest guest)
	{
		_picked = guest.Line.SteamId;
		_guests.Remove(guest);

		return guest.Line;
	}

	/// <summary>Whether the answer makes the player ready who was not.</summary>
	public bool Take(ulong from, DuelGuestState answer)
	{
		DuelLobbyGuest guest = _guests.FirstOrDefault(other => other.Line.SteamId == from);

		if (guest == null)
		{
			return false;
		}

		bool news = answer == DuelGuestState.Ready && guest.Answer != DuelGuestState.Ready;

		guest.Answer = answer;

		return news;
	}

	/// <summary>Nothing came of the duel with the picked player, who is invited again like everyone.</summary>
	public void TakeBack()
	{
		_picked = 0UL;
	}

	/// <summary>Invites who came and forgets who left.</summary>
	public void Tick(int port)
	{
		List<ZeepkistNetworkPlayer> players = (ZeepkistNetwork.PlayerList ?? [])
			.Where(player => !player.IsLocal && player.SteamID != _picked)
			.ToList();

		foreach (DuelLobbyGuest gone in _guests.Where(guest => players.All(player => player.SteamID != guest.Line.SteamId))
			         .ToList())
		{
			gone.Line.HangUp(DuelEnd.Finished);
			_guests.Remove(gone);
		}

		_guests.AddRange(
			players.Where(player => _guests.All(guest => guest.Line.SteamId != player.SteamID))
				.Select(player => new DuelLobbyGuest(new DuelRival(player.SteamID, player.GetTaggedUsername(), player.chatColor)))
				.ToList()
		);

		foreach (DuelLobbyGuest guest in _guests)
		{
			guest.Tick(port, invitation);
		}
	}
}
