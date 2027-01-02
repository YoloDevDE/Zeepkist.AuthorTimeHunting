using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>One player in the lobby a duel is hosted in, and the host's line to them.</summary>
public class DuelLobbyGuest(DuelRival line)
{
	/// <summary>How long their ATH gets to answer before they count as someone without it.</summary>
	private const float _patienceSeconds = 25f;

	/// <summary>How often the invitation goes out again until it is answered.</summary>
	private const float _repeatSeconds = 3f;

	private readonly float _since = Time.unscaledTime;

	private float _sentAt;

	public DuelRival Line { get; } = line;

	/// <summary>What their ATH said last.</summary>
	public DuelGuestState Answer { get; set; }

	public DuelGuestState State => StateOf(Answer, Line.IsReached, Time.unscaledTime - _since);

	/// <summary>Who can be reached but never answers has an ATH that knows no duel lobbies yet.</summary>
	public static DuelGuestState StateOf(DuelGuestState answer, bool reached, float waited)
	{
		if (answer != DuelGuestState.Connecting || waited < _patienceSeconds)
		{
			return answer;
		}

		return reached ? DuelGuestState.OtherVersion : DuelGuestState.NoAth;
	}

	/// <summary>Keeps the line up. An ATH that was still loading the lobby may have missed the first invitation.</summary>
	public void Tick(int port, DuelMessage invitation)
	{
		Line.Tick(port);

		if (Answer != DuelGuestState.Connecting || Time.unscaledTime - _sentAt < _repeatSeconds)
		{
			return;
		}

		_sentAt = Time.unscaledTime;
		Line.Say(port, invitation);
	}
}
