using System;
using System.Collections.Generic;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The server answers every chat command with a line in the chat. For the commands ATH sends itself the host does
///     not need to read that answer, so ATH expects it and it is dropped before the chat shows it.
/// </summary>
public class ServerReplyFilter
{
	public const string SetTimeReply = "Round time remaining set to";

	public const string SkipToReply = "Skipping to a specific level!";

	public const string RestartReply = "Restarting this level!";

	/// <summary>What the server tells the whole lobby when the host opens or closes the votes.</summary>
	public const string VotesOpenNotice = "Voteskip enabled by host!";

	public const string VotesClosedNotice = "Voteskip disabled by host!";

	/// <summary>What it tells the host on top of that.</summary>
	public const string VotesOpenReply = "[host] Voteskip enabled!";

	public const string VotesClosedReply = "[host] Voteskip disabled!";

	public const string VotesNeededReply = "[host] Voteskip percentage set to";

	/// <summary>The server answers in the same second; a line that comes later is someone else's.</summary>
	private static readonly TimeSpan _window = TimeSpan.FromSeconds(10);

	/// <summary>The answers ATH waits for, by how they start, with when each stops being expected.</summary>
	private readonly Dictionary<string, DateTime> _expected = new();

	/// <summary>Whether the server tells the lobby that the host opened or closed the votes.</summary>
	public static bool IsVoteNotice(string message)
	{
		string text = RichText.Plain(message);

		return text.StartsWith(VotesOpenNotice, StringComparison.Ordinal) ||
		       text.StartsWith(VotesClosedNotice, StringComparison.Ordinal);
	}

	public void Expect(string start)
	{
		_expected[start] = DateTime.UtcNow + _window;
	}

	/// <summary>Whether <paramref name="message" /> is an answer ATH waits for. It is then no longer expected.</summary>
	public bool Swallows(string message)
	{
		string text = RichText.Plain(message);

		foreach (KeyValuePair<string, DateTime> expected in _expected)
		{
			if (!text.StartsWith(expected.Key, StringComparison.Ordinal))
			{
				continue;
			}

			_expected.Remove(expected.Key);

			return expected.Value >= DateTime.UtcNow;
		}

		return false;
	}
}
