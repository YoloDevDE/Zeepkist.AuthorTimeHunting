using System;
using System.Linq;

namespace AuthorTimeHunting.Community;

/// <summary>Reads the server's skip commands out of what the player types into the chat.</summary>
public static class SkipCommands
{
	private static readonly string[] _forced = ["/fs", "/skip", "/forceskip"];

	private static readonly string[] _votes = ["/vs", "/voteskip"];

	public static TypedSkip Read(string message)
	{
		string[] words = (message ?? "").Split([' '], StringSplitOptions.RemoveEmptyEntries);

		if (words.Length == 0)
		{
			return TypedSkip.None;
		}

		string command = words[0].ToLowerInvariant();
		bool forced = _forced.Contains(command);

		if (!forced && !_votes.Contains(command))
		{
			return TypedSkip.None;
		}

		if (words.Length > 1)
		{
			return TypedSkip.Other;
		}

		return forced ? TypedSkip.Force : TypedSkip.Vote;
	}
}
