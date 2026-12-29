using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;

namespace AuthorTimeHunting.Community;

/// <summary>What a player who becomes the lobby's host knows of the hunt, to run it on from there.</summary>
public class CommunityHandover
{
	public RunSettings Rules { get; set; }

	/// <summary>The last host's last message.</summary>
	public CommunityMessage Message { get; set; }

	public TimeSpan Clock { get; set; }

	public TimeSpan? Snipe { get; set; }

	public TimeSpan? NextLevel { get; set; }

	/// <summary>The level the message is about. The lobby may be on the next one already.</summary>
	public string LevelUid { get; set; }

	/// <summary>The names of everyone seen in the hunt, by Steam id, also of who has left since.</summary>
	public Dictionary<ulong, string> Names { get; set; }

	public string NameOf(ulong steamId)
	{
		return Names.TryGetValue(steamId, out string name) ? name : "Someone";
	}
}
