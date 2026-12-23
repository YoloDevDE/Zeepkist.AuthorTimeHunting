using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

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

	/// <summary>The server answers in the same second; a line that comes later is someone else's.</summary>
	private static readonly TimeSpan _window = TimeSpan.FromSeconds(10);

	private static readonly Regex _tags = new("<[^>]*>");

	/// <summary>The answers ATH waits for, by how they start, with when each stops being expected.</summary>
	private readonly Dictionary<string, DateTime> _expected = new();

	public void Expect(string start)
	{
		_expected[start] = DateTime.UtcNow + _window;
	}

	/// <summary>Whether <paramref name="message" /> is an answer ATH waits for. It is then no longer expected.</summary>
	public bool Swallows(string message)
	{
		string text = _tags.Replace(message, "").Trim();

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
