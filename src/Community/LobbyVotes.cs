using System;
using System.Text.RegularExpressions;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     The lobby's votes to skip the level, as the server counts them for everyone. It never sends the last vote: the
///     round just ends.
/// </summary>
public class LobbyVotes : IDisposable
{
	/// <summary>The server messages with the count, and the one that clears them.</summary>
	private const byte _voteSkip = 1;

	private const byte _cleared = 3;

	/// <summary>The count in the server's "voteskip (1/2)".</summary>
	private static readonly Regex _count = new(@"(\d{1,4})\s*/\s*(\d{1,4})");

	/// <summary>How long a cleared count or the player's own vote can still be what ends the round.</summary>
	private static readonly TimeSpan _window = TimeSpan.FromSeconds(4);

	private DateTime _clearedAt = DateTime.MaxValue;

	/// <summary>When this player last voted. Where one vote is enough, the server never counts it out loud.</summary>
	private DateTime _votedAt = DateTime.MinValue;

	public LobbyVotes()
	{
		ZeepkistNetwork.LobbyMessageReceived += OnLobbyMessage;
	}

	/// <summary>Someone voted, and the skip takes more votes.</summary>
	public event Action Counted;

	public int Cast { get; private set; }

	/// <summary>How many votes the skip takes, or 0 while nobody has voted.</summary>
	public int Needed { get; private set; }

	/// <summary>Whether a vote is going on.</summary>
	public bool Running => Needed > 0 && DateTime.UtcNow < Expiry;

	private DateTime Expiry => _clearedAt == DateTime.MaxValue ? DateTime.MaxValue : _clearedAt + _window;

	public void Dispose()
	{
		ZeepkistNetwork.LobbyMessageReceived -= OnLobbyMessage;
	}

	/// <summary>
	///     The round is over: whether the votes ended it, unless the hunt <paramref name="movedOn" /> by itself. The next
	///     level starts without votes.
	/// </summary>
	public bool EndRound(bool movedOn)
	{
		bool votedAlone = Needed == 0 && DateTime.UtcNow - _votedAt < _window;
		bool passed = !movedOn && (votedAlone || (Running && Cast >= Needed - 1));

		Logger.LogDebug(
			$"LobbyVotes: The round ended at {Cast}/{Needed} votes, {(passed ? "the vote passed" : "not by a vote")}."
		);
		Forget();

		return passed;
	}

	public void Forget()
	{
		Cast = 0;
		Needed = 0;
		_clearedAt = DateTime.MaxValue;
		_votedAt = DateTime.MinValue;
	}

	/// <summary>The player voted, which can be the one vote it takes.</summary>
	public void NoteOwnVote()
	{
		_votedAt = DateTime.UtcNow;
	}

	/// <summary>The count stays for a moment, as the server clears it when a vote passes too.</summary>
	private void MarkCleared()
	{
		if (Needed == 0 || _clearedAt != DateTime.MaxValue)
		{
			return;
		}

		_clearedAt = DateTime.UtcNow;
	}

	private void OnLobbyMessage(byte type, Color colour, string text)
	{
		if (type == _cleared)
		{
			MarkCleared();
			return;
		}

		if (type != _voteSkip)
		{
			return;
		}

		Read(text);
	}

	private void Read(string text)
	{
		Match match = _count.Match(RichText.Plain(text ?? ""));

		if (!match.Success)
		{
			MarkCleared();
			return;
		}

		int before = Running ? Cast : 0;

		Cast = int.Parse(match.Groups[1].Value);
		Needed = int.Parse(match.Groups[2].Value);
		_clearedAt = DateTime.MaxValue;
		Logger.LogInfo($"LobbyVotes: {Cast} of {Needed} votes to skip the level.");

		if (Cast <= before)
		{
			return;
		}

		Counted?.Invoke();
	}
}
