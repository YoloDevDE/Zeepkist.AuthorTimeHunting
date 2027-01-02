using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     What the <see cref="DuelLobbyOverlay" /> shows: the lobby the player hosts for a duel or is invited in, or a made-up
///     one.
/// </summary>
public class DuelLobbyView
{
	/// <summary>Whether the player hosts it and picks the opponent.</summary>
	public bool IsHost { get; set; }

	/// <summary>"Akane wants a duel".</summary>
	public string Headline { get; set; }

	/// <summary>Null when the host's ATH does not fit this one, so nobody knows what the rules mean.</summary>
	public RunSettings Rules { get; set; }

	public string RuleCode { get; set; }

	/// <summary>Everyone the host could play with, who is ready first.</summary>
	public List<DuelLobbyGuest> Guests { get; set; } = [];

	/// <summary>What is waited for right now.</summary>
	public string Status { get; set; }

	/// <summary>Why nothing came of the last start or why the player cannot join, or null.</summary>
	public string Problem { get; set; }

	/// <summary>Whether the invited player is ready.</summary>
	public bool Joined { get; set; }

	/// <summary>The opponent is picked and the duel about to begin.</summary>
	public bool IsStarting { get; set; }

	public static DuelLobbyView Of(DuelService duel)
	{
		bool starting = duel.Phase is DuelPhase.Waiting or DuelPhase.Accepted;
		bool invited = duel.Phase == DuelPhase.Invited;
		RunSettings rules = invited ? duel.Invite.Rules : duel.Rules;

		return new DuelLobbyView
		{
			IsHost = duel.Lobby != null,
			Headline = HeadlineOf(duel),
			Rules = rules,
			RuleCode = invited ? duel.Invite.RuleCode : Plugin.Instance.Services.Gamemodes.CodeOf(rules),
			Guests = Sorted(duel.Lobby?.Guests ?? []),
			Status = StatusOf(duel),
			Problem = invited ? duel.JoinProblem : duel.Note,
			Joined = invited && duel.Invite.Joined,
			IsStarting = starting,
		};
	}

	/// <summary>One line on how far it is, also for the small window while the screen is closed.</summary>
	public static string StatusOf(DuelService duel)
	{
		switch (duel.Phase)
		{
			case DuelPhase.Waiting:
				return $"Starting the duel with {duel.Rivals[0].Name}...";
			case DuelPhase.Accepted:
				return $"{duel.Rivals[0].Name} starts the duel with you...";
			case DuelPhase.Invited when duel.Invite.Joined:
				return $"You are ready. {duel.Invite.Host.Name} picks who plays.";
			case DuelPhase.Invited:
				return $"{duel.Invite.Host.Name} is looking for an opponent.";
			default:
				return HostStatus(duel.Lobby.Guests);
		}
	}

	private static string HeadlineOf(DuelService duel)
	{
		if (duel.Phase == DuelPhase.Invited)
		{
			return $"{duel.Invite.Host.Name} wants a duel";
		}

		return duel.Phase == DuelPhase.Accepted ? $"{duel.Rivals[0].Name} against you" : "Who do you play against?";
	}

	private static string HostStatus(IReadOnlyList<DuelLobbyGuest> guests)
	{
		int ready = guests.Count(guest => guest.State == DuelGuestState.Ready);

		if (guests.Count == 0)
		{
			return "Waiting for your opponent. Send them the room ID.";
		}

		if (ready == 0)
		{
			return "Waiting for someone to join the duel.";
		}

		if (ready == 1)
		{
			return $"{guests.First(guest => guest.State == DuelGuestState.Ready).Line.Name} is ready.";
		}

		return $"Pick your opponent, {ready} players are ready.";
	}

	private static int RankOf(DuelGuestState state)
	{
		return state switch
		{
			DuelGuestState.Ready => 0,
			DuelGuestState.Reading => 1,
			DuelGuestState.Busy => 2,
			DuelGuestState.Connecting => 3,
			DuelGuestState.OtherVersion => 4,
			_ => 5,
		};
	}

	private static List<DuelLobbyGuest> Sorted(IEnumerable<DuelLobbyGuest> guests)
	{
		return guests.OrderBy(guest => RankOf(guest.State)).ToList();
	}
}
